using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Drawing;

namespace StardustSalvage;

/// <summary>
/// Reads the input, steps the mission and draws it, with the menu, the talks and the shop.
/// </summary>
public sealed class StardustSalvageGame : SampleGame
{
    private const string HammerHint = "Strike with the hammer, three times for a combo";
    private const string DashHint = "Dash through the shots";
    private const string GlideHint = "Jump, jump again, glide";
    private const string WindHint = "Glide in the wind";
    private const string RailHint = "Jump on the rail";

    private const float MouseTurn = 0.0026f;
    private const float StickTurn = 3;
    private const float TriggerLevel = 0.35f;
    private const float FadeTime = 0.6f;
    private const float FlightTime = 3.4f;
    private const float TargetFade = 0.35f;
    private const float LettersPerSecond = 55;

    private readonly SaveFile _file;
    private readonly bool _isScripted;
    private readonly ChaseCamera _camera = new();

    private Profile _profile;
    private Mission _mission = null!;
    private ZoneView _zone = null!;
    private Ship _ship = null!;
    private WeatherView _weather = null!;
    private Traffic _traffic = null!;
    private Wildlife _wildlife = null!;
    private Cast _cast = null!;
    private Effects _effects = null!;
    private SalvageHud _hud = null!;
    private Canvas _canvas = null!;
    private SalvageSounds? _sounds;
    private Screen _screen = Screen.Title;
    private bool _isLoaded;
    private float _time;
    private float _sinceScreen;
    private float _fade = 1;
    private float _sinceGain = 9;
    private float _noticeLeft;
    private string _notice = "";
    private readonly Hints _hints = new();
    private Color _noticeColor;
    private IReadOnlyList<Line> _talk = [];
    private int _line;
    private float _letters;
    private Action? _afterTalk;
    private int _choice;
    private Shop _shop = null!;
    private float _savedLeft;
    private bool _isSaved;
    private int _mapRow;
    private Screen _beforeMap;
    private WeaponKind _wheel;
    private bool _isAiming;
    private float _hitStop;
    private bool _isFiring;
    private float _targetLeft;
    private bool _wasTrigger;
    private bool _isDancing;

    public StardustSalvageGame(SampleOptions options)
        : base("Stardust Salvage", options)
    {
        _isScripted = options.IsScripted;
        // never touches the tale of the player when a script plays
        _file = _isScripted ? new SaveFile(Path.Combine(Path.GetTempPath(), $"stardust-salvage-{Environment.ProcessId}.json")) : SaveFile.CreateDefault();
        _profile = _isScripted ? CreateScriptProfile(options.Seed) : _file.Load();
        LeavesOnEscape = false;
        if (!_isScripted && Services.GetService<IGraphicsDeviceManager>() is GraphicsDeviceManager graphics)
        {
            // fills most of the screen, because a small window makes the texts small too
            var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            var size = MathF.Max(1, MathF.Min(display.Width / 1280f, display.Height / 720f) * 0.86f);
            (graphics.PreferredBackBufferWidth, graphics.PreferredBackBufferHeight) = ((int)(1280 * size), (int)(720 * size));
        }

        Input.Map(Buttons.A, Keys.Space);
        Input.Map(Buttons.B, Keys.LeftShift);
        Input.Map(Buttons.X, Keys.E);
        Input.Map(Buttons.Y, Keys.Tab);
        Input.Map(Buttons.LeftShoulder, Keys.Q);
        Input.Map(Buttons.RightShoulder, Keys.R);
    }

    private enum Screen
    {
        Title,
        Play,
        Talk,
        Shop,
        Pause,
        Map,
        Flight,
        Ending
    }

    private bool HasTale => _profile.Weapons.Count > 0 || _profile.Step > 0 || _profile.Chapter > 0 || _profile.IsFinished;

    private bool HasMap => _profile.CanTravel;

    private bool IsPad => Input.Device == InputDevice.GamePad;

    private string[] Choices => _screen == Screen.Pause
        ? ["Go on", "Worlds and treasures", "Back to the menu"]
        : HasTale ? ["Go on", .. HasMap ? new[] { "Worlds and treasures" } : [], "New tale", "Quit"] : ["New tale", "Quit"];

    protected override void LoadContent()
    {
        base.LoadContent();
        _cast = new Cast(GraphicsDevice, Path.Combine(AppContext.BaseDirectory, "Assets"));
        _effects = new Effects(Shapes);
        _canvas = new Canvas(GraphicsDevice, Path.Combine(AppContext.BaseDirectory, "Assets", "fonts"));
        _hud = new SalvageHud(_canvas, GraphicsDevice);
        if (!_isScripted)
        {
            _sounds = new SalvageSounds(Path.Combine(AppContext.BaseDirectory, "Assets", "sounds"));
        }

        StartMission();
        _isLoaded = true;
        ShowScreen(Screen.Title);
    }

    protected override void UnloadContent()
    {
        _zone.Dispose();
        _ship.Dispose();
        _traffic.Dispose();
        _cast.Dispose();
        _hud.Dispose();
        _canvas.Dispose();
        _sounds?.Dispose();
        base.UnloadContent();
    }

    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        if (_isLoaded && HasTale)
        {
            Save();
        }

        base.OnExiting(sender, args);
    }

    protected override void Step(float elapsed)
    {
        _time += elapsed;
        _sinceScreen += elapsed;
        _sinceGain += elapsed;
        _noticeLeft -= elapsed;
        _savedLeft -= elapsed;
        _wildlife.Update(_mission.Hero.Position, elapsed);
        _fade = MathF.Max(0, _fade - (elapsed / FadeTime));
        HoldsMouse = _screen == Screen.Play;
        switch (_screen)
        {
            case Screen.Title:
                StepTitle(elapsed);
                break;
            case Screen.Play:
                StepPlay(elapsed);
                break;
            case Screen.Talk:
                StepTalk(elapsed);
                break;
            case Screen.Shop:
                StepShop();
                break;
            case Screen.Pause:
                StepPause();
                break;
            case Screen.Map:
                StepMap();
                break;
            case Screen.Flight:
                StepFlight(elapsed);
                break;
            case Screen.Ending:
                _cast.Pose("Idle-cycle", "VictorySign", elapsed);
                _camera.Orbit(_mission.Zone.Ship + new Vector3(0, 1.4f, 5.5f), 0.25f + (0.2f * MathF.Sin(_time * 0.2f)), 0.12f, 7.5f);
                if (_sinceScreen > 1.5f && IsConfirmed())
                {
                    ShowScreen(Screen.Title);
                }

                break;
        }

        var isFight = _screen is Screen.Play && _mission.IsFighting;
        var piece = _screen == Screen.Title ? 0 : _mission.Boss is { IsAlive: true } && _screen == Screen.Play ? Score.Boss : Score.GetPiece(_mission.Chapter);
        _sounds?.UpdateMusic(piece, isFight, _screen is Screen.Pause or Screen.Shop or Screen.Map ? 0.5f : _screen == Screen.Talk ? 0.7f : 1, elapsed);
        _sounds?.Update(_screen == Screen.Play ? _mission : null, elapsed);
    }

    protected override Sun? GetSun()
    {
        return new Sun(_mission.Zone.Look.SunWay, _screen is Screen.Title or Screen.Ending ? _mission.Zone.Ship : _mission.Hero.Position, 42, 0.45f);
    }

    protected override void DrawWorld()
    {
        var look = _mission.Zone.Look;
        Background = look.Horizon;
        var view = _camera.View;
        var projection = CreateProjection(62, 0.15f, 700);
        _zone.DrawSky(view, projection, _camera.Position);
        _zone.DrawGround(view, projection);
        _ship.Draw(_mission.Zone.Ship, GetLift(), view, projection);
        _traffic.Draw(view, projection, _camera.Position, _time);

        Shapes.BlendState = BlendState.Opaque;
        Shapes.Begin(view, projection, look.Horizon, look.FogStart, look.FogEnd);
        _zone.DrawMovers(Shapes, _mission.Time, _mission.Boss, _camera.Position);
        _effects.DrawSolid(_mission, _time);
        var hearths = GetHearths();
        foreach (var hearth in hearths)
        {
            _effects.DrawHearth(hearth, _time);
        }

        Shapes.End();
        DrawCast(view, projection, look);
        if (_screen != Screen.Flight)
        {
            Shapes.Begin(view, projection, look.Horizon, look.FogStart, look.FogEnd);
            _cast.DrawTools(Shapes);
            Shapes.End();
        }

        Shapes.BlendState = BlendState.AlphaBlend;
        Shapes.Begin(view, projection);
        _zone.DrawClouds(Shapes, _camera.Position, _time);
        _weather.DrawWater(_camera.Position, _time);
        _zone.DrawGates(Shapes, _time);
        if (_screen == Screen.Play)
        {
            _cast.DrawTrail(Shapes);
        }

        if (_screen == Screen.Play && _mission.Boss is null)
        {
            _effects.DrawMarker(_mission.Marker, SalvageHud.Teal, _time);
            if (_mission.Errand is { Marker: { } place, Quest.Kind: not QuestKind.Race and not QuestKind.Targets })
            {
                _effects.DrawMarker(place, SalvageHud.Gold, _time);
            }
        }

        _effects.DrawSoft(_mission, view, _time, false);
        foreach (var hearth in hearths)
        {
            _effects.DrawHearthLight(hearth, new Vector3(view.M11, view.M21, view.M31), new Vector3(view.M12, view.M22, view.M32), _time);
        }

        _weather.Draw(_camera.Position, view, _time);
        Shapes.End();
        Shapes.BlendState = BlendState.Opaque;
        if (_screen == Screen.Talk && _talk[_line].Speaker != Speaker.Narrator)
        {
            DrawInside(SalvageHud.GetPortrait(_canvas.Width, _canvas.Height), _ => _cast.DrawPortrait(_talk[_line].Speaker, _mission.Chapter, _time));
        }
        else if (_screen == Screen.Shop)
        {
            var isSecret = _shop is { Spec: { } spec, Weapon: null } && !_profile.IsOnSale(spec.Kind);
            DrawInside(SalvageHud.GetStage(_canvas.Width, _canvas.Height), aspect => _cast.DrawArticle(_shop, aspect, isSecret, _time));
        }
    }

    protected override void DrawHud()
    {
        var (width, height) = (_canvas.Width, _canvas.Height);
        _canvas.Begin();
        switch (_screen)
        {
            case Screen.Title:
                DrawTitle(width, height);
                break;
            case Screen.Play:
                DrawPlayHud(width, height);
                break;
            case Screen.Talk:
                _hud.DrawTalk(_talk[_line], _mission.Errand.Quest.Friend, (int)_letters, Input, width, height);
                break;
            case Screen.Shop:
                _hud.DrawShop(_profile, _shop, Input, width, height);
                break;
            case Screen.Pause:
                DrawPause(width, height);
                break;
            case Screen.Map:
                _hud.DrawMap(_profile, _mapRow, _beforeMap == Screen.Play, Input, width, height);
                break;
            case Screen.Flight:
                _canvas.Rectangle(0, height - 150, width, 90, SalvageHud.Panel * 0.8f);
                _canvas.CenteredText($"To {Chapters.GetName(_profile.Chapter)}", width / 2f, height - 122, SalvageHud.Gold, 5);
                break;
            case Screen.Ending:
                _canvas.Rectangle(0, 40, width, 110, SalvageHud.Panel * 0.8f);
                _canvas.CenteredText("The hearths are home", width / 2f, 62, SalvageHud.Gold, 5);
                _canvas.CenteredText(
                    $"Hidden stars: {_profile.Found.Count}/{Chapters.Count * 3}   Treasures: {_profile.Treasures.Count}/{Chapters.Count}   "
                    + $"Friends: {_profile.Quests.Count}/{Chapters.Count}",
                    width / 2f,
                    116,
                    SalvageHud.Text);
                _hud.DrawPrompt(Name("A", "Space"), "Thank you for playing", width, height + 60);
                break;
        }

        if (_savedLeft > 0 && _screen != Screen.Shop)
        {
            _hud.DrawSaved(_isSaved, width, MathF.Min(1, _savedLeft * 2));
        }

        if (_fade > 0)
        {
            _canvas.Rectangle(0, 0, width + 1, height + 1, new Color(14, 12, 24) * MathHelper.SmoothStep(0, 1, _fade));
        }

        _canvas.End();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cast?.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Starts a script at the chapter and the goal that the seed names: 23 is the world 2 and its goal 3, both from zero.
    /// </summary>
    private static Profile CreateScriptProfile(int seed)
    {
        var profile = new Profile { Chapter = GetScriptWorld(seed), Step = seed % 10, Cogs = 900, Glass = 4 };
        if (profile.Chapter > 0 || seed % 10 > 1)
        {
            foreach (var spec in WeaponSpec.All.Where(spec => spec.Rank <= Chapters.GetRank(profile.Chapter) && (profile.Chapter > 0 || spec.Price == 0)))
            {
                profile.Give(spec.Kind).Level = Math.Min(Weapon.LastLevel, 1 + ((Chapters.GetRank(profile.Chapter) + 1) / 2));
            }

            // lets the hundreds choose the weapon in the hand
            profile.Current = profile.Get((WeaponKind)(seed / 100 % 10)) ?? profile.Weapons[0];
        }

        // gives all the treasures with one thousand
        if (seed / 1000 % 10 > 0)
        {
            profile.Treasures.UnionWith(Enum.GetValues<Treasure>());
        }

        return profile;
    }

    /// <summary>
    /// Reads the world in the tens, and ten more worlds with each ten thousand.
    /// </summary>
    private static int GetScriptWorld(int seed)
    {
        return Math.Clamp((seed / 10 % 10) + (seed / 10000 * 10), 0, Chapters.Count - 1);
    }

    private void Save()
    {
        // tells the player in a script too, so that a screenshot shows it
        (_isSaved, _savedLeft) = (_isScripted || _file.Save(_profile), 2.6f);
    }

    private string Name(string pad, string keyboard)
    {
        return SalvageHud.Name(Input, pad, keyboard);
    }

    private bool IsConfirmed()
    {
        return Input.IsPressed(Keys.Space, Keys.Enter) || (_screen != Screen.Play && Input.IsClicked && Input.Device == InputDevice.Mouse);
    }

    private void ShowScreen(Screen screen)
    {
        (_screen, _sinceScreen, _choice) = (screen, 0, 0);
    }

    private void StartMission()
    {
        _mission = new Mission(_profile.Chapter, _profile, Random);
        _zone?.Dispose();
        var props = Path.Combine(AppContext.BaseDirectory, "Assets");
        _zone = new ZoneView(GraphicsDevice, _mission.Zone, props);
        _ship?.Dispose();
        _ship = new Ship(GraphicsDevice, _mission.Zone.Look);
        _traffic?.Dispose();
        _traffic = new Traffic(GraphicsDevice, _mission.Zone, props, _profile.Chapter);
        _wildlife = new Wildlife(_mission.Zone, _profile.Chapter);
        _weather = new WeatherView(_mission.Zone, Shapes);
        _camera.Reset(_mission.Hero.Position, _mission.Zone.Heading);
        _fade = 1;
    }

    private void Tell(string talk, Action? after = null)
    {
        (_talk, _line, _letters, _afterTalk) = (Story.Get(talk), 0, 0, after);
        ShowScreen(Screen.Talk);
    }

    private void Notify(string text, Color color)
    {
        (_notice, _noticeColor, _noticeLeft) = (text, color, 2.6f);
    }

    /// <summary>
    /// Gets the hearths that are in their place now.
    /// </summary>
    private List<Vector3> GetHearths()
    {
        var hearth = _mission.Chapter == 0 ? _mission.Zone.Drop(0, -26, 0.9f) : _mission.Zone.Arena;
        var isThere = _mission.Chapter == 0 ? _profile.Step < 4 || _screen == Screen.Ending || _profile.IsFinished : _mission.Goal == _mission.Zone.Goals[^1];
        return isThere ? [hearth] : [];
    }

    private void StepTitle(float elapsed)
    {
        _cast.Pose("Idle-cycle", "Idle", elapsed);
        var ship = _mission.Zone.Ship;
        _camera.Orbit(ship + new Vector3(-2.2f, 2.6f, 2), 0.35f + (0.14f * MathF.Sin(_time * 0.13f)), 0.1f, 13);
        // waits a moment, because a key that is still down must not move to another line
        if (_sinceScreen > 0.1f)
        {
            MoveChoice();
        }

        if (Input.IsPressed(Keys.Escape) && _sinceScreen > 0.3f)
        {
            Exit();
        }

        if (!IsConfirmed())
        {
            return;
        }

        switch (Choices[_choice])
        {
            case "Go on":
                StartMission();
                ShowScreen(Screen.Play);
                break;
            case "Worlds and treasures":
                OpenMap();
                break;
            case "New tale":
                _profile = new Profile();
                StartMission();
                Tell("intro", () => ShowScreen(Screen.Play));
                break;
            default:
                Exit();
                break;
        }
    }

    private void OpenMap()
    {
        _beforeMap = _screen;
        ShowScreen(Screen.Map);
        _mapRow = Chapters.GetRank(_profile.Chapter);
    }

    private void StepMap()
    {
        var (_, y) = GetMenuMove();
        if (y != 0)
        {
            _mapRow = (_mapRow + y + Chapters.Count) % Chapters.Count;
            _sounds?.Play("coin", 0.1f, -0.4f);
        }

        if (Input.Device == InputDevice.Mouse)
        {
            var place = SalvageHud.GetMapPlace(_canvas.Width, _canvas.Height);
            var row = (int)MathF.Floor(((Input.MousePosition.Y / (float)_canvas.Scale) - place.Y) / SalvageHud.MapRow);
            _mapRow = row >= 0 && row < Chapters.Count ? row : _mapRow;
        }

        // waits a moment, because the button that opened the map is still down
        if (_sinceScreen < 0.15f)
        {
            return;
        }

        var chapter = Chapters.Order[_mapRow];
        if (Input.IsPressed(Keys.Escape, Keys.LeftShift))
        {
            ShowScreen(_beforeMap);
        }
        else if (IsConfirmed() && _profile.CanVisit(chapter))
        {
            if (chapter != _profile.Chapter)
            {
                _profile.Travel(chapter);
                Save();
                ShowScreen(Screen.Flight);
            }
            else if (_beforeMap is Screen.Pause or Screen.Play)
            {
                ShowScreen(Screen.Play);
            }
            else
            {
                StartMission();
                ShowScreen(Screen.Play);
            }
        }
    }

    private void MoveChoice()
    {
        var count = Choices.Length;
        if (Input.IsRepeated(Keys.Up, Keys.W) || (Input.Stick.Y > 0.6f && _sinceScreen > 0.25f))
        {
            Move(-1);
        }
        else if (Input.IsRepeated(Keys.Down, Keys.S) || (Input.Stick.Y < -0.6f && _sinceScreen > 0.25f))
        {
            Move(1);
        }

        if (Input.Device == InputDevice.Mouse)
        {
            var row = GetChoiceAt(Input.MousePosition);
            _choice = row >= 0 ? row : _choice;
        }

        void Move(int step)
        {
            _choice = (_choice + step + count) % count;
            // makes a stick that stays down move at a calm pace
            _sinceScreen = 0;
            _sounds?.Play("coin", 0.12f, -0.4f);
        }
    }

    private int GetChoiceAt(Point mouse)
    {
        var (x, y) = (mouse.X / (float)_canvas.Scale, mouse.Y / (float)_canvas.Scale);
        var (left, top) = GetMenuPlace();
        var row = (int)MathF.Floor((y - top) / 46);
        return x > left && x < left + 420 && row >= 0 && row < Choices.Length ? row : -1;
    }

    private (float Left, float Top) GetMenuPlace()
    {
        return _screen == Screen.Pause ? ((_canvas.Width / 2f) - 210, (_canvas.Height / 2f) - 190) : (70, _canvas.Height - 250);
    }

    private void StepPlay(float elapsed)
    {
        if (Input.IsPressed(Keys.Escape, Keys.Enter))
        {
            ShowScreen(Screen.Pause);
            return;
        }

        if (_mission.Talk is { } talk && _sinceScreen > 0.35f && (_mission.Hero.IsGrounded || _mission.Hero.Rail is null))
        {
            _mission.Talk = null;
            Tell(talk, () => ShowScreen(Screen.Play));
            return;
        }

        var isWheel = Input.IsDown(Keys.Tab) && _profile.Weapons.Count > 1;
        if (isWheel)
        {
            ChooseInWheel();
        }
        else
        {
            ChooseWeapon();
        }

        // almost stops the time while a weapon is chosen
        var step = isWheel ? elapsed * 0.08f : elapsed;
        if (_hitStop > 0)
        {
            // slows the game for a moment when the hammer hits, which gives it its weight
            _hitStop -= elapsed;
            step *= 0.12f;
        }

        _isAiming = !isWheel && (Input.LeftTrigger > TriggerLevel || Input.IsRightMouseDown || Input.IsDown(Keys.C));
        _isFiring = !isWheel && (Input.RightTrigger > TriggerLevel || Input.IsMouseDown || Input.IsDown(Keys.F));
        // fades slowly, so that the mark does not flicker between two short presses
        _targetLeft = _isFiring && !_isAiming && _profile.Current is not null ? TargetFade : _isAiming ? 0 : _targetLeft - elapsed;
        var turn = isWheel ? Vector2.Zero : GetTurn(elapsed);
        _camera.Update(_mission, turn, _isAiming, _isFiring && _profile.Current is not null, IsPad, step);

        var isUse = Input.IsPressed(Keys.E);
        if (isUse && _mission.IsStallOpen && _mission.Hero.StrikeLeft <= 0)
        {
            _shop = new Shop(_profile);
            ShowScreen(Screen.Shop);
            return;
        }

        if (isUse && _mission.IsFriendOpen && _mission.Hero.StrikeLeft <= 0)
        {
            _mission.Errand.Talk();
            return;
        }

        if (isUse && _mission.IsShipOpen && _mission.Hero.StrikeLeft <= 0)
        {
            OpenMap();
            return;
        }

        var orders = new Orders(
            isWheel ? Vector2.Zero : _camera.ToGround(GetMove()), !isWheel && Input.IsPressed(Keys.Space), Input.IsDown(Keys.Space), !isWheel && Input.IsPressed(Keys.LeftShift),
            isUse && !isWheel, _isFiring && _profile.Current is not null, _isAiming, _camera.Forward, _camera.Position);
        _mission.Update(orders, step);
        _cast.Update(_mission, _isFiring, step);
        _effects.Sparks.Update(step);
        foreach (var happening in _mission.Events)
        {
            Answer(happening);
        }

        LearnMoves();
        if (GetHint() is { } hint && !_mission.IsNearStall)
        {
            _hints.Update(hint.Text, elapsed);
        }

        _mission.ClearEvents();
        if (_mission.IsOver)
        {
            FinishChapter();
        }
    }

    private Vector2 GetMove()
    {
        var move = Input.Stick;
        move.X += (Input.IsDown(Keys.D) ? 1 : 0) - (Input.IsDown(Keys.A) ? 1 : 0);
        move.Y += (Input.IsDown(Keys.W, Keys.Up) ? 1 : 0) - (Input.IsDown(Keys.S, Keys.Down) ? 1 : 0);
        return move.LengthSquared() > 1 ? Vector2.Normalize(move) : move;
    }

    private Vector2 GetTurn(float elapsed)
    {
        var stick = Input.RightStick;
        // turns slowly for a small move of the stick, which makes it possible to aim, and slower over a target
        var bent = stick * stick.Length() * StickTurn * (_isAiming ? _mission is { AimPoint: not null, Aimed: not null } ? 0.32f : 0.55f : 1) * elapsed;
        var keys = ((Input.IsDown(Keys.Right) ? 1 : 0) - (Input.IsDown(Keys.Left) ? 1 : 0)) * 2.2f * elapsed;
        var mouse = Input.MouseMove * MouseTurn * (_isAiming ? 0.7f : 1);
        return new Vector2(-bent.X - keys - mouse.X, bent.Y - mouse.Y);
    }

    private void ChooseWeapon()
    {
        var weapons = _profile.Weapons;
        if (weapons.Count == 0)
        {
            return;
        }

        var index = weapons.IndexOf(_profile.Current!);
        var step = (Input.IsPressed(Keys.R) || Input.WheelMove < 0 ? 1 : 0) - (Input.IsPressed(Keys.Q) || Input.WheelMove > 0 ? 1 : 0);
        var chosen = step == 0 ? _profile.Current : weapons[(index + step + weapons.Count) % weapons.Count];
        for (var i = 0; i < WeaponSpec.All.Count; i++)
        {
            if (Input.IsPressed(Keys.D1 + i) && _profile.Get((WeaponKind)i) is { } known)
            {
                chosen = known;
            }
        }

        if (chosen != _profile.Current)
        {
            _profile.Current = chosen;
            _sounds?.Play("weapon_change", 0.3f, 0);
        }

        _wheel = _profile.Current!.Kind;
    }

    private void ChooseInWheel()
    {
        var way = new Vector2(Input.RightStick.X, -Input.RightStick.Y) + new Vector2(Input.Stick.X, -Input.Stick.Y) + (Input.MouseMove * 0.08f);
        way += new Vector2((Input.IsDown(Keys.D, Keys.Right) ? 1 : 0) - (Input.IsDown(Keys.A, Keys.Left) ? 1 : 0), (Input.IsDown(Keys.S, Keys.Down) ? 1 : 0) - (Input.IsDown(Keys.W, Keys.Up) ? 1 : 0));
        if (way.Length() < 0.5f)
        {
            return;
        }

        way.Normalize();
        var chosen = _profile.Weapons.MaxBy(weapon => Vector2.Dot(SalvageHud.GetWheelWay((int)weapon.Kind), way))!;
        if (chosen.Kind != _wheel)
        {
            _wheel = chosen.Kind;
            _profile.Current = chosen;
            _sounds?.Play("weapon_change", 0.2f, 0.3f);
        }
    }

    private void Answer(MissionEvent happening)
    {
        _effects.Show(happening);
        _sounds?.Play(happening, _camera.Position);
        switch (happening.Kind)
        {
            case EventKind.Cog:
                _sinceGain = 0;
                break;
            case EventKind.Burst or EventKind.Slam or EventKind.Crash or EventKind.BossDown:
                _camera.Shake(0.5f / (1 + (Vector3.Distance(happening.Place, _mission.Hero.Position) * 0.15f)));
                break;
            case EventKind.StrikeHit:
                _hitStop = 0.045f * happening.Value;
                _camera.Shake(0.05f * happening.Value);
                break;
            case EventKind.HammerSlam:
                _camera.Shake(0.12f);
                break;
            case EventKind.LevelUp:
                Notify($"{_profile.Get(happening.Weapon)!.Name}: level {happening.Value:0}", SalvageHud.Gold);
                break;
            case EventKind.Star:
                Notify("A hidden star: two pieces of glass", SalvageHud.Teal);
                break;
            case EventKind.Cell:
                var cell = _mission.Chapter switch { 5 => "Key of the dam", 9 => "Moon crystal", _ => "Power cell" };
                Notify($"{cell} {_mission.TakenCells.Count}/{_mission.Zone.Cells.Count}", SalvageHud.Teal);
                break;
            case EventKind.LampLit when _mission.Goal.Kind == GoalKind.Light:
                Notify($"Light {_mission.Lamps.Count(lamp => lamp.IsLit && lamp.Spot.Group == _mission.Goal.Group)}/{_mission.Total}", SalvageHud.Teal);
                break;
            case EventKind.Treasure:
                Notify($"A treasure: {TreasureSpec.Get((Treasure)_mission.Chapter).Name}", SalvageHud.Gold);
                Save();
                break;
            case EventKind.QuestDone:
                Notify($"{_mission.Errand.Quest.Friend} gives {Errand.GetCogs(_mission.Zone)} cogs and {Quest.Glass} pieces of glass", SalvageHud.Gold);
                Save();
                break;
            case EventKind.QuestLost:
                Notify($"Too late! Talk to {_mission.Errand.Quest.Friend} to try again", SalvageHud.Text);
                break;
            case EventKind.Saved:
                Notify("The Ember Heart saves Tock", SalvageHud.Gold);
                break;
            case EventKind.GoalDone:
                Save();
                break;
            case EventKind.HeroFell or EventKind.HeroDown:
                _fade = happening.Kind == EventKind.HeroFell ? 0.8f : 0;
                break;
        }
    }

    private void FinishChapter()
    {
        var isEnd = _profile.Advance();
        Save();
        if (!isEnd)
        {
            ShowScreen(Screen.Flight);
            return;
        }

        StartMission();
        _camera.Orbit(_mission.Zone.Ship + new Vector3(0, 2, 4), 0.3f, 0.16f, 11);
        Tell("ending", () => ShowScreen(Screen.Ending));
        _isDancing = true;
    }

    private void StepTalk(float elapsed)
    {
        _cast.Pose("Idle-cycle", _isDancing ? "VictorySign" : "Idle", elapsed);
        _letters += LettersPerSecond * elapsed;
        var text = _talk[_line].Text;
        if (Input.IsPressed(Keys.Escape) || (Input.IsPressed(Keys.Enter) && _sinceScreen > 0.2f))
        {
            _line = _talk.Count;
        }
        else if (Input.IsPressed(Keys.Space, Keys.E) || (Input.IsClicked && _sinceScreen > 0.2f))
        {
            // shows the whole line first, for a player who reads fast
            if (_letters < text.Length)
            {
                _letters = text.Length;
            }
            else
            {
                (_line, _letters) = (_line + 1, 0);
            }
        }

        if (_line >= _talk.Count)
        {
            // keeps a line for the last picture of the talk
            _line = _talk.Count - 1;
            _isDancing = false;
            _afterTalk?.Invoke();
        }
    }

    private void StepShop()
    {
        var (x, y) = GetMenuMove();
        // waits a moment, because a hero who walks to the stall still holds a direction
        if ((x, y) != (0, 0) && _sinceScreen > 0.25f)
        {
            _shop.Move(x, y);
            _sounds?.Play("coin", 0.1f, -0.4f);
        }

        if (Input.IsPressed(Keys.Escape, Keys.LeftShift, Keys.E, Keys.Enter) && _sinceScreen > 0.15f)
        {
            if (!_shop.Leave())
            {
                Save();
                ShowScreen(Screen.Play);
            }

            return;
        }

        if (!Input.IsPressed(Keys.Space))
        {
            return;
        }

        var (wasUpgrading, isArmor) = (_shop.IsUpgrading, _shop.Chosen == Shop.Armor);
        var isBought = _shop.Press();
        if (isBought && isArmor)
        {
            _mission.Heal();
        }

        var isOpened = _shop.IsUpgrading && !wasUpgrading;
        _sounds?.Play(isBought ? "level" : isOpened ? "coin" : "land", isBought ? 0.4f : 0.3f, 0);
    }

    private (int X, int Y) GetMenuMove()
    {
        var y = (Input.IsRepeated(Keys.Down, Keys.S) ? 1 : 0) - (Input.IsRepeated(Keys.Up, Keys.W) ? 1 : 0);
        var x = (Input.IsRepeated(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsRepeated(Keys.Left, Keys.A) ? 1 : 0);
        var stick = Input.Stick;
        var isPushed = stick.Length() > 0.6f;
        if (isPushed && !_wasTrigger)
        {
            (x, y) = MathF.Abs(stick.X) > MathF.Abs(stick.Y) ? (Math.Sign(stick.X), 0) : (0, -Math.Sign(stick.Y));
        }

        _wasTrigger = isPushed;
        return (x, y);
    }

    private void StepPause()
    {
        MoveChoice();
        if (Input.IsPressed(Keys.Escape) || (Input.IsPressed(Keys.LeftShift)))
        {
            ShowScreen(Screen.Play);
        }
        else if (IsConfirmed())
        {
            if (_choice == 0)
            {
                ShowScreen(Screen.Play);
            }
            else if (_choice == 1)
            {
                OpenMap();
            }
            else
            {
                Save();
                StartMission();
                ShowScreen(Screen.Title);
            }
        }
    }

    private void StepFlight(float elapsed)
    {
        _cast.Pose("Idle-cycle", "Idle", elapsed);
        // goes to the ship first, because the fight ended far from it
        _camera.Orbit(_mission.Zone.Ship + new Vector3(0, 3 + (GetLift() * 0.6f), 0), 0.5f + (_sinceScreen * 0.08f), 0.12f, 17);
        if (_sinceScreen > FlightTime)
        {
            StartMission();
            ShowScreen(Screen.Play);
        }
    }

    private float GetLift()
    {
        return _screen == Screen.Flight ? MathF.Pow(MathF.Max(0, _sinceScreen - 0.6f), 2.6f) * 1.8f : 0;
    }

    private void DrawCast(Matrix view, Matrix projection, Look look)
    {
        _cast.Begin(view, projection, look);
        var ship = _mission.Zone.Ship;
        _cast.DrawWreck(view, projection, look);
        foreach (var beast in _wildlife.Beasts)
        {
            _cast.DrawAnimal(beast);
        }

        if (_mission.Chapter == 0)
        {
            foreach (var (x, z, size) in new[] { (-30f, -8f, 5f), (-33f, -5f, 3f), (27f, -8f, 6f), (30f, 12f, 4f), (8f, -36f, 5f), (-8f, 30f, 3.2f), (12f, 30f, 4.5f), (-28f, 26f, 5f), (36f, -4f, 3f) })
            {
                _cast.DrawMushroom(_mission.Zone.Drop(x, z), x, size);
            }
        }

        if (_screen is Screen.Title or Screen.Ending || (_screen == Screen.Talk && _profile.IsFinished && _isDancing))
        {
            var center = ship + new Vector3(0, 0, _screen == Screen.Title ? 4.5f : 5);
            _cast.DrawHero(new Hero(center + new Vector3(0.9f, 0, 0)) { Heading = MathHelper.Pi - 0.2f }, null, Vector3.Forward, _time);
            _cast.DrawFriend(center + new Vector3(-1, 0, 0.2f), MathHelper.Pi + 0.3f, _screen == Screen.Ending ? "VictorySign" : "Idle");
            return;
        }

        // stands beside the first stall of each world
        var friend = _mission.Chapter == 0 ? _mission.Zone.Drop(3.2f, 14.8f, 0.25f) : _mission.Zone.Stalls[0] + new Vector3(-2.2f, 0, 0.6f);
        var toHero = _mission.Hero.Position - friend;
        _cast.DrawFriend(friend, MathF.Atan2(-toHero.X, -toHero.Z));
        foreach (var barrel in _mission.Barrels.Where(barrel => barrel.IsAlive))
        {
            _cast.DrawBarrel(barrel.Position);
        }

        var helper = _mission.Errand.Quest.Place;
        var toHelper = _mission.Hero.Position - helper;
        _cast.DrawHelper(_mission.Chapter, helper, MathF.Atan2(-toHelper.X, -toHelper.Z), _time);

        foreach (var foe in _mission.Foes)
        {
            _cast.DrawFoe(foe, _time);
        }

        if ((_mission.Boss ?? _mission.Friend) is { } boss)
        {
            _cast.DrawBoss(boss, _time);
        }

        if (_screen != Screen.Flight)
        {
            var goal = _mission.AimPoint ?? _mission.Aimed?.Center;
            var aim = goal is { } place ? Vector3.Normalize(place - _mission.Muzzle) : _mission.Hero.Facing;
            _cast.DrawHero(_mission.Hero, _profile.Current, aim, _time);
        }
    }

    private void DrawInside(Rectangle place, Action<float> draw)
    {
        var whole = GraphicsDevice.Viewport;
        // is read before the view becomes the small place of the face
        var scale = _canvas.Scale;
        GraphicsDevice.Viewport = new Viewport(Round(place.X), Round(place.Y), Round(place.Right) - Round(place.X), Round(place.Bottom) - Round(place.Y));
        // covers the world behind the face, and lets the face draw over it
        GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1, 0);
        Shapes.Begin(Matrix.Identity, Matrix.Identity);
        var (low, high) = (new Color(52, 48, 74), new Color(84, 76, 108));
        Shapes.Triangle(new Vector3(-1, -1, 0.99f), new Vector3(1, -1, 0.99f), new Vector3(1, 1, 0.99f), low, low, high);
        Shapes.Triangle(new Vector3(-1, -1, 0.99f), new Vector3(1, 1, 0.99f), new Vector3(-1, 1, 0.99f), low, high, high);
        Shapes.End();
        draw(place.Width / (float)place.Height);
        GraphicsDevice.Viewport = whole;

        int Round(int units)
        {
            return (int)MathF.Round(units * scale);
        }
    }

    private void DrawTitle(int width, int height)
    {
        // sets one flat color behind all the texts, because the worlds are too rich to read over them
        _canvas.Rectangle(0, 0, 530, height + 1, SalvageHud.Panel * 0.9f);
        _canvas.Text("Stardust", 66, 76, SalvageHud.Gold, 11);
        _canvas.Text("Salvage", 66, 172, SalvageHud.Text, 11);
        _canvas.Text("Two robots, nine worlds, one very greedy man", 70, 274, SalvageHud.Soft);
        DrawChoices();
        if (HasTale)
        {
            _canvas.Text($"World: {Chapters.GetName(_profile.Chapter)}", 74, height - 284, SalvageHud.Teal);
        }

        _canvas.Text($"{Name("A", "Space")}: choose", 74, height - 36, SalvageHud.Soft);
    }

    private void DrawChoices()
    {
        var (left, top) = GetMenuPlace();
        for (var i = 0; i < Choices.Length; i++)
        {
            _canvas.Rectangle(left, top + (i * 46), 420, 40, (i == _choice ? SalvageHud.Chosen : SalvageHud.Panel) * 0.92f);
            if (i == _choice)
            {
                _canvas.Rectangle(left, top + (i * 46), 5, 40, SalvageHud.Gold);
            }

            _canvas.Text(Choices[i], left + 24, top + (i * 46) + 10, i == _choice ? SalvageHud.Text : SalvageHud.Soft, 3);
        }
    }

    private void DrawPause(int width, int height)
    {
        _canvas.Rectangle(0, 0, width, height, Color.Black * 0.45f);
        _canvas.CenteredText("Pause", width / 2f, (height / 2f) - 250, SalvageHud.Gold, 5);
        DrawChoices();
        var top = (height / 2f) - 36;
        _canvas.Rectangle((width / 2f) - 330, top, 660, 330, SalvageHud.Panel);
        (string Action, string Pad, string Keys)[] rows =
        [
            ("Run, look", "Left stick, right stick", "ZQSD or WASD, mouse"),
            ("Jump, again, hold to glide", "A", "Space"),
            ("Dash through the shots", "B", "Shift"),
            ("Hammer, three times or in the air; stall, ship", "X", "E"),
            ("Fire", "Right trigger", "Left button or F"),
            ("Aim freely", "Hold left trigger", "Hold right button or C"),
            ("Weapons, time almost stops", "Hold Y", "Hold Tab"),
            ("Next weapon", "LB, RB", "Wheel, 1 to 6"),
            ("Full screen", "Press right stick", "F11")
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            _canvas.Text(rows[i].Action, (width / 2f) - 306, top + 20 + (i * 34), SalvageHud.Text);
            _canvas.Text(Name(rows[i].Pad, rows[i].Keys), (width / 2f) + 40, top + 20 + (i * 34), SalvageHud.Gold);
        }

        _canvas.CenteredText("The game saves by itself after each goal, at the stall and when you leave", width / 2f, top + 342, SalvageHud.Text);
    }

    private void DrawPlayHud(int width, int height)
    {
        var viewProjection = _camera.View * CreateProjection(62, 0.15f, 700);
        foreach (var number in _effects.Sparks.Numbers)
        {
            if (Project(number.Place, viewProjection) is { } place)
            {
                _canvas.CenteredText(number.Text, place.X, place.Y, number.Color * (1 - (number.Age / Sparks.Number.Life)));
            }
        }

        // shows the target only while the hero fires without the cross, because a mark that is always there hides the world
        if (_targetLeft > 0 && _mission.AimPoint is null && _mission.Aimed is { } target && Project(target.Center, viewProjection) is { } aim)
        {
            _hud.DrawTarget(target, aim, MathF.Min(1, _targetLeft / TargetFade));
        }

        if (_mission.AimPoint is not null)
        {
            _hud.DrawCross(new Vector2(width / 2f, height / 2f), _mission.Aimed is not null);
        }

        if (_mission.Boss is null)
        {
            DrawArrow(_mission.Marker, SalvageHud.Teal, viewProjection, width, height);
            if (_mission.Errand.Marker is { } quest)
            {
                DrawArrow(quest, SalvageHud.Gold, viewProjection, width, height);
            }
            else if (_mission.Errand.IsOffered && !_mission.IsFriendOpen && IsNear(_mission.Errand.Quest.Place, 34)
                && Project(_mission.Errand.Quest.Place + new Vector3(0, 3.6f, 0), viewProjection) is { X: > 60, Y: > 100 } point && point.X < width - 60 && point.Y < height - 120)
            {
                _hud.DrawFind(point, _mission.Errand.Quest.Friend, SalvageHud.Gold);
            }

            DrawFinds(viewProjection, width, height);
        }

        _hud.DrawPlay(_mission, Input, width, height, _sinceGain);
        if (Input.IsDown(Keys.Tab) && _profile.Weapons.Count > 1)
        {
            _hud.DrawWheel(_profile, _wheel, width, height);
        }
        else if (_mission.IsDown)
        {
            _canvas.Banner("Tock needs a repair", "Dot brings you back", SalvageHud.Gold);
        }
        else if (_mission.IsNearStall)
        {
            _hud.DrawPrompt(_mission.IsStallOpen ? Name("X", "E") : "Stall", _mission.IsStallOpen ? "Open the stall" : "Closed while an enemy is near", width, height);
        }
        else if (_mission.IsFriendOpen && !_mission.Errand.IsActive)
        {
            _hud.DrawPrompt(Name("X", "E"), $"Talk to {_mission.Errand.Quest.Friend}", width, height);
        }
        else if (_mission.IsShipOpen)
        {
            _hud.DrawPrompt(Name("X", "E"), "Take the ship", width, height);
        }
        else if (GetHint() is { } hint && _hints.IsShown(hint.Text))
        {
            _hud.DrawPrompt(hint.Button, hint.Text, width, height);
        }

        if (_noticeLeft > 0)
        {
            _hud.DrawNotice(_notice, _noticeColor, width, MathF.Min(1, _noticeLeft * 2));
        }
    }

    /// <summary>
    /// Ends the advice about a move that the player has done.
    /// </summary>
    private void LearnMoves()
    {
        var hero = _mission.Hero;
        if (hero.IsGliding)
        {
            _hints.Learn(GlideHint);
            _hints.Learn(WindHint);
        }

        if (hero.Rail is not null)
        {
            _hints.Learn(RailHint);
        }

        if (hero.HasDashed)
        {
            _hints.Learn(DashHint);
        }

        if (hero.HasStruck && hero.Blow == Blow.All[^1])
        {
            _hints.Learn(HammerHint);
        }
    }

    /// <summary>
    /// Names the button that the goal needs, the first time that it is needed.
    /// </summary>
    private (string Button, string Text)? GetHint()
    {
        return (_mission.Chapter, _profile.Step) switch
        {
            (0, 0) when _mission.Time < 14 => (Name("Left stick", "ZQSD or WASD"), "Run to the light"),
            (0, 1) => (Name("X", "E"), HammerHint),
            (0, 2) => _isAiming
                ? (Name("Right trigger", "Left button"), "Fire at the cross")
                : (Name("Left trigger", "Right button"), "Hold it to aim, then fire"),
            (0, 3) when _mission.Time < 200 && _mission.SinceHurt < 4 => (Name("B", "Shift"), DashHint),
            (1, 1) when _mission.Hero.Position.Z < -24 => (Name("A, A, hold A", "Space, space, hold"), GlideHint),
            (4, 1) when IsNear(_mission.Zone.Springs[0].Place) => ("Flower", "Step on it to fly up"),
            (6, 3) or (8, 0) or (8, 2) when _mission.Lamps.Exists(lamp => !lamp.IsLit && IsNear(lamp.Position)) => (Name("X", "E"), "Strike the lamp"),
            (6, 5) when _mission.Boss is SnowBear { State: SnowBear.Mode.Throw } => (Name("X", "E"), "Strike the snowball back"),
            (10, 1) => ("Wheel", "Jump on a cabin when it is low"),
            (9, 0) when _mission.Time < 20 => (Name("A, then A", "Space, then space"), "Jump twice to go very far"),
            (7, 1) or (7, 2) or (11, 2) when !_mission.Hero.IsGliding => (Name("A, A, hold A", "Space, space, hold"), WindHint),
            (2, 2) or (2, 6) or (3, 3) or (6, 2) or (7, 4) or (10, 3) or (11, 4) when _mission.Hero.Rail is null => (Name("A", "Space"), RailHint),
            _ => null
        };
    }

    private bool IsNear(Vector3 place, float reach = 9)
    {
        return Vector3.Distance(place, _mission.Hero.Position) < reach;
    }

    /// <summary>
    /// Shows the hidden things that are near, to a hero with the compass.
    /// </summary>
    private void DrawFinds(Matrix viewProjection, int width, int height)
    {
        const float reach = 48;
        if (!_profile.Treasures.Contains(Treasure.Compass))
        {
            return;
        }

        var zone = _mission.Zone;
        for (var i = 0; i < zone.Stars.Count; i++)
        {
            if (!_profile.Found.Contains($"{_mission.Chapter}-{i}"))
            {
                Show(zone.Stars[i], "Star", SalvageHud.Gold);
            }
        }

        if (!_mission.HasTreasure)
        {
            Show(zone.Treasure, "Treasure", new Color(226, 132, 150));
        }

        void Show(Vector3 place, string name, Color color)
        {
            if (Vector3.Distance(place, _mission.Hero.Position) < reach && Project(place + new Vector3(0, 1.2f, 0), viewProjection) is { } point
                && point.X > 60 && point.X < width - 60 && point.Y > 90 && point.Y < height - 120)
            {
                _hud.DrawFind(point, name, color);
            }
        }
    }

    private void DrawArrow(Vector3 place, Color color, Matrix viewProjection, int width, int height)
    {
        var goal = place + new Vector3(0, 2.6f, 0);
        var distance = $"{Vector3.Distance(place, _mission.Hero.Position):0} m";
        var point = Vector4.Transform(new Vector4(goal, 1), viewProjection);
        var flat = new Vector2(point.X, -point.Y) / MathF.Max(0.01f, MathF.Abs(point.W));
        if (point.W < 0)
        {
            // points down for a goal behind the view
            flat = new Vector2(flat.X, 1.5f);
        }

        var isInside = point.W > 0 && MathF.Abs(flat.X) < 0.92f && MathF.Abs(flat.Y) < 0.78f;
        flat = new Vector2(MathHelper.Clamp(flat.X, -0.92f, 0.92f), MathHelper.Clamp(flat.Y, -0.74f, 0.68f));
        _hud.DrawArrow(new Vector2((flat.X + 1) * width / 2, (flat.Y + 1) * height / 2), distance, isInside, color);
    }

    private Vector2? Project(Vector3 place, Matrix viewProjection)
    {
        var point = Vector4.Transform(new Vector4(place, 1), viewProjection);
        return point.W <= 0.1f ? null : new Vector2(((point.X / point.W) + 1) * _canvas.Width / 2, (1 - (point.Y / point.W)) * _canvas.Height / 2);
    }
}
