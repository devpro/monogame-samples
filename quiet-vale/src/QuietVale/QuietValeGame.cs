using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Drawing;
using SampleKit.Models;

namespace QuietVale;

/// <summary>
/// Reads the orders of the player, and draws the land.
/// </summary>
public sealed class QuietValeGame : SampleGame
{
    private const float LetterSpeed = 48;
    private const float StickSpeed = 2.6f;
    private const float MouseSpeed = 0.0026f;

    private static readonly Vector3 PostLantern = new(0, 2.4f, 1);
    // lets the sun go down in the north-west, where the hero looks on the way to the first stone
    private static readonly Vector2 s_sunWay = Vector2.Normalize(new Vector2(-0.5f, -1));
    private static readonly Color s_paper = new(232, 226, 212);
    private static readonly Color s_shade = new(10, 12, 20);
    private static readonly Color s_flame = new(248, 186, 108);
    private static readonly Color s_sunRay = new(206, 150, 74);
    private static readonly Color s_sunDisc = new(248, 204, 140);

    private readonly Dictionary<string, GltfModel> _models = [];
    private readonly Dictionary<Fighter, Actor> _actors = [];
    private readonly Dictionary<Landmark, Actor> _people = [];
    private readonly Dictionary<string, float> _mirrorYaws = [];
    private readonly List<Texture2D> _paints = [];
    private readonly ValeCamera _camera = new();
    private readonly SaveFile? _save;
    private readonly Dictionary<FighterKind, Texture2D> _frozen = [];
    private Sparks _sparks = new();
    private Snow _snow = new();
    private readonly Rain _rain = new();
    private Vector4[] _worms = [];
    private (Prop Prop, Vector3 Place)[] _lights = [];
    private Land _land = null!;
    private Tale _tale;
    private ModelRenderer _renderer = null!;
    private Scenery _scenery = null!;
    private ValeHud _vale = null!;
    private ValeSounds? _sounds;
    private Look _look;
    private Screen _screen = Screen.Title;
    private TaleData? _saved;
    private int _choice;
    private int _command;
    private bool _isSure;
    private bool _waitsForRelease;
    private float _time;
    private float _letters;
    private Line? _shownLine;
    private float _fade;
    private string _news = "";
    private float _newsTime;
    private float _walked;
    private float _turned;
    private Vector2 _lastPlace;
    private bool _isChoosing;
    private bool _isMenuOpen;
    private bool _hasChangedStone;
    private float _wheel;
    private float _sunHeight;

    public QuietValeGame(SampleOptions options)
        : base("Quiet Vale", options)
    {
        LeavesOnEscape = false;
        Input.Map(Buttons.A, Keys.Space);
        Input.Map(Buttons.B, Keys.LeftShift);
        Input.Map(Buttons.X, Keys.E);
        Input.Map(Buttons.Y, Keys.F);
        Input.Map(Buttons.LeftShoulder, Keys.LeftControl);
        Input.Map(Buttons.RightShoulder, Keys.R);
        Input.Map(Buttons.LeftTrigger, Keys.Tab);
        Input.Map(Buttons.DPadLeft, Keys.C);
        Input.Map(Buttons.DPadRight, Keys.V);
        Input.Map(Buttons.LeftThumbstickUp, Keys.W);
        Input.Map(Buttons.LeftThumbstickDown, Keys.S);
        Input.Map(Buttons.LeftThumbstickLeft, Keys.A);
        Input.Map(Buttons.LeftThumbstickRight, Keys.D);
        // leaves the file of the player alone in a scripted run, which must always show the same game
        _save = options.IsScripted ? null : SaveFile.CreateDefault();
        _saved = _save?.Load();
        _tale = new Tale(Random, _saved);
        _look = _tale.Land.GetLook(_tale.Hero.Position, _tale.Chapter, _tale.Progress);
    }

    private enum Screen
    {
        Title,
        Walk,
        Pause,
        Help,
        End
    }

    protected override void LoadContent()
    {
        base.LoadContent();
        _renderer = new ModelRenderer(GraphicsDevice);
        _sounds = new ValeSounds(Path.Combine(AppContext.BaseDirectory, "Assets", "sounds"));
        ShowTale();
    }

    /// <summary>
    /// Makes the pictures of the land of the tale, when another one is shown.
    /// </summary>
    private void ShowLand()
    {
        if (_land?.Kind == _tale.Land.Kind)
        {
            _land = _tale.Land;
            return;
        }

        _scenery?.Dispose();
        _vale?.Dispose();
        _land = _tale.Land;
        _scenery = new Scenery(GraphicsDevice, _renderer, GetModel, _land);
        _vale = new ValeHud(GraphicsDevice, Hud, _land);
        _look = GetLook();
        _scenery.IsDim = prop => _land.Kind == LandKind.Road && IsPost(prop) && !IsPostLit(prop);
        // keeps the places of the lights, because the height of the rock takes long to compute
        _lights = _land.Kind is LandKind.Harbour or LandKind.Deep or LandKind.Feast
            ? [.. _land.Props.Where(prop => IsPost(prop) || Scenery.FindCrystal(prop.Model) is not null).Select(prop => (prop, ToWorld(prop.Position)))] : [];
        _worms = _land.Kind == LandKind.Deep ? CreateWorms(_land) : [];
        _people.Clear();
        foreach (var mark in _land.Marks.Where(mark => mark.Kind == LandmarkKind.Person && mark.Name != Landmarks.Neve))
        {
            AddPerson(mark);
        }
    }

    protected override void UnloadContent()
    {
        _sounds?.Dispose();
        _scenery.Dispose();
        _vale.Dispose();
        _renderer.Dispose();
        foreach (var paint in _paints)
        {
            paint.Dispose();
        }

        base.UnloadContent();
    }

    protected override void Step(float elapsed)
    {
        _time += elapsed;
        _fade = MathF.Max(0, _fade - (elapsed * 0.9f));
        _newsTime += elapsed;
        HoldsMouse = _screen == Screen.Walk;
        _isChoosing = false;
        switch (_screen)
        {
            case Screen.Title:
                StepTitle();
                break;
            case Screen.Pause:
                StepPause();
                break;
            case Screen.Help or Screen.End:
                if (Input.IsPressed(Keys.Space, Keys.Enter, Keys.Escape, Keys.LeftShift) || Input.IsClicked)
                {
                    _screen = _screen == Screen.Help ? Screen.Pause : Screen.Walk;
                    _waitsForRelease = true;
                }

                break;
            default:
                Walk(elapsed);
                break;
        }

        _look = Look.Lerp(_look, GetLook(), 1 - MathF.Exp(-0.9f * elapsed));
        _sunHeight = MathHelper.Lerp(_sunHeight, GetSunHeight(), 1 - MathF.Exp(-0.6f * elapsed));
        Background = new Color(_look.Horizon);
        var isWalking = _screen == Screen.Walk && _tale.Talk is null && _tale.Hero.IsMoving;
        _sounds?.Update(_tale, _screen == Screen.Title, isWalking, elapsed);
    }

    /// <summary>
    /// Gets how high the sun of the island stands, as an angle over the sea. Each dial that sleeps lets it go down a little.
    /// </summary>
    private float GetSunHeight()
    {
        return _tale.Chapter == Chapter.TheEvening ? 0.09f : IsSunRed ? 0.2f : 1.45f - (0.36f * _tale.SleepingDials);
    }

    /// <summary>
    /// Gets if the second half of the dance goes on, when the light turns red.
    /// </summary>
    private bool IsSunRed => _tale.Chapter == Chapter.TheFirst && _tale.Has("Truth");

    private Look GetLook()
    {
        if (IsSunRed)
        {
            return Look.Lerp(Look.Afternoon, Look.Sunset, 0.7f);
        }

        if (_tale.IsDark)
        {
            return Look.SnowDark;
        }

        if (IsFlameUp)
        {
            return Look.SnowDawn;
        }

        return _tale.Land.GetLook(_screen == Screen.Title ? _tale.Land.Square : _tale.Hero.Position, _tale.Chapter, _tale.Progress);
    }

    protected override Sun? GetSun()
    {
        // has no sun under the ground, and a weak one behind the rain
        return _land.Kind == LandKind.Deep
            ? null
            : new Sun(Scenery.SunDirection, _screen == Screen.Title ? _camera.Position : ToWorld(_tale.Hero.Position), 34, _land.IsRainy ? 0.2f : 0.45f);
    }

    protected override void DrawWorld()
    {
        var view = _camera.View;
        var projection = CreateProjection(52, 0.3f, 420);
        var hero = ToWorld(_tale.Hero.Position);
        DrawSky(view, projection);
        _scenery.Draw(view, projection, _look, _camera.Position, _screen == Screen.Title ? _camera.Position : hero + (Vector3.Up * 1.4f), Stage.IsShadow ? 0 : 1 / 60f);
        DrawLandmarks();

        _renderer.Begin(view, projection);
        _renderer.SetFog(new Color(_look.Horizon), _look.FogStart, _look.FogEnd);
        _renderer.SetLight(_look.Ambient * 1.08f, _look.Sun, Scenery.SunDirection);
        GraphicsDevice.BlendState = BlendState.AlphaBlend;
        var actors = GetActors().Where(actor => actor.Presence > 0.02f && Vector3.Distance(actor.Position, _camera.Position) < 70).ToList();
        foreach (var actor in actors)
        {
            // lets the player see through the one who stands against the camera
            var distance = Vector3.Distance(actor.Position + (Vector3.Up * 1.4f), _camera.Position);
            var strength = actor.Fighter == _tale.Hero ? 1 : MathHelper.Clamp((distance - 1.6f) / 2.2f, 0.12f, 1);
            // lets the light through the reflections, so that the real one is known at first sight
            actor.Draw(_renderer, actor.Fighter?.Kind == FighterKind.Reflection ? strength * 0.55f : strength);
        }

        GraphicsDevice.BlendState = BlendState.Opaque;
        var camera = Matrix.Invert(view);
        Shapes.BlendState = BlendState.AlphaBlend;
        Shapes.Begin(view, projection, new Color(_look.Horizon), _look.FogStart, _look.FogEnd);
        if (_land.IsSnowy)
        {
            _snow.DrawPrints(Shapes);
        }
        else if (_land.HasSea)
        {
            Rain.DrawSea(Shapes, _camera.Position, camera.Forward, _time, _look, _land.SeaColors);
            if (_land.IsRainy)
            {
                DrawGlass();
            }
        }
        else
        {
            DrawWater();
        }

        if (_land.Kind is not (LandKind.Vale or LandKind.Feast))
        {
            DrawFire(camera);
        }

        DrawCrystals();
        foreach (var actor in actors)
        {
            var radius = 0.62f * actor.Height / 2.3f;
            // stays on the ground while Solenne leaps
            var height = _land.Kind == LandKind.Island ? ToWorld(new Vector2(actor.Position.X, actor.Position.Z)).Y : actor.Position.Y;
            var foot = new Vector3(actor.Position.X, height, actor.Position.Z);
            Shapes.Disc(foot + new Vector3(0, 0.07f, 0), radius, Color.Black * (0.34f * actor.Presence * Stage.SpotShare), Color.Transparent);
            if (_land.Kind == LandKind.Island && _sunHeight < 1.35f)
            {
                DrawLongShadow(foot, radius, actor.Presence);
            }
        }

        Shapes.End();
        DrawLights(view, projection, camera, actors);
        _scenery.DrawFaded(_camera.Position);
        if (_land.IsSnowy)
        {
            DrawSnow(view, projection, camera);
        }
        else if (_land.IsRainy && _tale.Chapter != Chapter.TheSail && !(_tale.Talk?.End == TalkEnd.FinishRain && _tale.LineIndex >= Story.RainStops))
        {
            Shapes.BlendState = BlendState.AlphaBlend;
            Shapes.Begin(view, projection);
            _rain.DrawDrops(Shapes, _camera.Position, camera, _time, _tale.Chapter >= Chapter.TheCaptain ? 0.9f : 0.9f - (0.15f * _tale.Voices));
            Shapes.End();
            Shapes.BlendState = BlendState.Opaque;
        }
    }

    /// <summary>
    /// Draws a shadow away from the sun, which grows when the sun goes down. The island has none before its first dial sleeps.
    /// </summary>
    private void DrawLongShadow(Vector3 foot, float radius, float presence)
    {
        var away = -new Vector3(s_sunWay.X, 0, s_sunWay.Y);
        var length = radius * MathHelper.Clamp(1.1f / MathF.Tan(_sunHeight), 0.3f, 5);
        var middle = foot + new Vector3(0, 0.08f, 0) + (away * length);
        Shapes.Disc(middle, new Vector3(-away.Z, 0, away.X) * radius * 0.8f, away * (length + (radius * 0.6f)), Color.Black * (0.26f * presence), Color.Transparent);
    }

    private void DrawSnow(Matrix view, Matrix projection, Matrix camera)
    {
        Shapes.BlendState = BlendState.AlphaBlend;
        Shapes.Begin(view, projection);
        // falls thinner with each lamp, so that the road grows quiet
        _snow.DrawFlakes(Shapes, _camera.Position, camera, _time, _tale.Chapter == Chapter.TheThaw ? 0.45f : 1 - (0.1f * _tale.Lamps));
        Shapes.End();
        Shapes.BlendState = BlendState.Opaque;
    }

    protected override void DrawHud()
    {
        switch (_screen)
        {
            case Screen.Title:
                DrawTitle();
                break;
            case Screen.Pause:
                DrawPause();
                break;
            case Screen.Help:
                DrawHelp();
                break;
            case Screen.End:
                DrawEnd();
                break;
            default:
                DrawWalk();
                break;
        }

        if (_fade > 0)
        {
            Hud.Rectangle(0, 0, ScreenWidth + 1, ScreenHeight + 1, s_shade * MathF.Min(1, _fade));
        }
    }

    private Vector3 ToWorld(Vector2 place)
    {
        return new Vector3(place.X, _tale.Land.GetHeight(place), place.Y);
    }

    /// <summary>
    /// Gets the name of a key on the device that the player holds.
    /// </summary>
    private string GetName(Keys key)
    {
        var isPad = Input.Device == InputDevice.GamePad;
        return key switch
        {
            Keys.Space => isPad ? "A" : "Space",
            Keys.LeftShift => isPad ? "B" : "Shift",
            Keys.E => isPad ? "X" : "E",
            Keys.F => isPad ? "Y" : "F",
            Keys.R => isPad ? "RB" : "R",
            Keys.LeftControl => isPad ? "LB" : "Right click",
            Keys.Tab => isPad ? "LT" : "Tab",
            Keys.Escape => isPad ? "Start" : "Escape",
            _ => key.ToString()
        };
    }

    private void StepTitle()
    {
        _camera.Glide(_time);
        MovePeople();
        var items = GetTitleItems();
        MoveChoice(items.Count);
        if (!IsConfirmed())
        {
            return;
        }

        switch (items[_choice])
        {
            case "Go on":
                Begin(_saved);
                break;
            case "New tale" when _saved is not null && !_isSure:
                _isSure = true;
                break;
            case "Quit":
                Exit();
                break;
            default:
                Begin(null);
                break;
        }
    }

    private List<string> GetTitleItems()
    {
        var start = _isSure ? "Sure? The saved tale will be lost" : "New tale";
        return _saved is null ? ["New tale", "Quit"] : ["Go on", start, "Quit"];
    }

    private void MoveChoice(int count)
    {
        var step = (Input.IsRepeated(Keys.Down, Keys.S) ? 1 : 0) - (Input.IsRepeated(Keys.Up, Keys.W) ? 1 : 0);
        _choice = (_choice + step + count) % count;
        _isSure &= step == 0;
    }

    private bool IsConfirmed()
    {
        return Input.IsPressed(Keys.Space, Keys.Enter);
    }

    private void Begin(TaleData? data)
    {
        _tale = new Tale(Random, data);
        _isSure = false;
        _fade = 1.4f;
        _walked = 0;
        _turned = 0;
        _screen = Screen.Walk;
        _waitsForRelease = true;
        ShowTale();
    }

    private void ShowTale()
    {
        ShowLand();
        _actors.Clear();
        _sparks = new Sparks();
        _snow = new Snow();
        _shownLine = null;
        _sunHeight = GetSunHeight();
        _mirrorYaws.Clear();
        _lastPlace = _tale.Hero.Position;
        _camera.Reset(ToWorld(_tale.Hero.Position), 0);
        MovePeople();
    }

    private void StepPause()
    {
        var items = GetPauseItems();
        MoveChoice(items.Count);
        var turn = (Input.IsPressed(Keys.Right, Keys.D, Keys.V) ? 1 : 0) - (Input.IsPressed(Keys.Left, Keys.A, Keys.C) ? 1 : 0);
        var isConfirmed = IsConfirmed();
        if (_choice == 1 && (turn != 0 || isConfirmed))
        {
            var index = _tale.Stones.ToList().FindIndex(stone => stone.Kind == _tale.SwordStone);
            var next = (index + (turn == 0 ? 1 : turn) + _tale.Stones.Count) % _tale.Stones.Count;
            _tale.SetSwordStone(_tale.Stones[next].Kind);
            _hasChangedStone = true;
            return;
        }

        if (Input.IsPressed(Keys.Escape, Keys.LeftShift) || (isConfirmed && _choice == 0))
        {
            _screen = Screen.Walk;
            _waitsForRelease = true;
        }
        else if (isConfirmed && _choice == 2)
        {
            _screen = Screen.Help;
        }
        else if (isConfirmed)
        {
            Save();
            if (_choice == 4)
            {
                Exit();
            }

            _screen = Screen.Title;
            _choice = 0;
        }
    }

    private List<string> GetPauseItems()
    {
        return ["Go on", $"Stone in the sword: < {_tale.SwordStone} >", "Help", "Save, and back to the menu", "Save, and quit"];
    }

    private void Save()
    {
        if (_save is null)
        {
            return;
        }

        var data = _tale.GetData();
        _saved = _save.Save(data) ? data : _saved;
    }

    private void Walk(float elapsed)
    {
        // waits until the button that closed a menu or a talk is up, because it would also strike
        _waitsForRelease &= Input.IsDown(Keys.Space, Keys.Enter, Keys.LeftShift) || Input.IsMouseDown;
        if (Input.IsPressed(Keys.Escape, Keys.Enter) && !_waitsForRelease && _tale.Talk is null)
        {
            _screen = Screen.Pause;
            _choice = 0;
            _isMenuOpen = false;
            return;
        }

        if (_tale.Talk is not null)
        {
            _isMenuOpen = false;
            StepTalk(elapsed);
        }

        var orders = _tale.Talk is null ? ReadOrders() : default;
        _isChoosing = orders.IsChoosing;
        _tale.Step(orders, elapsed);
        foreach (var item in _tale.TakeEvents())
        {
            _sounds?.Play(item);
            Show(item);
        }

        var pace = _isChoosing ? Tale.ChoosingPace : 1;
        MovePeople();
        foreach (var actor in GetActors())
        {
            actor.Update(_tale.Land, elapsed, pace);
        }

        _sparks.Update(elapsed * pace);
        if (_land.IsSnowy)
        {
            _snow.Update(_land, [_tale.Hero, _tale.Neve], elapsed);
        }

        var stick = Input.RightStick * StickSpeed * elapsed;
        var mouse = Input.MouseMove * MouseSpeed;
        var keys = ((Input.IsDown(Keys.Right) ? 1 : 0) - (Input.IsDown(Keys.Left) ? 1 : 0)) * StickSpeed * elapsed;
        var turn = _tale.Talk is null && !_isChoosing ? new Vector2(-stick.X - mouse.X - keys, (stick.Y * 0.7f) - mouse.Y) : Vector2.Zero;
        _turned += MathF.Abs(turn.X);
        _walked += Vector2.Distance(_tale.Hero.Position, _lastPlace);
        _lastPlace = _tale.Hero.Position;
        Vector3? partner = _tale.Talk is not null && _tale.Partner is { } place && Vector2.Distance(place, _tale.Hero.Position) < 16 ? ToWorld(place) : null;
        _camera.Update(_tale.Land, _tale.Hero, ToWorld(_tale.Hero.Position), turn, partner, _tale.Neve.Position, _tale.IsFighting, elapsed);
    }

    private void StepTalk(float elapsed)
    {
        if (_tale.CurrentLine != _shownLine)
        {
            _shownLine = _tale.CurrentLine;
            _letters = 0;
        }

        _letters += LetterSpeed * elapsed;
        if (_waitsForRelease || !(IsConfirmed() || Input.IsClicked || Input.IsPressed(Keys.LeftShift)))
        {
            return;
        }

        if (_letters < _shownLine!.Text.Length)
        {
            _letters = _shownLine.Text.Length;
            return;
        }

        _tale.Continue();
        _waitsForRelease = _tale.Talk is null;
    }

    private Orders ReadOrders()
    {
        var stick = Input.Stick;
        var keys = new Vector2(
            (Input.IsDown(Keys.D) ? 1 : 0) - (Input.IsDown(Keys.A) ? 1 : 0),
            (Input.IsDown(Keys.W) ? 1 : 0) - (Input.IsDown(Keys.S) ? 1 : 0));
        var move = _camera.ToGround(stick.Length() > 0.2f ? stick : keys);
        var command = ReadCommand(out var isChoosing);
        var isActing = !_waitsForRelease && !isChoosing;
        var isPressed = isActing && (Input.IsPressed(Keys.Space) || Input.IsClicked);
        var isUsing = isPressed && _tale.FindUse() is not null;
        // keeps the sword down after a use, until the button is up
        _waitsForRelease |= isUsing;
        return new Orders(
            isChoosing ? Vector2.Zero : move, isActing && !isUsing && (Input.IsDown(Keys.Space) || Input.IsMouseDown),
            Input.IsDown(Keys.LeftControl) || Input.IsRightMouseDown, isActing && Input.IsPressed(Keys.LeftShift), isUsing, isChoosing, command);
    }

    private Command? ReadCommand(out bool isChoosing)
    {
        // opens with one press and stays open, because a button to hold and a stick to move are too much in a fight
        _isMenuOpen = _tale.Hero.IsAlive && _isMenuOpen != Input.IsPressed(Keys.Tab, Keys.Q);
        isChoosing = _isMenuOpen;
        // gives the orders at once to the players who know them
        Keys[] direct = [Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5, Keys.D6, Keys.D7, Keys.D8, Keys.D9];
        var number = Array.FindIndex(direct, key => Input.IsPressed(key));
        if (number >= 0)
        {
            return (Command)number;
        }

        _wheel += Input.WheelMove / 120f;
        var turns = (int)_wheel;
        _wheel -= turns;
        if (!isChoosing)
        {
            var change = (Input.IsPressed(Keys.V) ? 1 : 0) - (Input.IsPressed(Keys.C) ? 1 : 0) - turns;
            if (change != 0)
            {
                _tale.ChangeSpell(change);
            }

            return Input.IsPressed(Keys.F) ? Command.Potion : Input.IsPressed(Keys.R) ? Command.Crescendo : Input.IsPressed(Keys.E) ? (Command)_tale.Spell : null;
        }

        if (Input.IsPressed(Keys.LeftShift))
        {
            _isMenuOpen = false;
            _waitsForRelease = true;
            return null;
        }

        var step = (Input.IsRepeated(Keys.Down, Keys.S) ? 1 : 0) - (Input.IsRepeated(Keys.Up, Keys.W) ? 1 : 0) - turns;
        var count = Enum.GetValues<Command>().Length;
        _command = (((_command + step) % count) + count) % count;
        var isConfirmed = Input.IsPressed(Keys.Space) || Input.IsClicked;
        _waitsForRelease |= isConfirmed;
        _isMenuOpen &= !isConfirmed;
        return isConfirmed ? (Command)_command : null;
    }

    private void Show(TaleEvent item)
    {
        var place = ToWorld(item.Position);
        var chest = place + new Vector3(0, 1.2f, 0);
        switch (item.Kind)
        {
            case TaleEventKind.Slash:
                GetActor(_tale.Hero).Slash(item.Amount, _tale.Hero.StateDuration);
                break;
            case TaleEventKind.Hit when item.Actor!.IsFoe:
                _sparks.Burst(chest, 7, 4, ValeHud.GetColor(_tale.SwordStone));
                _sparks.Show($"{item.Amount}", place + new Vector3(0, GetActor(item.Actor).Height, 0), s_paper);
                break;
            case TaleEventKind.Hit:
                _sparks.Show($"{item.Amount}", place + new Vector3(0, 2.4f, 0), new Color(224, 120, 96));
                break;
            case TaleEventKind.Heal:
                _sparks.Burst(place, 22, 1.4f, ValeHud.GetColor(StoneKind.Dawn), 0.2f, 1.2f, -2);
                _sparks.Show($"+{item.Amount}", place + new Vector3(0, 2.4f, 0), new Color(160, 214, 150));
                break;
            case TaleEventKind.Block when item.Actor!.IsFoe:
                _sparks.Burst(chest + (new Vector3(item.Actor.Facing.X, 0, item.Actor.Facing.Y) * 0.7f), 9, 3, s_paper);
                break;
            case TaleEventKind.Block or TaleEventKind.PerfectBlock:
                var front = new Vector3(_tale.Hero.Facing.X, 0, _tale.Hero.Facing.Y) * 0.6f;
                var isPerfect = item.Kind == TaleEventKind.PerfectBlock;
                _sparks.Burst(chest + front, isPerfect ? 20 : 8, isPerfect ? 6 : 3, isPerfect ? ValeHud.Gold : s_paper);
                break;
            case TaleEventKind.Burst:
                _sparks.Burst(chest, 34, 6, ValeHud.GetColor(StoneKind.Ember), 0.3f, 0.8f, 2);
                break;
            case TaleEventKind.Frost:
                _sparks.Ring(place + new Vector3(0, 0.8f, 0), 13, ValeHud.GetColor(StoneKind.Frost), 0.6f);
                break;
            case TaleEventKind.Crescendo:
                GetActor(_tale.Hero).Act("Spellcast_Raise", 1);
                _sparks.Ring(place + new Vector3(0, 0.7f, 0), 15, ValeHud.Gold, 0.65f);
                _sparks.Ring(place + new Vector3(0, 1.5f, 0), 11, ValeHud.Gold, 0.8f);
                break;
            case TaleEventKind.Death:
                _sparks.Burst(chest, 16, 1.6f, new Color(150, 150, 190), 0.2f, 1.3f, -1.5f);
                break;
            case TaleEventKind.LevelUp:
                Tell($"Level {item.Amount}: more health and attack");
                _sparks.Burst(place, 30, 1.8f, ValeHud.Gold, 0.2f, 1.4f, -2.5f);
                break;
            case TaleEventKind.StoneGrows:
                Tell($"The {item.Text} stone sings louder: level {item.Amount}");
                break;
            case TaleEventKind.StoneTaken:
                Tell($"{item.Text}: a new spell, and a new voice in the song");
                _sparks.Burst(chest, 40, 2.4f, ValeHud.GetColor(Enum.Parse<StoneKind>(item.Text)), 0.24f, 1.8f, -1);
                Save();
                break;
            case TaleEventKind.ChestOpened:
                Tell(item.Text);
                Save();
                break;
            case TaleEventKind.EchoHeard:
                _sparks.Burst(chest, 24, 1.4f, new Color(196, 186, 226), 0.2f, 1.6f, -1);
                Save();
                break;
            case TaleEventKind.Rest:
                _fade = 1.2f;
                Tell("Rested. The tale is saved");
                Save();
                break;
            case TaleEventKind.Return:
                _fade = 1.3f;
                _camera.Reset(ToWorld(_tale.Hero.Position), 0);
                Tell("The stone brings Rowan back");
                break;
            case TaleEventKind.GateOpened:
                Tell(_land.Kind switch
                {
                    LandKind.Island => "The way to the first stone is open",
                    LandKind.Harbour => "The sea gate is open",
                    LandKind.Deep => "The lower door is open",
                    _ => "The pass is open"
                });
                Save();
                break;
            case TaleEventKind.AreaFound:
                Tell(item.Text);
                break;
            case TaleEventKind.Gale:
                GetActor(_tale.Hero).Act("Spellcast_Raise", 0.5f);
                _sparks.Ring(place + new Vector3(0, 0.6f, 0), 17, ValeHud.GetColor(StoneKind.Gale), 0.5f);
                _sparks.Ring(place + new Vector3(0, 1.4f, 0), 14, ValeHud.GetColor(StoneKind.Gale), 0.5f);
                break;
            case TaleEventKind.LampLit:
                _sparks.Burst(place + new Vector3(0, 2.6f, 0), 26, 1.6f, s_flame, 0.2f, 1.6f, -1);
                if (item.Text.Length > 0)
                {
                    Tell(item.Text);
                    Save();
                }

                break;
            case TaleEventKind.Note:
                _sparks.Burst(chest, 10, 1.1f, new Color(Tunes.Colors[item.Amount]), 0.2f, 1.1f, -1);
                break;
            case TaleEventKind.WrongNote:
                Tell(item.Text);
                break;
            case TaleEventKind.BellRung:
                _sparks.Ring(place + new Vector3(0, 1.2f, 0), 9, s_paper, 1.1f);
                _sparks.Burst(chest, 40, 2.2f, ValeHud.Gold, 0.22f, 1.8f, -1);
                if (item.Text.Length > 0)
                {
                    Tell(item.Text);
                    Save();
                }

                break;
            case TaleEventKind.Chime:
                _sparks.Ring(place + new Vector3(0, 1, 0), 6, ValeHud.GetColor(StoneKind.Chime), 0.7f);
                break;
            case TaleEventKind.Tide:
                GetActor(_tale.Hero).Act("Spellcast_Raise", 0.5f);
                _sparks.Ring(place + new Vector3(0, 0.6f, 0), 13, ValeHud.GetColor(StoneKind.Tide), 0.6f);
                break;
            case TaleEventKind.VoiceTaken:
                _sparks.Burst(chest, 24, 1.4f, new Color(Harbour.Voices[item.Amount].Color), 0.2f, 1.6f, -1);
                Save();
                break;
            case TaleEventKind.VoiceHome:
                _sparks.Burst(place + new Vector3(0, 2.2f, 0), 40, 1.8f, new Color(Harbour.Voices[item.Amount].Color), 0.22f, 1.9f, -1);
                Tell(item.Text);
                Save();
                break;
            case TaleEventKind.Wave:
                _sparks.Burst(place + new Vector3(0, 0.6f, 0), 26, 4, ValeHud.GetColor(StoneKind.Tide), 0.24f, 0.9f, 3);
                break;
            case TaleEventKind.Landed:
                _sparks.Ring(place + new Vector3(0, 0.3f, 0), 9, new Color(226, 200, 150), 0.45f);
                break;
            case TaleEventKind.DialSleeps:
                _sparks.Burst(place + new Vector3(0, 2, 0), 44, 2, ValeHud.Gold, 0.22f, 1.9f, -1);
                Tell(item.Text);
                Save();
                break;
            case TaleEventKind.Split:
                _sparks.Ring(place + new Vector3(0, 1.2f, 0), 8, new Color(130, 200, 220), 0.8f);
                break;
            case TaleEventKind.Traveled:
                _fade = 1.8f;
                ShowTale();
                Tell(_land.Kind switch
                {
                    LandKind.Feast => "Hearthmere, in the evening",
                    LandKind.Island => "Longnoon",
                    LandKind.Harbour => "Saltwick",
                    LandKind.Deep => "The Old Galleries",
                    _ => "The White Road"
                });
                Save();
                break;
            case TaleEventKind.Refused when item.Text.Length > 0:
                Tell(item.Text);
                break;
            case TaleEventKind.BossDown:
                _fade = 0.8f;
                Save();
                break;
            case TaleEventKind.Finished:
                _screen = Screen.End;
                Save();
                break;
        }
    }

    private void Tell(string news)
    {
        _news = news;
        _newsTime = 0;
    }

    /// <summary>
    /// Finds the next thing to teach, when it is useful.
    /// </summary>
    private string? GetHint()
    {
        var isPad = Input.Device == InputDevice.GamePad;
        if (_tale.Chapter == Chapter.TheQuiet)
        {
            return _walked < 3 ? $"{(isPad ? "Left stick" : "W A S D")}: walk" : _turned < 0.5f ? $"{(isPad ? "Right stick" : "Mouse")}: look around" : null;
        }

        if (_tale.IsCalm)
        {
            return null;
        }

        var hero = _tale.Hero;
        if (hero.Health < hero.MaxHealth * 0.4f && _tale.Potions > 0)
        {
            return $"{GetName(Keys.F)}: drink a potion";
        }

        if (_tale.IsFighting)
        {
            return !_tale.Has("Did slash") ? $"{GetName(Keys.Space)}: strike, again and again while it is held"
                : _tale.Crescendo >= Tale.MaxCrescendo ? $"{GetName(Keys.R)}: Crescendo"
                : !_tale.Has("Did command") && _tale.GetObstacle((Command)_tale.Spell) is null ? $"{GetName(Keys.E)}: cast {_tale.Spell}"
                : !_tale.Has("Did block") ? $"{GetName(Keys.LeftControl)}: hold the shield up"
                : !_tale.Has("Did dash") ? $"{GetName(Keys.LeftShift)}: dash away from a blow"
                : !_tale.Has("Did choose") && _tale.Stones.Count > 1 ? $"{GetName(Keys.Tab)}: the time almost stops, choose another spell" : null;
        }

        return _tale.Stones.Count > 1 && !_hasChangedStone && _tale.SwordStone == StoneKind.Ember ? $"{GetName(Keys.Escape)}: map, and another stone for the sword"
            : hero.Health < hero.MaxHealth * 0.5f ? "Rest at a green light to heal"
            : IsShrineNew() ? "The green light is a shrine: rest there to heal and save" : null;

        bool IsShrineNew()
        {
            var shrines = _tale.Land.Marks.Where(mark => mark.Kind == LandmarkKind.Shrine).ToList();
            return !shrines.Exists(mark => _tale.Has(mark.Name)) && shrines.Exists(mark => Vector2.Distance(mark.Position, hero.Position) < 22);
        }
    }

    private IEnumerable<Actor> GetActors()
    {
        foreach (var gone in _actors.Keys.Where(fighter => fighter.IsFoe && !_tale.Foes.Contains(fighter)).ToList())
        {
            _actors.Remove(gone);
        }

        var people = _people.Where(person => _tale.IsThere(person.Key)).Select(person => person.Value);
        return _tale.Foes.Append(_tale.Hero).Append(_tale.Neve).Select(GetActor).Concat(people);
    }

    private Actor GetActor(Fighter fighter)
    {
        if (!_actors.TryGetValue(fighter, out var actor))
        {
            var (name, weapon) = fighter.Kind switch
            {
                FighterKind.Hero => ("heroes/Knight", null),
                FighterKind.Neve => ("heroes/Mage", null),
                FighterKind.Minion => ("skeletons/Skeleton_Minion", null),
                FighterKind.Rogue => ("skeletons/Skeleton_Rogue", "skeletons/Skeleton_Blade"),
                FighterKind.Warrior => ("skeletons/Skeleton_Warrior", "skeletons/Skeleton_Axe"),
                FighterKind.Drifter => ("skeletons/Skeleton_Minion", null),
                FighterKind.Bearer => ("skeletons/Skeleton_Warrior", "skeletons/Skeleton_Axe"),
                FighterKind.Digger => ("skeletons/Skeleton_Warrior", "skeletons/Skeleton_Axe"),
                FighterKind.Shade => ("skeletons/Skeleton_Rogue", "skeletons/Skeleton_Blade"),
                FighterKind.Listener or FighterKind.Reflection => ("heroes/Knight", null),
                FighterKind.Lampwarden => ("heroes/Rogue_Hooded", "skeletons/Skeleton_Staff"),
                FighterKind.Boarder => ("skeletons/Skeleton_Rogue", "skeletons/Skeleton_Blade"),
                FighterKind.Harpooner => ("skeletons/Skeleton_Minion", "skeletons/Skeleton_Crossbow"),
                FighterKind.Hauler => ("skeletons/Skeleton_Warrior", "skeletons/Skeleton_Axe"),
                FighterKind.Captain => ("heroes/Barbarian", null),
                FighterKind.Basker => ("skeletons/Skeleton_Minion", null),
                FighterKind.Sentinel => ("skeletons/Skeleton_Warrior", "skeletons/Skeleton_Axe"),
                FighterKind.Solenne => ("heroes/Rogue", "heroes/sword_2handed_color"),
                _ => ("skeletons/Skeleton_Mage", (string?)"skeletons/Skeleton_Staff")
            };
            var shield = fighter.Kind switch
            {
                FighterKind.Bearer or FighterKind.Sentinel => GetModel("skeletons/Skeleton_Shield_Large_A"),
                FighterKind.Boarder => GetModel("skeletons/Skeleton_Blade"),
                _ => null
            };
            actor = new Actor(GetModel(name), fighter, fighter.Style.Size, weapon is null ? null : GetModel(weapon), GetFrost(fighter, name),
                fighter.Kind is FighterKind.Lampwarden or FighterKind.Captain or FighterKind.Solenne ? "2H_Melee_Idle" : "Idle", shield,
                fighter.Kind == FighterKind.Lampwarden ? GetModel("halloween/lantern_standing") : null);
            actor.Update(_tale.Land, 0, 1);
            _actors[fighter] = actor;
        }

        return actor;
    }

    /// <summary>
    /// Gets the texture of somebody who is taken by the cold or by the crystal, or nothing for the others.
    /// </summary>
    private Texture2D? GetFrost(Fighter fighter, string model)
    {
        if (_land.Kind == LandKind.Vale || !fighter.IsFoe)
        {
            return null;
        }

        if (!_frozen.TryGetValue(fighter.Kind, out var texture))
        {
            var (paint, saturation) = fighter.Kind switch
            {
                FighterKind.Lampwarden => (new Vector3(0.86f, 1.12f, 1.4f), 0.1f),
                FighterKind.Digger => (new Vector3(1.24f, 0.98f, 0.72f), 0.2f),
                FighterKind.Shade => (new Vector3(1.04f, 0.88f, 1.34f), 0.2f),
                FighterKind.Hummer => (new Vector3(0.72f, 1.2f, 1.16f), 0.2f),
                FighterKind.Listener => (new Vector3(0.8f, 1.3f, 1.5f), 0.12f),
                FighterKind.Reflection => (new Vector3(1.12f, 1, 1.5f), 0.12f),
                FighterKind.Boarder => (new Vector3(0.82f, 1.06f, 1.12f), 0.35f),
                FighterKind.Harpooner => (new Vector3(1.1f, 1.04f, 0.82f), 0.3f),
                FighterKind.Hauler => (new Vector3(0.8f, 0.98f, 0.84f), 0.35f),
                FighterKind.Basker => (new Vector3(1.24f, 1.06f, 0.76f), 0.3f),
                FighterKind.Dazzler => (new Vector3(1.3f, 1.16f, 0.72f), 0.35f),
                FighterKind.Sentinel => (new Vector3(1.16f, 0.98f, 0.74f), 0.35f),
                FighterKind.Solenne => (Faces.Get(Landmarks.Solenne).Paint, Faces.Get(Landmarks.Solenne).Saturation),
                FighterKind.Captain => (new Vector3(0.84f, 0.95f, 1.1f), 0.5f),
                _ => (new Vector3(0.78f, 0.98f, 1.22f), 0.3f)
            };
            var source = _renderer.GetTexture(GetModel(model).Parts.First(part => part.Image is not null).Image);
            _frozen[fighter.Kind] = texture = Paint.Apply(GraphicsDevice, source, paint, saturation);
            _paints.Add(texture);
        }

        return texture;
    }

    private void AddPerson(Landmark mark)
    {
        var face = Faces.Get(mark.Title);
        var body = GetModel($"heroes/{face.Model}");
        Texture2D? texture = null;
        if (face.Paint != Vector3.One)
        {
            texture = Paint.Apply(GraphicsDevice, _renderer.GetTexture(body.Parts.First(part => part.Image is not null).Image), face.Paint, face.Saturation);
            _paints.Add(texture);
        }

        _people[mark] = new Actor(body, null, face.Scale, null, texture, face.Rest);
    }

    /// <summary>
    /// Turns the people of the valley to the one who talks to them.
    /// </summary>
    private void MovePeople()
    {
        foreach (var (mark, actor) in _people)
        {
            var (name, place) = (mark.Name, mark.Position);
            actor.Position = ToWorld(place);
            var way = _tale.Hero.Position - place;
            var yaw = way.Length() < 7 && _screen != Screen.Title ? Actor.GetYaw(way) : name == Landmarks.Pim ? 1.2f : name == Landmarks.Brann ? -1.4f : 0.3f;
            actor.Yaw += MathHelper.WrapAngle(yaw - actor.Yaw) * 0.08f;
            if (_screen == Screen.Title)
            {
                actor.Update(_tale.Land, 1 / 60f, 1);
            }
        }
    }

    private GltfModel GetModel(string name)
    {
        if (!_models.TryGetValue(name, out var model))
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Assets", name);
            _models[name] = model = GltfModel.Load(File.Exists($"{path}.glb") ? $"{path}.glb" : $"{path}.gltf");
        }

        return model;
    }

    /// <summary>
    /// Draws the sky as a wide ring around the camera, from the color of the fog to the one of the top.
    /// </summary>
    private void DrawSky(Matrix view, Matrix projection)
    {
        const int sides = 24;
        const float radius = 260;
        var (low, high) = (new Color(_look.Horizon), new Color(_look.Zenith));
        Shapes.BlendState = BlendState.Opaque;
        Shapes.Begin(view, projection);
        (float Height, float Radius, Color Color)[] rings =
        [
            (-60, radius, low), (12, radius, low), (90, radius * 0.93f, Color.Lerp(low, high, 0.55f)), (190, radius * 0.6f, Color.Lerp(low, high, 0.9f)), (240, 0, high)
        ];
        for (var ring = 1; ring < rings.Length; ring++)
        {
            for (var i = 0; i < sides; i++)
            {
                var (a, b) = (GetPlace(rings[ring - 1], i), GetPlace(rings[ring - 1], i + 1));
                var (c, d) = (GetPlace(rings[ring], i + 1), GetPlace(rings[ring], i));
                var (bottom, top) = (rings[ring - 1].Color, rings[ring].Color);
                Shapes.Triangle(a, b, c, bottom, bottom, top);
                Shapes.Triangle(a, c, d, bottom, top, top);
            }
        }

        if (_land.Kind == LandKind.Island)
        {
            DrawSun();
        }

        if (_land.Kind == LandKind.Feast || _tale.Chapter == Chapter.TheEvening)
        {
            DrawStars();
        }

        Shapes.End();

        void DrawSun()
        {
            var (sin, cos) = MathF.SinCos(_sunHeight);
            var way = new Vector3(s_sunWay.X * cos, sin, s_sunWay.Y * cos);
            var side = Vector3.Normalize(Vector3.Cross(way, Vector3.Up));
            var up = Vector3.Cross(side, way);
            var place = _camera.Position + (way * 200);
            Shapes.BlendState = BlendState.AlphaBlend;
            // stays pale gold and without a hard border, because a real sun would blind
            Shapes.Disc(place, side * 46, up * 46, s_flame * 0.3f, Color.Transparent);
            const int count = 48;
            for (var i = 0; i < count; i++)
            {
                var (a, b) = (GetRim(i), GetRim(i + 1));
                Shapes.Triangle(place, place + (a * 12), place + (b * 12), s_sunDisc, s_sunDisc, s_sunDisc);
                Shapes.Triangle(place + (a * 12), place + (a * 14), place + (b * 14), s_sunDisc, Color.Transparent, Color.Transparent);
                Shapes.Triangle(place + (a * 12), place + (b * 14), place + (b * 12), s_sunDisc, Color.Transparent, s_sunDisc);
            }

            Vector3 GetRim(int index)
            {
                var (y, x) = MathF.SinCos(index * MathHelper.TwoPi / count);
                return (side * x) + (up * y);
            }
        }

        void DrawStars()
        {
            var random = new Random(21);
            for (var i = 0; i < 90; i++)
            {
                var (sin, cos) = MathF.SinCos(0.5f + (0.8f * random.NextSingle()));
                var (z, x) = MathF.SinCos(random.NextSingle() * MathHelper.TwoPi);
                var way = new Vector3(x * cos, sin, z * cos);
                var side = Vector3.Normalize(Vector3.Cross(way, Vector3.Up)) * (0.7f + (0.5f * random.NextSingle()));
                Shapes.Disc(_camera.Position + (way * 190), side, Vector3.Cross(side, way), new Color(236, 226, 210), new Color(_look.Zenith));
            }
        }

        Vector3 GetPlace((float Height, float Radius, Color Color) ring, int index)
        {
            var angle = index * MathHelper.TwoPi / sides;
            return _camera.Position + new Vector3(MathF.Cos(angle) * ring.Radius, ring.Height, MathF.Sin(angle) * ring.Radius);
        }
    }

    /// <summary>
    /// Colors the glass of the three lanterns that wait, because a glow alone looks like the one of the other lanterns.
    /// </summary>
    private void DrawGlass()
    {
        foreach (var voice in Harbour.Voices)
        {
            var place = ToWorld(Harbour.GetLantern(voice)) + (PostLantern * 1.15f) - new Vector3(0, 0.3f, 0);
            Shapes.Box(place, new Vector3(0.5f, 0.56f, 0.5f), new Color(voice.Color * (_tale.Has(Tale.GetHome(voice)) ? 1 : 0.8f)));
        }
    }

    private void DrawWater()
    {
        // breathes slowly, like calm water
        var center = new Vector3(_tale.Land.Lake.X, Land.WaterLevel + (0.03f * MathF.Sin(_time * 0.7f)), _tale.Land.Lake.Y);
        var deep = Color.Lerp(new Color(52, 92, 116), new Color(_look.Zenith), 0.3f);
        Shapes.Disc(center, Land.LakeRadius + 3, deep * 0.86f, Color.Lerp(deep, new Color(130, 170, 170), 0.4f) * 0.6f);
    }

    private void DrawLandmarks()
    {
        // changes the model of the arch, because an open pass must look open
        var arch = ToWorld(_tale.Land.Gate + new Vector2(0, 1.2f));
        _scenery.DrawModel(_tale.IsGateOpen ? "halloween/arch" : "halloween/arch_gate", Matrix.CreateScale(1.35f) * Matrix.CreateTranslation(arch));
        if (_land.Kind == LandKind.Island)
        {
            DrawDials();
        }

        foreach (var mark in _tale.Land.Marks)
        {
            var place = ToWorld(mark.Position);
            var model = mark.Kind switch
            {
                LandmarkKind.Shrine => "halloween/shrine",
                LandmarkKind.Chest => "dungeon/chest_gold",
                LandmarkKind.Stone => "halloween/plaque_candles",
                LandmarkKind.Wheel => "craft/wheel",
                LandmarkKind.Lamp or LandmarkKind.Brazier => "halloween/lantern_standing",
                _ => null
            };
            if (model is not null)
            {
                var scale = mark.Kind switch
                {
                    LandmarkKind.Chest => 0.8f,
                    LandmarkKind.Shrine => 1.25f,
                    LandmarkKind.Wheel => 1.6f,
                    _ => mark.IsLamp ? mark.LampSize : 1
                };
                _scenery.DrawModel(model, Matrix.CreateScale(scale) * Matrix.CreateTranslation(mark.IsLamp ? GetLampTop(mark) : place), mark.IsLamp && !IsLit(mark));
            }
        }
    }

    private void DrawDials()
    {
        foreach (var dial in Dials.All)
        {
            var turns = _tale.GetTurns(dial);
            for (var i = 0; i < dial.Mirrors.Count; i++)
            {
                var name = dial.GetMirror(i);
                // a dial that sleeps keeps the light, so its mirrors stay as they were
                var goal = Actor.GetYaw(Dial.Ways[_tale.Has(dial.Name) ? GetSolved(dial, i) : turns[i]]);
                var yaw = _mirrorYaws.GetValueOrDefault(name, goal);
                _mirrorYaws[name] = yaw += MathHelper.WrapAngle(goal - yaw) * 0.16f;
                _scenery.DrawModel("craft/mirror", Matrix.CreateRotationY(yaw) * Matrix.CreateTranslation(ToWorld(dial.Mirrors[i]) + new Vector3(0, 0.9f, 0)));
            }

            _scenery.DrawModel("crystal/pale", Matrix.CreateScale(0.62f) * Matrix.CreateTranslation(ToWorld(dial.Crystal) + new Vector3(0, 0.95f, 0)));
        }

        if (_tale.Chapter == Chapter.TheEvening)
        {
            // leaves the great sword in the ground, where the dance ended
            _scenery.DrawModel("heroes/sword_2handed_color",
                Matrix.CreateRotationX(MathHelper.Pi - 0.08f) * Matrix.CreateScale(1.45f) * Matrix.CreateTranslation(ToWorld(_land.Arena) + new Vector3(0, 2.2f, 0)));
        }

        static int GetSolved(Dial dial, int index)
        {
            var next = index + 1 < dial.Mirrors.Count ? dial.Mirrors[index + 1] : dial.Crystal;
            return Array.FindIndex(Dial.Ways, way => Vector2.Distance(Vector2.Normalize(next - dial.Mirrors[index]), way) < 0.01f);
        }
    }

    /// <summary>
    /// Hangs small lights high on the rock of the galleries. They stay still, as stars do.
    /// </summary>
    private static Vector4[] CreateWorms(Land land)
    {
        var random = new Random(12);
        var worms = new List<Vector4>();
        for (var i = 0; i < 40000 && worms.Count < 1400; i++)
        {
            var place = new Vector2(((random.NextSingle() * 2) - 1) * Land.HalfWidth, Land.North + (random.NextSingle() * (Land.South - Land.North)));
            var height = land.GetHeight(place);
            // looks for the steep rock, because the top of it is never seen from the ground
            if (height > 4.5f && MathF.Abs(height - land.GetHeight(place + new Vector2(0.7f, 0.7f))) + MathF.Abs(height - land.GetHeight(place + new Vector2(0.7f, -0.7f))) > 1.6f)
            {
                worms.Add(new Vector4(place.X, height + 0.25f, place.Y, 0.5f + (0.8f * random.NextSingle())));
            }
        }

        return [.. worms];
    }

    private static bool IsPost(Prop prop)
    {
        return prop.Model.EndsWith("post_lantern", StringComparison.Ordinal);
    }

    /// <summary>
    /// Gets the top of the pillar of a lamp, where its lantern stands.
    /// </summary>
    private Vector3 GetLampTop(Landmark mark)
    {
        return ToWorld(mark.Position) + new Vector3(0, WhiteRoad.PillarHeight * WhiteRoad.PillarScale * mark.LampSize, 0);
    }

    /// <summary>
    /// Gets if the last words of the road are said, while the high lamp already burns.
    /// </summary>
    private bool IsFlameUp => _tale.Talk?.End == TalkEnd.FinishRoad && _tale.LineIndex > 0;

    private bool IsLit(Landmark mark)
    {
        return mark.Kind == LandmarkKind.Brazier ? !_tale.IsThere(mark) : _tale.Has(mark.Name) || (IsFlameUp && mark.Name == Landmarks.HighLamp);
    }

    /// <summary>
    /// Tells if a small lamp burns. It follows the nearest great lamp, as Hild says.
    /// </summary>
    private bool IsPostLit(Prop post)
    {
        return IsLit(_land.Marks.Where(mark => mark.Kind == LandmarkKind.Lamp && mark.Name != Landmarks.HighLamp)
            .MinBy(mark => Vector2.Distance(mark.Position, post.Position))!);
    }

    /// <summary>
    /// Draws the fire of the inn with solid colors, because added light is lost on the snow. It sways slowly, and never flickers.
    /// </summary>
    private void DrawFire(Matrix camera)
    {
        var foot = ToWorld(_land.Square) + new Vector3(0, 0.55f, 0);
        foreach (var (shift, size, color) in new[]
        {
            (-0.42f, 0.8f, new Color(206, 104, 58)), (0.45f, 0.95f, new Color(206, 104, 58)), (0, 1.3f, new Color(222, 128, 66)), (0.04f, 0.8f, new Color(246, 196, 112))
        })
        {
            var root = foot + (camera.Right * shift) + (camera.Backward * (size < 1 && MathF.Abs(shift) < 0.1f ? 0.2f : 0));
            var top = root + new Vector3(0, 1.25f * size, 0) + (camera.Right * (0.12f * MathF.Sin((_time * 1.6f) + (shift * 5))));
            var (left, right) = (root + (((camera.Left * 0.42f) + new Vector3(0, 0.36f, 0)) * size), root + (((camera.Right * 0.42f) + new Vector3(0, 0.36f, 0)) * size));
            Shapes.Triangle(left, right, top, color);
            Shapes.Triangle(left, right, root, color);
        }
    }

    private Vector3 GetCrystal(Landmark shrine)
    {
        return ToWorld(shrine.Position) + new Vector3(0, 3.5f + (0.08f * MathF.Sin((_time * 1.3f) + shrine.Position.X)), 0);
    }

    /// <summary>
    /// Draws the sign of the shrines. It is solid, because added light would turn it white.
    /// </summary>
    private void DrawCrystals()
    {
        foreach (var place in _tale.Land.Marks.Where(mark => mark.Kind == LandmarkKind.Shrine).Select(GetCrystal))
        {
            for (var i = 0; i < 4; i++)
            {
                var angle = (_time * 0.4f) + (i * MathHelper.PiOver2);
                var (a, b) = (GetSide(angle) * 0.42f, GetSide(angle + MathHelper.PiOver2) * 0.42f);
                foreach (var end in new[] { new Vector3(0, 0.85f, 0), new Vector3(0, -0.85f, 0) })
                {
                    // leaves out the back, which would show through the front
                    var face = Vector3.Cross(a - end, b - end) * MathF.Sign(-end.Y);
                    if (Vector3.Dot(face, _camera.Position - place - end) > 0)
                    {
                        var light = 0.72f + (0.18f * Vector3.Dot(Vector3.Normalize(face), -Vector3.Normalize(Scenery.SunDirection)));
                        Shapes.Triangle(place + a, place + b, place + end, new Color(ValeHud.ShrineLight.ToVector3() * light));
                    }
                }
            }
        }

        static Vector3 GetSide(float angle)
        {
            return new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
        }
    }

    /// <summary>
    /// Draws all that gives light: the stones, the echoes, the shrines, the bolts and the sparks.
    /// </summary>
    private void DrawLights(Matrix view, Matrix projection, Matrix camera, List<Actor> actors)
    {
        Shapes.BlendState = BlendState.Additive;
        Shapes.Begin(view, projection);
        foreach (var mark in _tale.Land.Marks.Where(mark => Vector2.Distance(mark.Position, _tale.Hero.Position) < 90))
        {
            var place = ToWorld(mark.Position);
            var wave = MathF.Sin((_time * 1.3f) + mark.Position.X);
            if (mark.Kind == LandmarkKind.Shrine)
            {
                var isLit = _tale.Has(mark.Name);
                var strength = isLit ? 1 : 0.75f;
                var crystal = GetCrystal(mark);
                Beam(crystal, 1.5f, 11, ValeHud.ShrineLight * (0.56f * strength));
                // goes down too, because the light would end with a hard line across the crystal
                Beam(crystal, 1.5f, -3, ValeHud.ShrineLight * (0.56f * strength));
                Glow(crystal, 1.9f, ValeHud.ShrineLight * (0.4f * strength));
            }
            else if (_tale.IsThere(mark) && mark.Kind == LandmarkKind.Stone)
            {
                var color = ValeHud.GetColor(Enum.Parse<StoneKind>(mark.Name));
                Glow(place + new Vector3(0, 1.7f + (0.1f * wave), 0), 0.35f, Color.Lerp(color, Color.White, 0.4f));
                Glow(place + new Vector3(0, 1.7f + (0.1f * wave), 0), 1.5f, color * 0.55f);
            }
            else if (_tale.IsThere(mark) && mark.Kind == LandmarkKind.Echo && _tale.HasNeve)
            {
                for (var i = 0; i < 5; i++)
                {
                    var angle = (_time * 0.7f) + (i * MathHelper.TwoPi / 5);
                    Glow(place + new Vector3(MathF.Cos(angle) * 0.6f, 1.2f + (0.35f * MathF.Sin(angle * 1.7f)), MathF.Sin(angle) * 0.6f), 0.28f, new Color(176, 166, 214) * 0.8f);
                }
            }
            else if (_tale.IsThere(mark) && mark.Kind == LandmarkKind.Gate)
            {
                // hangs a curtain of silence between the two sides of the pass
                for (var i = 0; i < 14; i++)
                {
                    var height = ((_time * 0.16f) + (i * 0.618f)) % 1;
                    Glow(ToWorld(_tale.Land.Gate) + new Vector3(((i % 7) - 3) * 0.75f, 0.3f + (height * 4), 0), 0.9f,
                        new Color(96, 92, 140) * (0.5f * MathF.Sin(height * MathF.PI)));
                }
            }
            else if (mark.Kind == LandmarkKind.Grave && _tale.Has(mark.Name))
            {
                Glow(place + new Vector3(0, 0.55f, 0), 0.16f, new Color(255, 226, 170));
                Glow(place + new Vector3(0, 0.55f, 0), 1.5f, new Color(240, 180, 110) * (0.6f + (0.03f * wave)));
            }
            else if (_tale.IsThere(mark) && mark.Kind == LandmarkKind.Grave)
            {
                Glow(place + new Vector3(0, 0.8f, 0), 1.3f, new Color(226, 200, 160) * (0.4f + (0.05f * wave)));
            }
            else if (_tale.IsThere(mark) && mark.Kind == LandmarkKind.Wheel)
            {
                Glow(place + new Vector3(0, 1.8f, 0), 2, ValeHud.Gold * (0.3f + (0.05f * wave)));
            }
            else if (_tale.IsThere(mark) && mark.Kind == LandmarkKind.First)
            {
                Glow(place + new Vector3(0, 2.4f, 0), 3.4f, ValeHud.Gold * (0.4f + (0.04f * wave)));
            }
            else if (_tale.IsThere(mark) && mark.Kind == LandmarkKind.Chest)
            {
                Glow(place + new Vector3(0, 0.9f, 0), 0.9f, new Color(200, 160, 90) * (0.24f + (0.05f * wave)));
            }
        }

        if (_land.Kind == LandKind.Road)
        {
            DrawLamps();
        }
        else if (_land.Kind == LandKind.Deep)
        {
            DrawDeep();
        }
        else if (_land.Kind == LandKind.Harbour)
        {
            DrawHarbour();
        }
        else if (_land.Kind == LandKind.Island)
        {
            DrawNoon();
        }
        else if (_land.Kind == LandKind.Feast)
        {
            foreach (var (prop, place) in _lights)
            {
                DrawLamp(place + Vector3.Transform(PostLantern * prop.Scale, Matrix.CreateRotationY(prop.Turn)), 0.8f, true);
            }
        }

        foreach (var bolt in _tale.Bolts)
        {
            if (bolt.Kind == BoltKind.Harpoon)
            {
                DrawHarpoon(bolt);
                continue;
            }

            if (bolt.Kind == BoltKind.Wave)
            {
                var foam = ToWorld(bolt.Position);
                var fade = MathF.Min(1, bolt.Life * 2);
                Glow(foam + new Vector3(0, 0.5f, 0), 1.25f, new Color(70, 130, 180) * (0.75f * fade));
                Glow(foam + new Vector3(0, 1.15f, 0), 0.7f, new Color(150, 190, 214) * (0.6f * fade));
                continue;
            }

            var color = bolt.Kind switch
            {
                BoltKind.Ember => ValeHud.GetColor(StoneKind.Ember),
                BoltKind.Neve => new Color(190, 180, 140),
                _ when _land.Kind == LandKind.Island => new Color(222, 160, 84),
                _ => new Color(150, 108, 186)
            };
            var place = ToWorld(bolt.Position) + new Vector3(0, 1.3f, 0);
            Glow(place, bolt.Kind == BoltKind.Ember ? 0.65f : 0.42f, color);
            Glow(place, 0.2f, Color.White * 0.7f);
            for (var i = 1; i < 4; i++)
            {
                Glow(place - (new Vector3(bolt.Velocity.X, 0, bolt.Velocity.Y) * (0.025f * i)), 0.36f - (0.07f * i), color * 0.5f);
            }
        }

        foreach (var actor in actors.Where(actor => actor.Fighter is { IsFoe: true, IsAlive: true }))
        {
            if (actor.Fighter!.BurnTime > 0)
            {
                Glow(actor.Position + new Vector3(0, 1.1f, 0), 0.8f, ValeHud.GetColor(StoneKind.Ember) * 0.4f);
            }

            if (actor.Fighter.SlowTime > 0)
            {
                Glow(actor.Position + new Vector3(0, 1, 0), 0.8f, ValeHud.GetColor(StoneKind.Frost) * 0.36f);
            }
        }

        if (_tale.Shield > 0)
        {
            Glow(ToWorld(_tale.Hero.Position) + new Vector3(0, 1.1f, 0), 1.6f, new Color(120, 130, 190) * 0.4f);
        }

        _sparks.Draw(Shapes, camera.Right, camera.Up);
        Shapes.End();
        Shapes.BlendState = BlendState.Opaque;

        void DrawDeep()
        {
            DrawFireLight();
            foreach (var (prop, place) in _lights)
            {
                if (Vector3.Distance(place, _camera.Position) > 60)
                {
                    continue;
                }

                if (IsPost(prop))
                {
                    DrawLamp(place + Vector3.Transform(PostLantern * prop.Scale, Matrix.CreateRotationY(prop.Turn)), 0.7f, true);
                }
                else if (Scenery.FindCrystal(prop.Model) is { } color)
                {
                    Glow(place + new Vector3(0, 1.1f * prop.Scale, 0), 1.9f * prop.Scale, new Color(color) * 0.2f);
                }
            }

            foreach (var mark in _land.Marks)
            {
                var place = ToWorld(mark.Position) + new Vector3(0, 1.4f, 0);
                if (mark.Kind == LandmarkKind.Bell && (_tale.IsThere(mark) || _tale.Has(mark.Name) || mark == _tale.Bell))
                {
                    Glow(place, 2.6f, (_tale.Has(mark.Name) ? ValeHud.Gold : new Color(170, 180, 210)) * 0.4f);
                }
                else if (mark.Kind == LandmarkKind.Crystal && _tale.Bell is { } bell && mark.Name.StartsWith(bell.Name, StringComparison.Ordinal))
                {
                    // rises and falls slowly with the note, because a flash hurts the eyes
                    var strength = _tale.Sound is var (note, loud) && note == mark.Note ? loud : 0;
                    Glow(place, 1.6f + strength, new Color(Tunes.Colors[mark.Note]) * (0.25f + (0.6f * strength)));
                }
            }

            foreach (var worm in _worms)
            {
                var place = new Vector3(worm.X, worm.Y, worm.Z);
                // hides the far ones, because a light smaller than a pixel flickers while the camera moves
                var fade = MathHelper.Clamp((72 - Vector3.Distance(place, _camera.Position)) / 34, 0, 1);
                if (fade > 0)
                {
                    Glow(place, 0.42f * worm.W, new Color(140, 214, 226) * (0.8f * fade));
                }
            }
        }

        void DrawNoon()
        {
            foreach (var dial in Dials.All.Where(dial => Vector2.Distance(dial.Center, _tale.Hero.Position) < 60))
            {
                var top = ToWorld(dial.Crystal) + new Vector3(0, 1.75f, 0);
                if (_tale.Has(dial.Name))
                {
                    Glow(top, 1.9f, ValeHud.Gold * 0.6f);
                    continue;
                }

                // shows where the light goes, which is all that one has to know about the mirrors
                var points = dial.Trace(_tale.GetTurns(dial)).Points;
                for (var i = 1; i < points.Count; i++)
                {
                    var height = ToWorld(dial.Center).Y + 1.76f;
                    var isLost = i == points.Count - 1;
                    DrawBeam(new Vector3(points[i - 1].X, height, points[i - 1].Y), new Vector3(points[i].X, height, points[i].Y), 0.17f,
                        s_sunRay * 0.85f, s_sunRay * (isLost ? 0 : 0.85f));
                    Glow(new Vector3(points[i - 1].X, height, points[i - 1].Y), 0.8f, s_sunRay * 0.5f);
                }

                Glow(top, 1.2f, new Color(150, 170, 220) * 0.3f);
            }

            if (_tale.Boss is not { IsAngry: true } boss || !(boss.IsShining || boss is { State: FighterState.Prepare, Attack: FoeMove.Rays }))
            {
                return;
            }

            // shows the rays before they turn, and lets them come and go softly
            var strength = boss.IsShining ? MathHelper.Clamp((boss.StateDuration - boss.StateTime) * 2, 0, 1) : 0.45f * MathF.Min(1, boss.StateTime / boss.StateDuration);
            var heart = ToWorld(boss.Position) + new Vector3(0, 1.3f, 0);
            foreach (var ray in _tale.GetRays(boss))
            {
                var end = heart + (new Vector3(ray.X, 0, ray.Y) * Tale.RayLength);
                DrawBeam(heart, end, 0.55f, s_sunRay * strength, s_sunRay * (0.25f * strength));
            }

            Glow(heart, 2.4f, s_sunRay * (0.5f * strength));
        }

        // draws two crossed ribbons, so that the light is seen from the side and from above
        void DrawBeam(Vector3 from, Vector3 to, float half, Color start, Color end)
        {
            var way = Vector3.Normalize(to - from);
            foreach (var side in new[] { Vector3.Up * half, Vector3.Normalize(Vector3.Cross(way, Vector3.Up)) * half })
            {
                foreach (var edge in new[] { side, -side })
                {
                    Shapes.Triangle(from, to, to + edge, start, end, Color.Transparent);
                    Shapes.Triangle(from, to + edge, from + edge, start, Color.Transparent, Color.Transparent);
                }
            }
        }

        void DrawHarbour()
        {
            if (_tale.Puller is { } puller)
            {
                DrawRope(puller, ToWorld(_tale.Hero.Position) + new Vector3(0, 1.4f, 0));
            }

            DrawFireLight();
            var waiting = Harbour.Voices.Select(voice => (Voice: voice, Place: Harbour.GetLantern(voice))).ToList();
            foreach (var (prop, place) in _lights.Where(light => Vector3.Distance(light.Place, _camera.Position) < 80))
            {
                var lantern = place + Vector3.Transform(PostLantern * prop.Scale, Matrix.CreateRotationY(prop.Turn));
                if (waiting.FirstOrDefault(entry => entry.Place == prop.Position).Voice is not { } voice)
                {
                    DrawLamp(lantern, 0.7f, true);
                    continue;
                }

                var strength = _tale.Has(Tale.GetHome(voice)) ? 1 : 0.55f;
                var tint = new Color(voice.Color);
                Glow(lantern, 0.34f, Color.Lerp(tint, Color.White, 0.3f) * strength);
                Glow(lantern, 2.6f, tint * (0.7f * strength));
            }

            foreach (var voice in Harbour.Voices.Where(voice => !_tale.Has(voice.Name)))
            {
                DrawVoice(voice, ToWorld(Landmarks.Get(voice.Name).Position) + new Vector3(0, 1.5f, 0));
            }

            if (_tale.Carried is { } carried)
            {
                // floats over the shoulder of the hero, where it hides nobody
                var angle = _time * 0.5f;
                DrawVoice(carried, ToWorld(_tale.Hero.Position) + new Vector3(MathF.Cos(angle) * 0.9f, 2.5f, MathF.Sin(angle) * 0.9f));
            }

            var top = ToWorld(Harbour.Lighthouse) + new Vector3(0, 9.6f, 0);
            Glow(top, 1.2f, new Color(255, 226, 170) * 0.7f);
            Glow(top, 6, s_flame * 0.28f);
        }

        void DrawVoice(LostVoice voice, Vector3 place)
        {
            var tint = new Color(voice.Color);
            place.Y += 0.12f * MathF.Sin(_time * 1.1f);
            Glow(place, 0.32f, Color.Lerp(tint, Color.White, 0.45f));
            Glow(place, 1.5f, tint * 0.6f);
            for (var i = 0; i < 4; i++)
            {
                var angle = (_time * 0.8f) + (i * MathHelper.PiOver2);
                Glow(place + new Vector3(MathF.Cos(angle) * 0.6f, 0.25f * MathF.Sin(angle * 1.6f), MathF.Sin(angle) * 0.6f), 0.18f, tint * 0.8f);
            }
        }

        void DrawHarpoon(Bolt bolt)
        {
            var place = ToWorld(bolt.Position) + new Vector3(0, 1.4f, 0);
            var way = Vector3.Normalize(new Vector3(bolt.Velocity.X, 0, bolt.Velocity.Y));
            var side = new Vector3(0, 0.07f, 0);
            Shapes.Quad(place - side, place + side, place - (way * 1.6f) + side, place - (way * 1.6f) - side, new Color(224, 214, 190));
            Glow(place, 0.5f, new Color(220, 200, 160) * 0.7f);
            if (_tale.Boss is { } boss)
            {
                DrawRope(boss, place);
            }
        }

        // shows the rope, which tells what the harpoon does
        void DrawRope(Fighter boss, Vector3 place)
        {
            var hand = ToWorld(boss.Position) + new Vector3(0, 2.4f, 0);
            foreach (var side in new[] { new Vector3(0, 0.05f, 0), camera.Right * 0.05f })
            {
                Shapes.Quad(place - side, place + side, hand + side, hand - side, new Color(170, 146, 110));
            }
        }

        void DrawFireLight()
        {
            Glow(ToWorld(_land.Square) + new Vector3(0, 1, 0), 3.4f, s_flame * (0.42f + (0.015f * MathF.Sin(_time * 1.1f))));
        }

        void DrawLamps()
        {
            DrawFireLight();
            foreach (var mark in _land.Marks.Where(mark => mark.IsLamp))
            {
                DrawLamp(GetLampTop(mark) + new Vector3(0, 0.45f * mark.LampSize, 0), mark.LampSize, IsLit(mark));
            }

            foreach (var post in _land.Props.Where(IsPost))
            {
                if (IsPostLit(post) && Vector3.Distance(ToWorld(post.Position), _camera.Position) < 90)
                {
                    DrawLamp(ToWorld(post.Position) + Vector3.Transform(PostLantern * post.Scale, Matrix.CreateRotationY(post.Turn)), 0.7f, true);
                }
            }
        }

        void DrawLamp(Vector3 place, float size, bool isLit)
        {
            if (isLit)
            {
                Glow(place, 0.3f * size, new Color(255, 226, 170));
                Glow(place, 1.7f * size, s_flame * 0.6f);
                Glow(place, 4 * size, s_flame * 0.16f);
            }
            else
            {
                // stays a little blue in the dark, so that a cold lamp is found too
                Glow(place, 0.9f * size, new Color(110, 140, 200) * 0.45f);
            }
        }

        void Glow(Vector3 place, float size, Color color)
        {
            Shapes.Disc(place, camera.Right * size, camera.Up * size, color, Color.Transparent);
        }

        // rises from the ground, so that a tree or a grave never hides all of it
        void Beam(Vector3 place, float width, float height, Color color)
        {
            var top = place + new Vector3(0, height, 0);
            Shapes.Triangle(place - (camera.Right * width), place, top, Color.Transparent, color, Color.Transparent);
            Shapes.Triangle(place + (camera.Right * width), place, top, Color.Transparent, color, Color.Transparent);
        }
    }

    private Vector3 Project(Vector3 place)
    {
        var point = GraphicsDevice.Viewport.Project(place, CreateProjection(52, 0.3f, 420), _camera.View, Matrix.Identity);
        return new Vector3(point.X / Hud.Scale, point.Y / Hud.Scale, point.Z);
    }

    private void DrawWalk()
    {
        foreach (var number in _sparks.Numbers)
        {
            var place = Project(number.Place);
            if (place.Z is > 0 and < 1)
            {
                Hud.CenteredText(number.Text, place.X, place.Y, number.Color * MathF.Min(1, 2.5f * (1 - (number.Age / Sparks.Number.Life))), 3);
            }
        }

        if (_tale.Talk is not null)
        {
            // closes the picture a little, as in a film
            Hud.Rectangle(0, 0, ScreenWidth + 1, 54, s_shade);
            if (_tale.CurrentLine is { } line)
            {
                _vale.DrawTalk(line, line == _shownLine ? _letters : 0, $"{GetName(Keys.Space)} >", ScreenWidth, ScreenHeight);
            }

            return;
        }

        foreach (var foe in _tale.Foes.Where(foe => foe.IsAlive && foe.IsAngry && !foe.IsBoss && foe.Health < foe.MaxHealth))
        {
            var place = Project(ToWorld(foe.Position) + new Vector3(0, (2.35f * foe.Style.Size) + 0.2f, 0));
            if (place.Z is > 0 and < 1)
            {
                Hud.Bar(place.X - 24, place.Y, 48, 4, foe.Health / (float)foe.MaxHealth, new Color(176, 96, 80));
            }
        }

        _vale.DrawState(_tale, ScreenHeight);
        if (!_isChoosing)
        {
            _vale.DrawSpell(_tale, GetName(Keys.E), GetName(Keys.R), ScreenHeight);
        }

        _vale.DrawTune(_tale, ScreenWidth);
        _vale.DrawCompass(_tale, _camera.Yaw, ScreenWidth);
        if (_tale.Boss is { IsAngry: true } boss)
        {
            _vale.DrawBoss(boss, ScreenWidth);
            _vale.DrawHeard(_tale, ScreenWidth);
        }

        if (_isChoosing)
        {
            var choose = Input.Device == InputDevice.GamePad ? "Stick" : "W S";
            _vale.DrawCommands(_tale, _command, $"{choose}: choose   {GetName(Keys.Space)}: do it   {GetName(Keys.LeftShift)}: close", ScreenHeight);
        }

        if (_newsTime < 3.4f && _news.Length > 0)
        {
            var strength = MathF.Min(1, MathF.Min(_newsTime * 4, (3.4f - _newsTime) * 2));
            var width = Hud.Measure(_news, 3) + 40;
            Hud.Rectangle((ScreenWidth - width) / 2f, 146, width, 38, s_shade * (0.6f * strength));
            Hud.CenteredText(_news, ScreenWidth / 2f, 155, ValeHud.Gold * strength, 3);
        }

        if (!_isChoosing)
        {
            DrawAdvice();
        }

        if (!_tale.Hero.IsAlive)
        {
            var strength = MathHelper.Clamp((_tale.Hero.StateTime - 0.6f) / 1.6f, 0, 1);
            Hud.Rectangle(0, 0, ScreenWidth + 1, ScreenHeight + 1, s_shade * strength);
            Hud.CenteredText("Rowan falls, but the stone still sings", ScreenWidth / 2f, ScreenHeight / 2f, s_paper * strength, 3);
        }
    }

    private void DrawAdvice()
    {
        var y = ScreenHeight - 176f;
        if (_tale.FindUse() is { } mark)
        {
            var text = mark.Kind switch
            {
                LandmarkKind.Person => $"Talk to {mark.Title}",
                LandmarkKind.Shrine => "Rest, heal and save",
                LandmarkKind.Stone => "Take the stone",
                LandmarkKind.Chest => "Open",
                LandmarkKind.Well => "Give the last song",
                LandmarkKind.Grave => "Light the candle",
                LandmarkKind.Lamp or LandmarkKind.Brazier => "Light the lamp",
                LandmarkKind.Bell => "Listen to the bell",
                LandmarkKind.Crystal => "Play this note",
                LandmarkKind.Voice => "Take the voice along",
                LandmarkKind.Wheel => "Turn the wheel",
                LandmarkKind.Mirror => "Turn the mirror",
                LandmarkKind.First => "Put a hand on the stone",
                LandmarkKind.Gate when _land.Kind == LandKind.Deep => "Touch the door",
                _ => "Touch the gate"
            };
            _vale.DrawPrompt($"{GetName(Keys.Space)}: {text}", y, ScreenWidth, mark.Kind == LandmarkKind.Shrine ? ValeHud.ShrineLight : ValeHud.Gold);
        }
        else if (GetHint() is { } hint)
        {
            _vale.DrawPrompt(hint, y, ScreenWidth, s_paper);
        }

        if (_tale.Subtitle is { } line)
        {
            _vale.DrawSubtitle(line, ScreenWidth, ScreenHeight);
        }
    }

    private void DrawItems(IReadOnlyList<string> items, float x, float y)
    {
        for (var i = 0; i < items.Count; i++)
        {
            if (i == _choice)
            {
                Hud.Rectangle(x - 12, y + (i * 38) - 9, 480, 32, new Color(92, 112, 170) * 0.8f);
            }

            Hud.Text(items[i], x, y + (i * 38), i == _choice ? Color.White : new Color(186, 190, 206));
        }
    }

    private void DrawTitle()
    {
        Hud.Rectangle(0, 0, 580, ScreenHeight + 1, s_shade * 0.5f);
        Hud.Text("Quiet Vale", 60, 130, ValeHud.Gold, 8);
        Hud.Prose("One night, the stones stopped singing.", 62, 210, s_paper, 2);
        var items = GetTitleItems();
        DrawItems(items, 72, 300);
        var move = Input.Device == InputDevice.GamePad ? "Left stick" : "W, S";
        Hud.Text($"{move}: choose   {GetName(Keys.Space)}: select   F11: full screen", 62, ScreenHeight - 50, new Color(170, 174, 190));
    }

    private void DrawPause()
    {
        Hud.Rectangle(0, 0, ScreenWidth + 1, ScreenHeight + 1, s_shade * 0.6f);
        _vale.Panel(60, 60, 560, 254);
        DrawItems(GetPauseItems(), 90, 92);
        _vale.Panel(60, 340, 560, 342);
        Hud.Text(_tale.GetGoal().Text, 84, 360, ValeHud.Gold);
        var y = 394;
        foreach (var stone in _tale.Stones)
        {
            _vale.DrawStone(stone.Kind, 94, y + 7, 1);
            Hud.Text($"{stone.Kind}, level {stone.Level}", 112, y, s_paper);
            Hud.Text(stone.Kind == _tale.SwordStone ? stone.SwordGift : stone.Spell, 112, y + 18, new Color(160, 170, 200));
            // stays inside the panel when all the stones are found
            y += _tale.Stones.Count > 5 ? 37 : 40;
        }

        y += 6;
        foreach (var side in GetSideGoals())
        {
            Hud.Text(side, 84, y, new Color(196, 196, 206));
            y += 22;
        }

        _vale.DrawMap(_tale, _camera.Yaw, ScreenWidth - ValeHud.MapSize - 80, 100);
    }

    private IEnumerable<string> GetSideGoals()
    {
        if (_land.Kind == LandKind.Feast)
        {
            yield break;
        }

        if (_land.Kind == LandKind.Island)
        {
            yield return _tale.Has(Tale.SunSword) ? "Bastian: a lens shines in the sword"
                : _tale.Has(Landmarks.LensChest) ? "Bastian: bring the big lens" : "Bastian: a lens, in the north-east ruins";
            yield return _tale.Has(Tale.Blanket) ? "Ilo: the blanket is back" : _tale.Has(Landmarks.BlanketChest) ? "Ilo: bring the blanket" : "Ilo: a blanket, in the palm grove";
            yield break;
        }

        if (_land.Kind == LandKind.Harbour)
        {
            yield return _tale.Has(Tale.ToyBoat) ? "Perrin: the boat sails again"
                : _tale.Has(Landmarks.MarketChest) ? "Perrin: bring the toy boat, after the voice" : "Perrin: a toy boat, at the fish market";
            yield return _tale.FindStone(StoneKind.Tide) is null ? "Something pulls at the sand of the wreck beach" : "The stone of the beach: Tide";
            yield break;
        }

        if (_land.Kind == LandKind.Deep)
        {
            yield return _tale.Has(Tale.TunedSword) ? "Odo: the sword is tuned"
                : _tale.Has(Landmarks.WorkingsChest) ? "Odo: bring the lunch box" : "Odo: a lunch box, in the old workings";
            yield return _tale.FindStone(StoneKind.Chime) is null ? "Sefa: a stone in the shaft that whistles" : "Sefa: silence at last";
            yield break;
        }

        if (_land.IsSnowy)
        {
            yield return _tale.Has(Tale.SledBell) ? "Juna: the letters are back" : _tale.Has(Landmarks.CampChest) ? "Juna: bring the letters" : "Juna: letters, in the lost camp";
            yield return _tale.Has(Landmarks.LakeChest) ? "Corin: the skates fit" : "Corin: skates, across the lake";
            yield return _tale.FindStone(StoneKind.Gale) is null ? "A stone whistles in the hollow" : "The stone of the hollow: Gale";
            yield break;
        }

        yield return $"Echoes heard: {_tale.Echoes} of 5";
        if (_tale.HasNeve)
        {
            yield return _tale.Has(Tale.Tune) ? "Pim: the flute is back" : _tale.Has(Landmarks.TowerChest) ? "Pim: bring the flute" : "Pim: something lost at the watchtower";
            if (_tale.Has(Tale.Candle))
            {
                yield return _tale.Has(Tale.OskThanks) ? "Osk: the candle burns"
                    : _tale.Has(Landmarks.LisGrave) ? "Osk: tell him about the light" : "Osk: a candle for Lis, in Stillgrave";
            }

            yield return _tale.Has(Tale.SharpSword) ? "Brann: the sword is sharp" : _tale.Has(Landmarks.WoodChest) ? "Brann: bring the star iron" : "Brann: star iron, in the wood";
        }
    }

    private void DrawHelp()
    {
        Hud.Rectangle(0, 0, ScreenWidth + 1, ScreenHeight + 1, s_shade * 0.6f);
        _vale.Panel(140, 70, ScreenWidth - 280, 560);
        Hud.Text("Help", 176, 96, ValeHud.Gold, 4);
        var isPad = Input.Device == InputDevice.GamePad;
        var y = 150;
        foreach (var (key, text) in new[]
        {
            (isPad ? "Left stick" : "W A S D", "Walk"),
            (isPad ? "Right stick" : "Mouse", "Look around"),
            (GetName(Keys.Space), "Talk, take, or strike while it is held"),
            (GetName(Keys.LeftControl), "Hold the shield up. At the last moment, it stuns"),
            (GetName(Keys.LeftShift), "Dash. Nothing hurts during a dash"),
            (GetName(Keys.E), "Cast the spell that is shown above the health"),
            (GetName(Keys.Tab), "Almost stop the time, and choose a spell or an order"),
            (isPad ? "D-pad" : "Wheel", "Change the spell at once"),
            (GetName(Keys.R), "Crescendo, when its bar is full"),
            (GetName(Keys.F), "Drink a potion")
        })
        {
            Hud.Text(key, 176, y, ValeHud.Gold);
            Hud.Text(text, 390, y, s_paper);
            y += 30;
        }

        y += 16;
        foreach (var line in new[]
        {
            "Blows give the breath that the spells need. Wounds fill the Crescendo.",
            "The stone in the sword changes its blows, and learns from each fight.",
            "The green light is a shrine. It heals and saves, but the silent ones come back.",
            "The gold mark of the compass shows the way."
        })
        {
            Hud.Text(line, 176, y, new Color(180, 188, 212));
            y += 26;
        }

        Hud.Text($"{GetName(Keys.Space)}: back", 176, 594, s_paper);
    }

    private void DrawEnd()
    {
        Hud.Rectangle(0, 0, ScreenWidth + 1, ScreenHeight + 1, s_shade * 0.55f);
        var center = ScreenWidth / 2f;
        var (title, walk) = _land.Kind switch
        {
            LandKind.Feast => ("The end", "stay a while with everybody"),
            LandKind.Harbour => ("The rain has stopped", "walk in the harbour"),
            LandKind.Deep => ("The mountain sings", "walk in the galleries"),
            LandKind.Road => ("The White Road is open", "walk on the road"),
            _ => ("The Vale sings again", "walk in the valley")
        };
        Hud.CenteredText(title, center, 220, ValeHud.Gold, 6);
        var words = new[]
        {
            $"{(int)(_tale.PlayTime / 60)} minutes of walk, level {_tale.Level}, {_tale.Echoes} echoes of 5",
            _land.Kind == LandKind.Feast ? "Rowan came home, and stayed. Thank you for the walk."
                : _land.Kind == LandKind.Harbour ? "The chain is down, and the ship is ready. Talk to Marrec to sail to the south."
                : _land.Kind == LandKind.Deep ? "The mountain gave the voices back. Tolla knows where the others went."
                : _land.IsSnowy ? "Twelve lamps burn, and there is soup at the inn. Wend has something to tell."
                : "Listen as long as you like. Then go and see Maud: the first snow falls."
        };
        for (var i = 0; i < words.Length; i++)
        {
            Hud.Prose(words[i], center - (Hud.Measure(words[i], 3) / 2f), 310 + (i * 36), s_paper);
        }

        Hud.CenteredText($"{GetName(Keys.Space)}: {walk}", center, 430, s_paper);
    }
}
