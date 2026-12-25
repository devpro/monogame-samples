using System.Diagnostics;
using System.Runtime;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Models;

namespace FallenKeep;

/// <summary>
/// Reads the keys, steps the fight and the journey, and shows them.
/// </summary>
public sealed class FallenKeepGame : SampleGame
{
    private const float FieldOfView = 55;
    private const float GateTime = 5;
    private const float FallTime = 4.5f;
    private const float FireReach = 2.9f;
    private const float DoorReach = 2.2f;
    private const float ChestReach = 1.9f;
    private const float PassTime = 0.7f;

    // is how far the camera goes to the side during a stab
    private const float TalkView = 0.7f;
    private const float StabView = 1.05f;

    private const int ChestSouls = 600;
    private const int HiddenSouls = 900;

    // are the moments of a crate: the lid moves, the treasure shows, and the knight stands up
    private const float LidTime = 0.7f;
    private const float TreasureTime = 1.6f;
    private const float ChestTime = 2.4f;

    // lets the music of a fight go on for some seconds, so that it does not come and go
    // is how far the stick or the mouse goes to the side for another foe
    private const float Flick = 0.65f;
    private const float Sweep = 130;

    // says what waits at each fire, in the order of the fires of the castle
    private static readonly string[] s_notes =
    [
        "The meadow, where the way begins", "The fallen wall, halfway to the gorge", "The last fire before the bridge", "In front of the keep, behind the gate",
        "An empty chapel in the west", "Under the graves, beside the corridor", "In the cave under the cliff, close to its mouth", "Behind the court, before the throne"
    ];

    private static readonly Vector3 s_steel = new(0.50f, 0.49f, 0.48f);
    private static readonly Vector3 s_blade = new(0.42f, 0.42f, 0.44f);

    // takes the shine and the blue away from the fallen, so that the player is never taken for one of them
    private static readonly Vector3 s_rust = new(0.30f, 0.19f, 0.13f);
    // lifts the black of the empty armours, which would be lost in the dark
    private static readonly Vector3 s_hollow = new(1.9f, 1.75f, 1.6f);
    // darkens the legs of the spiders, which are as yellow as straw in the file
    private static readonly Vector3 s_shell = new(0.42f, 0.34f, 0.30f);
    private static readonly Vector3 s_north = new(0.74f, 0.72f, 0.70f);
    private static readonly Vector3 s_pelt = new(0.62f, 0.62f, 0.68f);
    private static readonly Vector3 s_veil = new(0.86f, 0.83f, 0.80f);
    private static readonly Vector3 s_fur = new(0.82f, 0.82f, 0.86f);
    private static readonly Vector3 s_oldFur = new(0.52f, 0.52f, 0.56f);

    private static readonly Dictionary<Friend, string> s_friends = new()
    {
        [Friend.Wanderer] = "Wanderer/wanderer.glb",
        [Friend.Smith] = "Smith/smith.glb",
        [Friend.Vow] = "Vow/vow_knight.glb"
    };

    private static readonly Vector3 s_squire = new(2.5f, 2.1f, 1.7f);
    private static readonly Vector3 s_keeper = new(2.1f, 1.7f, 1.35f);
    private static readonly Vector3 s_oldBlade = new(0.26f, 0.20f, 0.17f);

    private readonly HoldButton _rollButton = new();
    private readonly SaveFile<JourneyData>? _file;
    private readonly SaveFile<VideoSettings>? _videoFile;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly bool _isScripted;

    private Castle _castle = null!;
    private WorldRenderer _renderer = null!;
    private GltfModel _model = null!;
    private GltfModel _guardian = null!;
    private GltfModel _blackKnight = null!;
    private GltfModel _hollow = null!;
    private GltfModel _queen = null!;
    private Travels _travels = null!;
    private Battle _battle = null!;
    private Actor _hero = null!;
    private List<(Foe Foe, Actor Actor)> _foes = [];
    private FollowCamera _camera = null!;
    private Lettering _lettering = null!;
    private Sounds? _sounds;
    private Journey _journey = null!;
    private Menu? _menu;
    private int _shrine;
    private readonly Score _score = new();
    private GltfModel _wolf = null!;
    private GltfModel _spider = null!;
    private GltfModel _viking = null!;
    private GltfModel _werewolf = null!;
    private List<(Person Person, Animator Animator, float Heading)> _friends = [];
    private Person? _friend;
    private bool _isFlicked;
    private float _sweep;
    private float _souls;
    private VideoSettings _video;
    private int _drawn;
    private int _rate;
    private bool _isResting;
    private bool _isRollBlocked;
    private float[] _flames = [];
    private readonly float[] _lids = new float[Depths.Chests.Count];
    private int? _chest;
    private float _chestTime;
    private float _time;
    private float _opening;
    private float _titleTime;
    private string _title = "";
    private bool _hasMoved;
    private float _fallTime;
    private float _fade;
    private Vector2 _shake;
    private (Vector2 Place, float Heading, string Title)? _goal;

    public FallenKeepGame(SampleOptions options)
        : base("Fallen Keep", options)
    {
        HoldsMouse = true;
        LeavesOnEscape = false;
        _isScripted = options.IsScripted;
        _file = options.IsScripted ? null : SaveFile<JourneyData>.CreateDefault("fallen-keep");
        _videoFile = options.IsScripted ? null : SaveFile<VideoSettings>.CreateDefault("fallen-keep-video");
        // draws a script pixel for pixel, so that it gives the same picture everywhere
        _video = options.IsScripted ? VideoSettings.Beautiful with { Picture = 100 } : _videoFile?.Load()?.Repair() ?? VideoSettings.Beautiful;
        Input.Map(Buttons.B, Keys.Space);
        Input.Map(Buttons.A, Keys.E);
        Input.Map(Buttons.X, Keys.R);
        Input.Map(Buttons.RightShoulder, Keys.J);
        Input.Map(Buttons.RightTrigger, Keys.K);
        // takes both buttons, because the games of this kind do not agree on one
        Input.Map(Buttons.LeftShoulder, Keys.Q);
        Input.Map(Buttons.LeftTrigger, Keys.Q);
        Input.Map(Buttons.LeftStick, Keys.X);
        Input.Map(Buttons.RightStick, Keys.C);
        Input.MapStickToArrows();
    }

    private Knight Player => _battle.Player;

    private bool HasPad => Input.Device == InputDevice.GamePad;

    private string ActName => HasPad ? "A" : "E";

    private string ParryName => HasPad ? "LB" : KeyPositions.GetLabel(Keys.Q);

    private bool IsAtGate => !_journey.IsGateOpen && Player.Place.Y < Castle.GateZ + 9 && Player.Place.Y > Castle.GateZ && MathF.Abs(Player.Place.X) < 4;

    private bool IsDeep => Depths.Contains(Player.Place);

    protected override void Initialize()
    {
        if (!_isScripted)
        {
            // fills the screen from the start, and keeps a window of three quarters of it for F11
            var height = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height * 3 / 4;
            SetWindowSize(height * 16 / 9, height);
            ToggleFullScreen();
        }

        base.Initialize();
    }

    protected override void LoadContent()
    {
        base.LoadContent();
        var assets = Path.Combine(AppContext.BaseDirectory, "Assets");
        _castle = new Castle(assets);
        // keeps the same land for every game, because the place is drawn by hand around it
        var scenery = new Scenery(_castle, assets, new Random(11));
        _model = GltfModel.Load(Path.Combine(assets, "Knight/knight.glb"));
        _guardian = GltfModel.Load(Path.Combine(assets, "Stelae/stelae_knight.glb"));
        _blackKnight = GltfModel.Load(Path.Combine(assets, "BlackKnight/black_knight.glb"));
        _hollow = GltfModel.Load(Path.Combine(assets, "Hollow/hollow_warrior.glb"));
        _wolf = GltfModel.Load(Path.Combine(assets, "Wolf/wolf.glb"));
        _spider = GltfModel.Load(Path.Combine(assets, "Spider/spider.glb"));
        _viking = GltfModel.Load(Path.Combine(assets, "Viking/viking.glb"));
        _werewolf = GltfModel.Load(Path.Combine(assets, "Werewolf/werewolf.glb"));
        _queen = GltfModel.Load(Path.Combine(assets, "Queen/queen.glb"));
        var friends = People.All.Select(person => GltfModel.Load(Path.Combine(assets, s_friends[person.Friend]))).ToList();
        _friends = [.. People.All.Zip(friends, (person, model) => (person, new Animator(model, "Idle"), person.Heading))];
        _renderer = new WorldRenderer(
            GraphicsDevice, assets, _castle, scenery, [_model, _guardian, _blackKnight, _hollow, _wolf, _spider, _viking, _werewolf, _queen, .. friends], _video);
        _travels = new Travels(_model);
        _lettering = new Lettering(GraphicsDevice, assets);
        _sounds = new Sounds(assets);
        _battle = new Battle(_castle.Obstacles, Random);
        _flames = new float[_castle.Fires.Count];
        Begin(new Journey(_castle.Shrines.Count, _file?.Load()));
        // gives back what only the start needed, which is more than the game itself
        GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, true, true);
    }

    protected override void UnloadContent()
    {
        _sounds?.Dispose();
        _renderer.Dispose();
        _lettering.Dispose();
        base.UnloadContent();
    }

    protected override void Step(float elapsed)
    {
        _titleTime += elapsed;
        _fade = _goal is null ? MathF.Min(1, _fade + (elapsed / 2)) : MathF.Max(0, _fade - (elapsed / PassTime));
        if (_menu is not null)
        {
            StepMenu(_menu);
            if (!_isResting)
            {
                // stands still during a pause, but lets the music go on
                Input.Vibrate(0, 0);
                StepAmbience(elapsed);
                if (_friend is not null)
                {
                    StepCamera(elapsed, false);
                }

                return;
            }
        }
        else if (Input.IsPressed(Keys.Escape, Keys.Enter))
        {
            Pause();
        }

        _time += elapsed;
        var isFree = _menu is null && _goal is null && _chest is null;
        StepCamera(elapsed, isFree);
        _battle.Step(elapsed, isFree ? ReadOrder(elapsed) : default);
        StepActors(elapsed);
        StepSounds(elapsed);
        StepSouls(elapsed);
        StepPlaces(elapsed, isFree);
        StepChests(elapsed);
        StepLessons(elapsed);
        StepFall(elapsed);
        StepPassage();
    }

    protected override void DrawWorld()
    {
        var figures = _foes.Select(entry => entry.Actor.Figure).Prepend(_hero.Figure)
            .Concat(_friends.Select(friend => new Figure(friend.Animator.Model,
                new Vector3(friend.Person.Place.X, Land.GetFloor(friend.Person.Place.X, friend.Person.Place.Y), friend.Person.Place.Y),
                friend.Heading, 1, friend.Animator.Matrices, Vector3.One, Vector3.One))).ToList();
        _renderer.Draw(_camera, GetProjection(), figures, _flames, _opening, _time, Land.Ease(0, 1, _fade) * (1 - (0.75f * Land.Ease(1.2f, FallTime, _fallTime))));
    }

    protected override void DrawHud()
    {
        ShowRate();
        if (_menu is { } menu)
        {
            var keys = HasPad ? "A: choose    B: back" : "E: choose    Escape: back";
            keys += menu.Lines.Any(line => line.Turn is not null) ? "    Left or right: change" : "";
            _lettering.ShowMenu(menu, _isResting || menu.Title != "Pause" ? [] : GetHelp(), keys,
                _isResting || _friend is not null || menu.Title == "Video");
            return;
        }

        DrawFoes();
        _lettering.ShowBar(new Vector2(36, 32), 2.5f * Player.MostHealth, 9, Player.HealthShare, new Color(158, 46, 38));
        _lettering.ShowBar(new Vector2(36, 49), 2 * Player.MostStamina, 6, Player.StaminaShare, new Color(98, 128, 74));
        _lettering.Write($"{(HasPad ? "X" : "R")}: drink  {Player.Drinks}", new Vector2(36, 66), 19, new Color(232, 222, 196), true);
        _lettering.ShowSouls((int)MathF.Round(_souls));

        var strength = Land.Ease(1, 2.5f, _titleTime) * Land.Ease(7, 5, _titleTime);
        if (Player.IsDead)
        {
            _lettering.ShowPlace("Fallen", Land.Ease(0.8f, 2.4f, _fallTime));
        }
        else if (strength > 0.01f)
        {
            _lettering.ShowPlace(_title, strength);
        }

        if (FindHint() is { } hint)
        {
            _lettering.ShowHint(hint);
        }
    }

    /// <summary>
    /// Shows the frame rate, which changes twice a second only, so that it can be read.
    /// </summary>
    private void ShowRate()
    {
        _drawn++;
        if (_clock.Elapsed.TotalSeconds >= 0.5)
        {
            _rate = (int)Math.Round(_drawn / _clock.Elapsed.TotalSeconds);
            _drawn = 0;
            _clock.Restart();
        }

        if (_video.ShowsRate)
        {
            _lettering.ShowRate(_rate);
        }
    }

    private Matrix GetProjection()
    {
        return CreateProjection(FieldOfView, 0.12f, 700);
    }

    private string? FindHint()
    {
        if (Player.IsDead)
        {
            return null;
        }

        if (_goal is not null)
        {
            return null;
        }

        if (IsAtGate)
        {
            return $"{ActName}: open the gate";
        }

        if (FindPassage() is { } way)
        {
            return IsShut(way)
                ? way == Depths.Passages[2] ? "This door stays shut while the keeper lives"
                    : way == Depths.Passages[3] ? "Aldric guards the door of the hall" : "The Black Knight guards the door of the crypt"
                : way == Depths.Passages[3] ? $"{ActName}: {(IsDeep ? "go out to the court" : $"go into {way.Name}")}"
                : IsDeep ? $"{ActName}: go up to the open land"
                : $"{ActName}: go {(way == Depths.Passages[1] ? "" : "down ")}into {way.Name}";
        }

        if (Vector2.Distance(Depths.FarEnd, Player.Place) < 5)
        {
            return "Fallen stones close the way. Far behind them, something howls";
        }

        if (FindChest() is not null)
        {
            return _battle.IsFighting ? "The crate waits until the fight is over" : $"{ActName}: open the crate";
        }

        if (People.FindNear(Player.Place) is { } person && !_battle.IsFighting)
        {
            return $"{ActName}: talk to {person.ShortName}";
        }

        if (FindShrine() is { } shrine)
        {
            return _battle.IsFighting ? "The fire waits until the fight is over" : _journey.IsLit(shrine) ? $"{ActName}: rest and save" : $"{ActName}: light the fire";
        }

        if (!_hasMoved || _time < 9)
        {
            return HasPad
                ? "Left stick: walk    B: roll, hold it to run    RB: quick strike    RT: heavy strike"
                : $"{KeyPositions.GetLabel(Keys.W, Keys.A, Keys.S, Keys.D)}: walk    Space: roll, hold it to run    Click: quick strike    Right click: heavy strike";
        }

        if (_battle.Opening is { } foe && !Player.IsBusy && _journey.Grimoire.Offer(Lesson.Stab))
        {
            return $"{(HasPad ? "RB" : "Click")}: {(foe.Body.IsOpen ? "stab the open foe" : "stab him from behind")}";
        }

        if (_journey.Lost is { } lost && _titleTime is > 5 and < 13 && !_battle.IsFighting)
        {
            return $"{lost.Count} souls wait where the knight fell, in a green light";
        }

        if (!_battle.IsFighting && !Player.IsCrouched && _battle.Foes.Exists(HasHisBackTurned) && _journey.Grimoire.Offer(Lesson.Crouch))
        {
            return $"{(HasPad ? "Press the left stick" : KeyPositions.GetLabel(Keys.X))}: crouch, and come from behind without a sound";
        }

        if (_battle.Target is not null && _battle.Foes.Count(foe => foe.IsAwake) > 1 && _journey.Grimoire.Offer(Lesson.NextFoe))
        {
            return $"{(HasPad ? "Push the right stick to a side" : "Move the mouse to a side")}: look at another foe";
        }

        if (_battle.Foes.Exists(foe => foe is { IsAwake: true, Body.IsGuarding: true } && Vector2.Distance(foe.Body.Place, Player.Place) < 5)
            && _journey.Grimoire.Offer(Lesson.Shield))
        {
            return $"{(HasPad ? "RT" : "Right click")}: a heavy strike tears the shield aside";
        }

        // explains the lock in the first fight, when it is needed, and then the parry
        return !_battle.IsFighting ? null
            : _battle.Target is null && _journey.Grimoire.Offer(Lesson.Lock) ? $"{(HasPad ? "Press the right stick" : KeyPositions.GetLabel(Keys.C))}: keep the foe in view"
            : _battle.Target is not null && _journey.Grimoire.Offer(Lesson.Parry) ? $"{ParryName}: parry, just before the blade comes down"
            : null;
    }

    private bool HasHisBackTurned(Foe foe)
    {
        var way = foe.Body.Place - Player.Place;
        return !foe.IsAwake && !foe.IsBoss && !foe.IsBeast && !foe.Body.IsDead && way.Length() is > 1 and < 16
            && Vector2.Dot(Vector2.Normalize(way), Knight.ToDirection(foe.Body.Heading)) > 0.3f;
    }

    private IReadOnlyList<(string Name, string Use)> GetHelp()
    {
        return HasPad
            ?
            [
                ("Left stick", "Walk, press it to crouch"), ("Right stick", "Look, press it to lock a foe"),
                ("B", "Roll, hold it to run"), ("RB", "Quick strike"),
                ("RT", "Heavy strike"),
                ("LB or LT", "Parry, just before a blade comes"), ("X", "Drink"), ("A", "Light a fire, rest, open")
            ]
            :
            [
                (KeyPositions.GetLabel(Keys.W, Keys.A, Keys.S, Keys.D), "Walk"), ("Mouse", "Look"), (KeyPositions.GetLabel(Keys.C), "Lock a foe, the mouse finds another"),
                (KeyPositions.GetLabel(Keys.X), "Crouch, foes do not hear it"), ("Space", "Roll, hold it to run"),
                ("Click or J", "Quick strike"), ("Right click or K", "Heavy strike"),
                (ParryName, "Parry, just before a blade comes"), ("R", "Drink"), ("E", "Light a fire, rest, open")
            ];
    }

    private void Begin(Journey journey)
    {
        _journey = journey;
        _castle.SetGate(journey.IsGateOpen);
        _opening = journey.IsGateOpen ? 1 : 0;
        for (var i = 0; i < _flames.Length; i++)
        {
            _flames[i] = GetFlame(i);
        }

        for (var i = 0; i < _lids.Length; i++)
        {
            _lids[i] = journey.IsEmpty(i) ? 1 : 0;
        }

        _renderer.Lids = _lids;
        var place = journey.Rest < 0 ? Land.Start : _castle.Rests[journey.Rest].Place;
        ComeBack(place, journey.Rest < 0 ? _castle.Rests[0].Name : _castle.Rests[journey.Rest].Name);
    }

    /// <summary>
    /// Puts the knight at a place, with his full strength, and the foes at their posts.
    /// </summary>
    private void ComeBack(Vector2 place, string title, float heading = MathHelper.Pi)
    {
        var knight = new Knight(place, heading, _travels.Get, _journey.Build);
        var foes = Garrison.Create(
            _travels.Get, _journey.IsGuardianBeaten, _journey.IsBlackKnightBeaten, _journey.IsKeeperBeaten, _journey.Has(Deed.HammerFound), _journey.Has(Deed.BeastSlain),
            _journey.Has(Deed.VeilFallen));
        for (var i = 0; i < (_journey.IsBlackKnightBeaten ? 1 : 0) + (_journey.IsEmpty(1) ? 1 : 0) + _journey.Flasks; i++)
        {
            knight.AddDrink();
        }

        _battle.Start(knight, foes);
        _hero = new Actor(_model, knight, s_steel, s_blade);
        _foes = [.. foes.Select(foe => (foe, foe.IsGuardian || foe.IsSentinel ? new Actor(_guardian, foe.Body, Vector3.One, Vector3.One)
            : foe.IsBlackKnight ? new Actor(_blackKnight, foe.Body, Vector3.One, Vector3.One)
            : foe.IsKeeper ? new Actor(_hollow, foe.Body, s_keeper, Vector3.One, "Hammer")
            : foe.Body.Beast == Beast.Wolf ? new Actor(_wolf, foe.Body, foe.Body.Size > 1.1f ? s_oldFur : s_fur, Vector3.One)
            : foe.Body.Beast == Beast.Spider ? new Actor(_spider, foe.Body, s_shell, Vector3.One)
            : foe.IsWerewolf ? new Actor(_werewolf, foe.Body, s_pelt, Vector3.One)
            : foe.IsQueen ? new Actor(_queen, foe.Body, s_veil, Vector3.One)
            : foe.IsNorthman ? new Actor(_viking, foe.Body, s_north, Vector3.One)
            : foe.IsSquire ? new Actor(_hollow, foe.Body, s_squire, Vector3.One, "Dagger")
            : foe.IsHollow ? new Actor(_hollow, foe.Body, s_hollow, Vector3.One)
            : new Actor(_model, foe.Body, s_rust, s_oldBlade)))];
        _camera = new FollowCamera(MathHelper.Pi);
        (_fallTime, _fade, _goal) = (0, 0, null);
        ShowTitle(title);
    }

    private KnightOrder ReadOrder(float elapsed)
    {
        // forgets a press that has just closed a menu, or the knight would roll as it comes up
        _isRollBlocked &= Input.IsDown(Keys.Space);
        _rollButton.Step(elapsed, Input.IsDown(Keys.Space) && !_isRollBlocked);
        var move = ReadMove();
        _hasMoved |= move != Vector2.Zero;
        return new KnightOrder(
            move, _rollButton.IsHeld || Input.IsDown(Keys.LeftShift, Keys.RightShift), Input.IsPressed(Keys.J) || Input.IsClicked, _rollButton.IsTapped)
        {
            IsHeavy = Input.IsPressed(Keys.K) || Input.IsRightClicked,
            IsDrinking = Input.IsPressed(Keys.R),
            IsParrying = Input.IsPressed(Keys.Q),
            IsCrouching = Input.IsPressed(Keys.X)
        };
    }

    private Vector2 ReadMove()
    {
        var move = Input.Stick;
        move.X += (Input.IsDown(Keys.D) ? 1 : 0) - (Input.IsDown(Keys.A) ? 1 : 0);
        move.Y += (Input.IsDown(Keys.W) ? 1 : 0) - (Input.IsDown(Keys.S) ? 1 : 0);
        if (move.LengthSquared() > 1)
        {
            move.Normalize();
        }

        var ahead = Knight.ToDirection(_camera.Heading);
        var right = new Vector2(-ahead.Y, ahead.X);
        return (ahead * move.Y) + (right * move.X);
    }

    private void StepCamera(float elapsed, bool isFree)
    {
        if (_friend is { } friend)
        {
            // brings him out from behind the knight, on the side that the panel leaves free
            var way = friend.Place - Player.Place;
            _camera.TurnTo(MathF.Atan2(way.X, way.Y) + TalkView, elapsed * 1.6f);
        }

        if (isFree)
        {
            if (Input.IsPressed(Keys.C))
            {
                _battle.SwitchLock(Knight.ToDirection(_camera.Heading));
                if (_battle.Target is null)
                {
                    _camera.TurnTo(Player.Heading, MathHelper.Pi);
                }
            }

            if (Player.IsStabbing)
            {
                // goes to the side, because the knight would hide the stab
                _camera.TurnTo(Player.Heading + (MathHelper.WrapAngle(_camera.Heading - Player.Heading) < 0 ? -StabView : StabView), elapsed * 1.6f);
            }
            else if (_battle.Target is not null)
            {
                MoveLock(elapsed);
                var target = _battle.Target;
                _camera.Watch(_foes.Find(entry => entry.Foe == target).Actor.Place, elapsed);
            }
            else
            {
                TurnCamera(elapsed);
            }
        }

        _camera.Step(elapsed, _hero.Place, _castle.Obstacles, Player.IsCrouched, Player.IsStabbing);
    }

    /// <summary>
    /// Goes to the next foe with a flick of the stick, a sweep of the mouse or an arrow.
    /// </summary>
    private void MoveLock(float elapsed)
    {
        var stick = Input.RightStick.X;
        var side = MathF.Abs(stick) > Flick && !_isFlicked ? MathF.Sign(stick) : 0;
        // waits until the stick comes back, so that one flick passes one foe
        _isFlicked = MathF.Abs(stick) > (_isFlicked ? 0.3f : Flick);
        _sweep = (_sweep * MathF.Exp(-elapsed * 6)) + Input.MouseMove.X;
        if (MathF.Abs(_sweep) > Sweep)
        {
            (side, _sweep) = (MathF.Sign(_sweep), 0);
        }

        if (!HasPad)
        {
            side += (Input.IsPressed(Keys.Right) ? 1 : 0) - (Input.IsPressed(Keys.Left) ? 1 : 0);
        }

        if (side != 0)
        {
            var before = _battle.Target;
            _battle.MoveLock(side);
            if (_battle.Target != before)
            {
                _journey.Grimoire.Learn(Lesson.NextFoe);
            }
        }
    }

    private void TurnCamera(float elapsed)
    {
        const float mouse = 0.0024f;
        const float stick = 2.9f;
        _camera.Turn(-Input.MouseMove.X * mouse, Input.MouseMove.Y * mouse);
        _camera.Turn(-Input.RightStick.X * stick * elapsed, -Input.RightStick.Y * stick * 0.7f * elapsed);
        if (HasPad)
        {
            // leaves the arrows out, because the left stick gives them for the menus
            return;
        }

        var across = (Input.IsDown(Keys.Left) ? 1 : 0) - (Input.IsDown(Keys.Right) ? 1 : 0);
        var down = (Input.IsDown(Keys.Down) ? 1 : 0) - (Input.IsDown(Keys.Up) ? 1 : 0);
        _camera.Turn(across * 1.9f * elapsed, down * 1.1f * elapsed);
    }

    private void StepActors(float elapsed)
    {
        // lets the kneeling knight stay on his knee
        if ((_isResting || _chest is not null) && _hero.IsAnimationOver)
        {
            _hero.Play("Kneel", true);
        }

        foreach (var actor in _foes.Select(entry => entry.Actor).Prepend(_hero))
        {
            // hears no step from the Queen, who does not touch the floor
            if (actor.Step(elapsed, _battle.Pace, actor != _hero || (!_isResting && _chest is null)) && actor.Knight.Beast != Beast.Queen)
            {
                var isStone = actor.Knight.Place.Y < Land.BridgeStart || Depths.Contains(actor.Knight.Place);
                PlayAt(isStone ? "stone" : "grass", actor.Knight.Place, actor.Knight.Beast != Beast.None ? 0.05f : actor != _hero ? 0.12f : Player.IsCrouched ? 0.05f : 0.16f);
            }
        }
    }

    private void StepAmbience(float elapsed)
    {
        for (var i = 0; i < _friends.Count; i++)
        {
            var (person, animator, heading) = _friends[i];
            animator.Update(elapsed);
            _friends[i] = (person, animator, People.Turn(person, heading, Player.Place, elapsed));
        }

        var fire = _castle.Fires.Zip(_flames).Where(entry => entry.Second > 0.5f)
            .Select(entry => Vector2.Distance(new Vector2(entry.First.X, entry.First.Z), Player.Place)).DefaultIfEmpty(99).Min();
        _sounds?.Step(elapsed, _time, Player.Place.Y, FindMusic(), fire, IsDeep, Vector2.Distance(Player.Place, Ruins.Graveyard));
    }

    private void StepSounds(float elapsed)
    {
        StepAmbience(elapsed);
        foreach (var (kind, place, isPlayer) in _battle.Happenings)
        {
            var (name, volume) = kind switch
            {
                Happening.Swing => ("swing", 0.32f),
                Happening.Roll => ("roll", 0.22f),
                Happening.Call => ("bell", 0.5f),
                Happening.Drink => ("drink", 0.4f),
                Happening.Hit => ("hit", 0.5f),
                Happening.HeavyHit => ("heavy", 0.75f),
                Happening.Parry => ("parry", 0.5f),
                Happening.Block => ("parry", 0.22f),
                Happening.Growl => ("growl", 0.4f),
                Happening.Bark => ("bark", 0.3f),
                Happening.Yelp => ("yelp", 0.3f),
                Happening.Hiss => ("hiss", 0.2f),
                _ => ("fall", 0.45f)
            };
            if (kind == Happening.Parry)
            {
                _journey.Grimoire.Learn(Lesson.Parry);
            }

            // lowers the voices of the animals, which come from smaller ones
            PlayAt(name, place, volume, kind >= Happening.Growl ? -0.35f : 0);
            // shakes the pad more for the hits that hurt the player
            _shake = kind switch
            {
                Happening.Hit => new Vector2(isPlayer ? 0.6f : 0.15f, 0.35f),
                Happening.HeavyHit => new Vector2(isPlayer ? 0.9f : 0.45f, 0.4f),
                Happening.Parry or Happening.Block => new Vector2(0.3f, 0.6f),
                _ => _shake
            };
        }

        _shake *= MathF.Exp(-elapsed * 9);
        Input.Vibrate(MathF.Round(_shake.X, 1), MathF.Round(_shake.Y, 1));
    }

    private void PlayAt(string name, Vector2 place, float volume, float pitch = 0)
    {
        var way = place - Player.Place;
        var right = new Vector2(-MathF.Cos(_camera.Heading), MathF.Sin(_camera.Heading));
        _sounds?.Play(name, volume / (1 + (way.LengthSquared() * 0.02f)), way.Length() < 0.5f ? 0 : Vector2.Dot(Vector2.Normalize(way), right) * 0.6f, pitch);
    }

    private string FindMusic()
    {
        return _score.Choose(Player.Place, _battle.Champion);
    }

    /// <summary>
    /// Counts what the knight does as learnt.
    /// </summary>
    private void StepLessons(float elapsed)
    {
        var grimoire = _journey.Grimoire;
        grimoire.Step(elapsed);
        foreach (var (lesson, isDone) in new[]
        {
            (Lesson.Crouch, Player.IsCrouched), (Lesson.Lock, _battle.Target is not null), (Lesson.Stab, _battle.Foes.Exists(foe => foe.Body.IsStabbed)),
            (Lesson.Shield, _battle.Foes.Exists(foe => foe is { IsNorthman: true, Body.IsOpen: true }))
        })
        {
            if (isDone)
            {
                grimoire.Learn(lesson);
            }
        }
    }

    private void StepSouls(float elapsed)
    {
        if (_battle.Souls > 0)
        {
            _journey.Gain(_battle.Souls);
            CountFallen();
            _file?.Save(_journey.ToData());
        }

        if (!Player.IsDead && _journey.TakeBack(Player.Place) is > 0 and var count)
        {
            _file?.Save(_journey.ToData());
            _sounds?.Play("bell", 0.4f);
            ShowTitle($"{count} souls found again");
        }

        // counts up slowly, so that the eye sees what a foe has given
        _souls = MathHelper.Lerp(_souls, _journey.Souls, 1 - MathF.Exp(-elapsed * 5));
        _renderer.Souls = _journey.Lost is { } lost ? new Vector3(lost.X, Land.GetFloor(lost.X, lost.Z), lost.Z) : null;
    }

    /// <summary>
    /// Remembers what the friends have asked for.
    /// </summary>
    private void CountFallen()
    {
        foreach (var foe in _battle.Fallen)
        {
            if (foe.IsBroodmother)
            {
                _journey.Do(Deed.HammerFound);
                ShowTitle("The hammer of Brannoc");
            }

            if (foe.IsWerewolf)
            {
                _journey.Do(Deed.BeastSlain);
                ShowTitle("The beast is a man again");
            }

            if (foe.IsQueen)
            {
                _journey.Do(Deed.VeilFallen);
                ShowTitle("The veil has fallen");
            }

            if (foe.Body.Beast != Beast.Wolf)
            {
                continue;
            }

            _journey.Wolves++;
            if (_journey.Wolves == Talk.WolvesToSlay && _journey.Has(Deed.HuntAsked))
            {
                ShowTitle("The road is safe again");
            }
        }
    }

    private void StepPlaces(float elapsed, bool isFree)
    {
        for (var i = 0; i < _flames.Length; i++)
        {
            _flames[i] += MathHelper.Clamp(GetFlame(i) - _flames[i], -elapsed, elapsed * 0.6f);
        }

        if (isFree && !Player.IsBusy && Input.IsPressed(Keys.E))
        {
            if (IsAtGate)
            {
                _journey.IsGateOpen = true;
                _file?.Save(_journey.ToData());
                _sounds?.Play("door", 0.5f);
            }
            else if (FindPassage() is { } way)
            {
                GoThrough(way);
            }
            else if (FindChest() is { } chest)
            {
                OpenChest(chest);
            }
            else if (People.FindNear(Player.Place) is { } person && !_battle.IsFighting)
            {
                ShowTalk(person, 0);
            }
            else if (FindShrine() is { } shrine && !_battle.IsFighting)
            {
                RestAt(shrine);
            }
        }

        if (!_journey.IsGuardianBeaten && _battle.Foes.Exists(foe => foe is { IsGuardian: true, Body.IsDead: true }))
        {
            _journey.IsGuardianBeaten = true;
            _file?.Save(_journey.ToData());
            ShowTitle("The Queen's shield is broken");
        }

        if (!_journey.IsBlackKnightBeaten && _battle.Foes.Exists(foe => foe is { IsBlackKnight: true, Body.IsDead: true }))
        {
            _journey.IsBlackKnightBeaten = true;
            _file?.Save(_journey.ToData());
            Player.AddDrink();
            ShowTitle("One more drink found");
        }

        if (!_journey.IsKeeperBeaten && _battle.Foes.Exists(foe => foe is { IsKeeper: true, Body.IsDead: true }))
        {
            _journey.IsKeeperBeaten = true;
            _file?.Save(_journey.ToData());
            ShowTitle("The keeper sleeps at last");
        }

        if (!_journey.IsGateOpen || _opening >= 1)
        {
            return;
        }

        var before = _opening;
        _opening = MathF.Min(1, _opening + (elapsed / GateTime));
        if (before < 0.55f && _opening >= 0.55f)
        {
            // frees the way when the wings are far enough apart
            _castle.SetGate(true);
            ShowTitle("The Fallen Keep");
        }
    }

    private void StepFall(float elapsed)
    {
        if (!Player.IsDead)
        {
            return;
        }

        if (_fallTime <= 0)
        {
            _journey.Lose(Player.Place);
            _file?.Save(_journey.ToData());
        }

        _fallTime += elapsed;
        if (_fallTime > FallTime)
        {
            var (name, place) = _journey.Rest < 0 ? (_castle.Rests[0].Name, Land.Start) : _castle.Rests[_journey.Rest];
            ComeBack(place, name);
        }
    }

    private Passage? FindPassage()
    {
        return Depths.Passages.FirstOrDefault(way => Vector2.Distance(IsDeep ? way.Inside.Place : way.Outside.Place, Player.Place) < DoorReach);
    }

    private bool IsShut(Passage way)
    {
        return way == Depths.Passages[2] ? !_journey.IsKeeperBeaten
            : !IsDeep && (way == Depths.Passages[0] ? !_journey.IsBlackKnightBeaten : way == Depths.Passages[3] && !_journey.IsGuardianBeaten);
    }

    private void GoThrough(Passage way)
    {
        if (IsShut(way))
        {
            return;
        }

        _sounds?.Play("door", 0.5f);
        _goal = IsDeep
            ? (way.Outside.Place, way.Outside.Heading, way == Depths.Passages[1] ? "The Golden March" : way == Depths.Passages[3] ? "Court of the Veiled Queen" : "The Graveyard")
            : (way.Inside.Place, way.Inside.Heading, way.Title);
    }

    /// <summary>
    /// Brings the knight to the other side of a door while the picture is dark.
    /// </summary>
    private void StepPassage()
    {
        if (_goal is not { } goal || _fade > 0)
        {
            return;
        }

        _goal = null;
        // comes in a few steps ahead, which leaves room for the camera behind him
        Player.MoveTo(goal.Place + (Knight.ToDirection(goal.Heading) * Depths.Entry), goal.Heading);
        _hero.Settle();
        _camera = new FollowCamera(goal.Heading);
        _camera.Step(0, _hero.Place, _castle.Obstacles);
        ShowTitle(goal.Title);
    }

    private int? FindChest()
    {
        for (var i = 0; i < Depths.Chests.Count; i++)
        {
            if (_chest is null && !_journey.IsEmpty(i) && Vector2.Distance(Depths.Chests[i].Place, Player.Place) < ChestReach)
            {
                return i;
            }
        }

        return null;
    }

    private void OpenChest(int chest)
    {
        if (_battle.IsFighting)
        {
            return;
        }

        var way = Depths.Chests[chest].Place - Player.Place;
        Player.MoveTo(Player.Place, MathF.Atan2(way.X, way.Y));
        _hero.Play("KneelDown", false);
        (_chest, _chestTime) = (chest, 0);
    }

    /// <summary>
    /// Lets the lids follow the journey, and the knight take what lies in a crate that he opens.
    /// </summary>
    private void StepChests(float elapsed)
    {
        for (var i = 0; i < _lids.Length; i++)
        {
            var isOpen = _journey.IsEmpty(i) || (i == _chest && _chestTime > LidTime);
            _lids[i] = MathHelper.Clamp(_lids[i] + (isOpen ? elapsed : -elapsed), 0, 1);
        }

        if (_chest is not { } chest)
        {
            return;
        }

        var before = _chestTime;
        _chestTime += elapsed;
        if (before <= LidTime && _chestTime > LidTime)
        {
            _sounds?.Play("door", 0.3f, 0, 0.3f);
        }

        if (before <= TreasureTime && _chestTime > TreasureTime)
        {
            Empty(chest);
        }

        if (_chestTime > ChestTime || Player.IsDead)
        {
            _chest = null;
        }
    }

    private void Empty(int chest)
    {
        _journey.OpenChest(chest);
        var souls = chest == 0 ? ChestSouls : chest > 1 ? HiddenSouls : 0;
        if (souls > 0)
        {
            _journey.Gain(souls);
        }
        else
        {
            Player.AddDrink();
        }

        _file?.Save(_journey.ToData());
        _sounds?.Play("bell", 0.4f);
        ShowTitle(souls > 0 ? $"{souls} souls found" : "One more drink found");
    }

    /// <summary>
    /// Finds the fire where the knight stands.
    /// </summary>
    private int? FindShrine()
    {
        for (var i = 0; i < _castle.Shrines.Count; i++)
        {
            var fire = _castle.Fires[_castle.Shrines[i].Fire];
            if (Vector2.Distance(new Vector2(fire.X, fire.Z), Player.Place) < FireReach)
            {
                return i;
            }
        }

        return null;
    }

    private float GetFlame(int fire)
    {
        var shrine = _castle.Shrines.FindIndex(item => item.Fire == fire);
        // leaves a fire dark until the knight lights it, so that a flame always means a place to rest
        return shrine < 0 || _journey.IsLit(shrine) ? 1 : 0;
    }

    private void RestAt(int shrine)
    {
        if (!_journey.IsLit(shrine))
        {
            _journey.Light(shrine);
            _sounds?.Play("fire", 0.4f);
            ShowTitle("Fire kindled");
        }

        _journey.RestAt(shrine);
        _file?.Save(_journey.ToData());
        // brings the foes back, as the price of a rest
        var (name, _) = _castle.Rests[shrine];
        var (fire, camera) = (_castle.Fires[_castle.Shrines[shrine].Fire], _camera);
        ComeBack(Player.Place, name, MathF.Atan2(fire.X - Player.Place.X, fire.Z - Player.Place.Y));
        (_fade, _camera) = (1, camera);
        _isResting = true;
        _hero.Play("KneelDown", false);
        _shrine = shrine;
        ShowFireMenu(0);
    }

    private void ShowTalk(Person person, int index)
    {
        _friend = person;
        var topics = Talk.GetTopics(person.Friend, _journey);
        _menu = new Menu(person.Name, [.. topics.Select((topic, i) => new MenuLine(topic.Label, () => Ask(person, topic, i), topic.Value, topic.Answer, topic.IsOpen)),
            new MenuLine("Farewell", CloseMenu)], CloseMenu, Math.Min(index, topics.Count));
    }

    private void Ask(Person person, Topic topic, int index)
    {
        if (topic.Act is null)
        {
            return;
        }

        var drinks = _journey.Flasks;
        topic.Act();
        for (var i = drinks; i < _journey.Flasks; i++)
        {
            Player.AddDrink();
        }

        Player.Equip(_journey.Build);
        _file?.Save(_journey.ToData());
        _sounds?.Play("bell", 0.45f);
        ShowTalk(person, index);
    }

    private void ShowFireMenu(int index)
    {
        var canTravel = _journey.LitFires.Count > 1;
        _menu = new Menu(_castle.Rests[_shrine].Name, [
            new MenuLine("Go on", CloseMenu, "", "Saved. The foes are back at their posts"),
            new MenuLine("Grow stronger", () => ShowGrowMenu(0), $"{_journey.Souls} souls", "Souls of the fallen make the knight stronger"),
            new MenuLine("Travel", ShowTravelMenu, "", canTravel ? "Go to another lit fire" : "Light a second fire to travel", canTravel),
            new MenuLine("Grimoire", () => ShowGrimoire(() => ShowFireMenu(3)), "", "What the knight has learnt")
        ], CloseMenu, index);
    }

    private void ShowGrowMenu(int index)
    {
        var price = _journey.Price;
        var lines = Enum.GetValues<Trait>().Select(trait =>
        {
            var note = _journey.IsFull(trait) ? "It cannot grow more" : _journey.CanGrow(trait) ? $"Costs {price} of {_journey.Souls} souls"
                : $"Costs {price} souls, the knight has {_journey.Souls}";
            return new MenuLine(trait.ToString(), () => Grow(trait), _journey.Describe(trait), note, _journey.CanGrow(trait));
        });
        _menu = new Menu("Grow stronger", [.. lines, new MenuLine("Back", () => ShowFireMenu(1))], () => ShowFireMenu(1), index);
    }

    private void Grow(Trait trait)
    {
        if (_journey.Grow(trait))
        {
            Player.Grow(_journey.Build);
            _file?.Save(_journey.ToData());
            _sounds?.Play("bell", 0.45f);
        }

        ShowGrowMenu((int)trait);
    }

    private void ShowTravelMenu()
    {
        // follows the way from the meadow to the keep, so that the list reads as a map
        var fires = Enumerable.Range(0, _castle.Rests.Count).OrderByDescending(fire => _castle.Rests[fire].Place.Y).ToList();
        var lines = fires.Select(fire => !_journey.IsLit(fire) ? new MenuLine("An unlit fire", CloseMenu, "", "Find it on the way, and light it", false)
            : new MenuLine(_castle.Rests[fire].Name, () => Travel(fire), fire == _shrine ? "Here" : "", s_notes[fire], fire != _shrine)).ToList();
        _menu = new Menu("Travel", [.. lines, new MenuLine("Back", () => ShowFireMenu(2))], () => ShowFireMenu(2), Math.Max(0, lines.FindIndex(line => line.IsOpen)));
    }

    private void Travel(int shrine)
    {
        CloseMenu();
        _journey.RestAt(shrine);
        _file?.Save(_journey.ToData());
        ComeBack(_castle.Rests[shrine].Place, _castle.Rests[shrine].Name);
    }

    private void Pause()
    {
        if (Player.IsDead)
        {
            return;
        }

        _menu = new Menu("Pause", [
            new MenuLine("Go on", CloseMenu), new MenuLine("Grimoire", () => ShowGrimoire(Pause)),
            new MenuLine("Video", () => ShowVideo()), new MenuLine("Begin a new journey", AskForNewJourney),
            new MenuLine("Quit", Exit)
        ], CloseMenu);
    }

    private void ShowGrimoire(Action leave)
    {
        // does nothing when a page is chosen, because its text is already there
        _menu = new Menu("Grimoire", [.. Grimoire.GetPages(HasPad).Select(page => new MenuLine(page.Title, () => { }, "", page.Text)), new MenuLine("Back", leave)], leave);
    }

    private void ShowVideo(int index = 0)
    {
        _menu = new Menu("Video", [
            CreateLine(0, "Quality", _video.Level, "Light suits a small computer, and Beautiful a strong graphics card", _video.TurnLevel),
            CreateLine(1, "Picture size", $"{_video.Picture}%", "The first thing to turn down when the game is slow.\nA 4K screen is drawn at 100% at most", _video.TurnPicture),
            CreateLine(2, "Smooth edges", _video.Edges == 0 ? "Off" : $"{_video.Edges}x", "Less stairs on the edges of towers, blades and grass", _video.TurnEdges),
            CreateLine(3, "Shadows", _video.Shadows switch { 1024 => "Simple", 2048 => "Fine", _ => "Finest" }, "How sharp the shadows are", _video.TurnShadows),
            CreateLine(4, "Grass", $"{_video.Grass}%", "How many tufts grow, and how far they are seen", _video.TurnGrass),
            CreateLine(5, "Light", _video.HasFullLight ? "Full" : "Simple", "Full: soft shadows, and every fire shines on the steel",
                _ => _video with { HasFullLight = !_video.HasFullLight }),
            CreateLine(6, "Images", _video.HasFineImages ? "Full" : "Half", "Half takes less memory.\nThis one changes at the next start of the game",
                _ => _video with { HasFineImages = !_video.HasFineImages }),
            CreateLine(7, "Show the frame rate", _video.ShowsRate ? "Yes" : "No", "60 or more is smooth", _ => _video with { ShowsRate = !_video.ShowsRate }),
            new MenuLine("Full screen", SwitchScreen, IsFullScreen ? "Yes" : "No", "F11 does it too", Turn: _ => SwitchScreen()),
            new MenuLine("Back", Pause)
        ], Pause, index);

        MenuLine CreateLine(int place, string label, string value, string note, Func<int, VideoSettings> turn)
        {
            return new MenuLine(label, () => Change(1), value, note, Turn: Change);

            void Change(int step)
            {
                _renderer.Video = _video = turn(step);
                _videoFile?.Save(_video);
                ShowVideo(place);
            }
        }
    }

    private void SwitchScreen()
    {
        ToggleFullScreen();
        ShowVideo(_menu?.Index ?? 0);
    }

    private void AskForNewJourney()
    {
        _menu = new Menu("Forget this journey?", [new MenuLine("Keep it", CloseMenu), new MenuLine("Forget it and begin again", StartAgain)], Pause);
    }

    private void StartAgain()
    {
        CloseMenu();
        Begin(_journey.StartAgain());
        _file?.Save(_journey.ToData());
    }

    private void CloseMenu()
    {
        (_menu, _friend, _isResting, _isRollBlocked) = (null, null, false, true);
    }

    private void StepMenu(Menu menu)
    {
        var step = (Input.IsRepeated(Keys.Down, Keys.S) ? 1 : 0) - (Input.IsRepeated(Keys.Up, Keys.W) ? 1 : 0);
        if (step != 0)
        {
            menu.Move(step);
            _sounds?.Play("move", 0.12f);
        }

        var turn = (Input.IsRepeated(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsRepeated(Keys.Left, Keys.A) ? 1 : 0);
        if (turn != 0 && menu.Turn(turn))
        {
            _sounds?.Play("move", 0.12f);
        }
        else if (Input.IsPressed(Keys.Escape, Keys.Space))
        {
            menu.Leave();
        }
        else if (Input.IsPressed(Keys.E, Keys.Enter) && menu.Choose())
        {
            _sounds?.Play("move", 0.12f);
        }
    }

    private void DrawFoes()
    {
        var look = Matrix.CreateLookAt(_camera.Eye, _camera.Eye + _camera.Forward, Vector3.Up);
        var guardian = _battle.Boss;
        foreach (var (foe, actor) in _foes.Where(entry => entry.Foe.IsAwake || entry.Foe == _battle.Target))
        {
            if (foe != guardian && foe.Body.HealthShare < 1 && !foe.Body.IsDead && FindPixel(actor.Place + new Vector3(0, foe.Body.Tall + 0.35f, 0)) is { } head)
            {
                _lettering.ShowFoeBar(head, foe.Body.HealthShare);
            }

            // marks the foe before he knows it too, and not only in a fight
            if (foe == _battle.Target && !foe.Body.IsDead && FindPixel(actor.Place + new Vector3(0, 0.64f * foe.Body.Tall, 0)) is { } chest)
            {
                _lettering.ShowMark(chest);
            }
        }

        if (_battle.Opening is { } open && !Player.IsBusy && _foes.Find(entry => entry.Foe == open).Actor is { } body
            && FindPixel(body.Place + new Vector3(0, open.Body.Tall + 0.18f, 0)) is { } top)
        {
            _lettering.ShowPointer(top);
        }

        if (guardian is not null)
        {
            _lettering.ShowGuardian(guardian.Name, guardian.Body.HealthShare);
        }

        Vector2? FindPixel(Vector3 place)
        {
            var pixel = GraphicsDevice.Viewport.Project(place, GetProjection(), look, Matrix.Identity);
            return pixel.Z is > 0 and < 1 ? new Vector2(pixel.X, pixel.Y) : null;
        }
    }

    private void ShowTitle(string title)
    {
        (_title, _titleTime) = (title, 0);
    }
}
