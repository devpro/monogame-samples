using Microsoft.Xna.Framework;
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

    // lets the music of a fight go on for some seconds, so that it does not come and go
    private const float CalmTime = 5;

    // says what waits at each fire, in the order of the fires of the castle
    private static readonly string[] s_notes =
    [
        "The meadow, where the way begins", "The fallen wall, halfway to the gorge", "The last fire before the bridge", "In front of the keep, behind the gate",
        "An empty chapel in the west"
    ];

    private static readonly Vector3 s_steel = new(0.50f, 0.49f, 0.48f);
    private static readonly Vector3 s_blade = new(0.42f, 0.42f, 0.44f);

    // takes the shine and the blue away from the fallen, so that the player is never taken for one of them
    private static readonly Vector3 s_rust = new(0.30f, 0.19f, 0.13f);
    private static readonly Vector3 s_oldBlade = new(0.26f, 0.20f, 0.17f);

    private readonly HoldButton _rollButton = new();
    private readonly SaveFile? _file;

    private Castle _castle = null!;
    private WorldRenderer _renderer = null!;
    private GltfModel _model = null!;
    private GltfModel _guardian = null!;
    private GltfModel _blackKnight = null!;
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
    private float _fightTime;
    private float _souls;
    private bool _hasParried;
    private bool _hasCrouched;
    private bool _isResting;
    private bool _isRollBlocked;
    private float[] _flames = [];
    private float _time;
    private float _opening;
    private float _titleTime;
    private string _title = "";
    private bool _hasMoved;
    private float _fallTime;
    private float _fade;
    private Vector2 _shake;

    public FallenKeepGame(SampleOptions options)
        : base("Fallen Keep", options)
    {
        HoldsMouse = true;
        LeavesOnEscape = false;
        _file = options.IsScripted ? null : SaveFile.CreateDefault();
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
        _renderer = new WorldRenderer(GraphicsDevice, assets, _castle, scenery, [_model, _guardian, _blackKnight]);
        _travels = new Travels(_model);
        _lettering = new Lettering(GraphicsDevice, assets);
        _sounds = new Sounds(assets);
        _battle = new Battle(_castle.Obstacles, Random);
        _flames = new float[_castle.Fires.Count];
        Begin(new Journey(_castle.Shrines.Count, _file?.Load()));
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
        _fade = MathF.Min(1, _fade + (elapsed / 2));
        if (_menu is not null)
        {
            StepMenu(_menu);
            if (!_isResting)
            {
                // stands still during a pause, but lets the music go on
                Input.Vibrate(0, 0);
                _sounds?.Step(elapsed, _time, Player.Place.Y, FindMusic());
                return;
            }
        }
        else if (Input.IsPressed(Keys.Escape, Keys.Enter))
        {
            Pause();
        }

        _time += elapsed;
        var isFree = _menu is null;
        StepCamera(elapsed, isFree);
        _battle.Step(elapsed, isFree ? ReadOrder(elapsed) : default);
        StepActors(elapsed);
        StepSounds(elapsed);
        StepSouls(elapsed);
        StepPlaces(elapsed, isFree);
        StepFall(elapsed);
    }

    protected override void DrawWorld()
    {
        var figures = _foes.Select(entry => entry.Actor.Figure).Prepend(_hero.Figure).ToList();
        _renderer.Draw(_camera, GetProjection(), figures, _flames, _opening, _time, Land.Ease(0, 1, _fade) * (1 - (0.75f * Land.Ease(1.2f, FallTime, _fallTime))));
    }

    protected override void DrawHud()
    {
        if (_menu is { } menu)
        {
            _lettering.ShowMenu(menu, _isResting ? [] : GetHelp(), HasPad ? "A: choose    B: back" : "E: choose    Escape: back", _isResting);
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

        if (IsAtGate)
        {
            return $"{ActName}: open the gate";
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

        if (_battle.Opening is { } foe && !Player.IsBusy)
        {
            return $"{(HasPad ? "RB" : "Click")}: {(foe.Body.IsOpen ? "stab the open foe" : "stab him from behind")}";
        }

        if (_journey.Lost is { } lost && _titleTime is > 5 and < 13 && !_battle.IsFighting)
        {
            return $"{lost.Count} souls wait where the knight fell, in a green light";
        }

        _hasCrouched |= Player.IsCrouched;
        if (!_hasCrouched && _battle.Foes.Exists(HasHisBackTurned))
        {
            return $"{(HasPad ? "Press the left stick" : KeyPositions.GetLabel(Keys.X))}: crouch, and come from behind without a sound";
        }

        // explains the lock in the first fight, when it is needed, and then the parry
        return !_battle.IsFighting || _journey.Rest > 0 ? null
            : _battle.Target is null ? $"{(HasPad ? "Press the right stick" : KeyPositions.GetLabel(Keys.C))}: keep the foe in view"
            : _hasParried ? null : $"{ParryName}: parry, just before the blade comes down";
    }

    private bool HasHisBackTurned(Foe foe)
    {
        var way = foe.Body.Place - Player.Place;
        return !foe.IsAwake && !foe.IsGuardian && !foe.Body.IsDead && way.Length() is > 1 and < 16
            && Vector2.Dot(Vector2.Normalize(way), Knight.ToDirection(foe.Body.Heading)) > 0.3f;
    }

    private IReadOnlyList<(string Name, string Use)> GetHelp()
    {
        return HasPad
            ?
            [
                ("Left stick", "Walk, press it to crouch"), ("Right stick", "Look, press it to follow a foe"), ("B", "Roll, hold it to run"), ("RB", "Quick strike"),
                ("RT", "Heavy strike"),
                ("LB or LT", "Parry, just before a blade comes"), ("X", "Drink"), ("A", "Light a fire, rest, open")
            ]
            :
            [
                (KeyPositions.GetLabel(Keys.W, Keys.A, Keys.S, Keys.D), "Walk"), ("Mouse", "Look"), (KeyPositions.GetLabel(Keys.C), "Follow a foe"),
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

        var place = journey.Rest < 0 ? Land.Start : _castle.Rests[journey.Rest].Place;
        ComeBack(place, journey.Rest < 0 ? _castle.Rests[0].Name : _castle.Rests[journey.Rest].Name);
    }

    /// <summary>
    /// Puts the knight at a place, with his full strength, and the foes at their posts.
    /// </summary>
    private void ComeBack(Vector2 place, string title, float heading = MathHelper.Pi)
    {
        var knight = new Knight(place, heading, _travels.Get, _journey.Build);
        var foes = Garrison.Create(_travels.Get, _journey.IsGuardianBeaten, _journey.IsBlackKnightBeaten);
        if (_journey.IsBlackKnightBeaten)
        {
            knight.AddDrink();
        }

        _battle.Start(knight, foes);
        _hero = new Actor(_model, knight, s_steel, s_blade);
        _foes = [.. foes.Select(foe => (foe, foe.IsGuardian ? new Actor(_guardian, foe.Body, Vector3.One, Vector3.One)
            : foe.IsBlackKnight ? new Actor(_blackKnight, foe.Body, Vector3.One, Vector3.One)
            : new Actor(_model, foe.Body, s_rust, s_oldBlade)))];
        _camera = new FollowCamera(MathHelper.Pi);
        (_fallTime, _fade, _fightTime) = (0, 0, 0);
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

            if (_battle.Target is { } target)
            {
                _camera.Watch(_foes.Find(entry => entry.Foe == target).Actor.Place, elapsed);
            }
            else
            {
                TurnCamera(elapsed);
            }
        }

        _camera.Step(elapsed, _hero.Place, _castle.Obstacles, Player.IsCrouched);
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
        if (_isResting && _hero.IsAnimationOver)
        {
            _hero.Play("Kneel", true);
        }

        foreach (var actor in _foes.Select(entry => entry.Actor).Prepend(_hero))
        {
            if (actor.Step(elapsed, _battle.Pace, actor != _hero || !_isResting))
            {
                var isStone = actor.Knight.Place.Y < Land.BridgeStart;
                PlayAt(isStone ? "stone" : "grass", actor.Knight.Place, actor != _hero ? 0.12f : Player.IsCrouched ? 0.05f : 0.16f);
            }
        }
    }

    private void StepSounds(float elapsed)
    {
        _sounds?.Step(elapsed, _time, Player.Place.Y, FindMusic());
        foreach (var (kind, place, isPlayer) in _battle.Happenings)
        {
            var (name, volume) = kind switch
            {
                Happening.Swing => ("swing", 0.32f),
                Happening.Roll => ("roll", 0.22f),
                Happening.Drink => ("drink", 0.4f),
                Happening.Hit => ("hit", 0.5f),
                Happening.HeavyHit => ("heavy", 0.75f),
                Happening.Parry => ("parry", 0.5f),
                _ => ("fall", 0.45f)
            };
            _hasParried |= kind == Happening.Parry;
            PlayAt(name, place, volume);
            // shakes the pad more for the hits that hurt the player
            _shake = kind switch
            {
                Happening.Hit => new Vector2(isPlayer ? 0.6f : 0.15f, 0.35f),
                Happening.HeavyHit => new Vector2(isPlayer ? 0.9f : 0.45f, 0.4f),
                Happening.Parry => new Vector2(0.3f, 0.6f),
                _ => _shake
            };
        }

        _shake *= MathF.Exp(-elapsed * 9);
        Input.Vibrate(MathF.Round(_shake.X, 1), MathF.Round(_shake.Y, 1));
    }

    private void PlayAt(string name, Vector2 place, float volume)
    {
        var way = place - Player.Place;
        var right = new Vector2(-MathF.Cos(_camera.Heading), MathF.Sin(_camera.Heading));
        _sounds?.Play(name, volume / (1 + (way.LengthSquared() * 0.02f)), way.Length() < 0.5f ? 0 : Vector2.Dot(Vector2.Normalize(way), right) * 0.6f);
    }

    private string FindMusic()
    {
        return _battle.Guardian is not null ? "guardian" : _fightTime > 0 ? "fight" : Player.Place.Y < Land.BridgeStart ? "keep" : "march";
    }

    private void StepSouls(float elapsed)
    {
        _fightTime = _battle.IsFighting ? CalmTime : _fightTime - elapsed;
        if (_battle.Souls > 0)
        {
            _journey.Gain(_battle.Souls);
            _file?.Save(_journey.ToData());
        }

        if (!Player.IsDead && _journey.TakeBack(Player.Place) is > 0 and var count)
        {
            _file?.Save(_journey.ToData());
            _sounds?.Play("fire", 0.3f);
            ShowTitle($"{count} souls found again");
        }

        // counts up slowly, so that the eye sees what a foe has given
        _souls = MathHelper.Lerp(_souls, _journey.Souls, 1 - MathF.Exp(-elapsed * 5));
        _renderer.Souls = _journey.Lost is { } lost ? new Vector3(lost.X, Land.GetFloor(lost.X, lost.Z), lost.Z) : null;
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
        // leaves a small glow in a fire that waits for the knight, which shows the way from far
        return shrine < 0 || _journey.IsLit(shrine) ? 1 : 0.12f;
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

    private void ShowFireMenu(int index)
    {
        var canTravel = _journey.LitFires.Count > 1;
        _menu = new Menu(_castle.Rests[_shrine].Name, [
            new MenuLine("Go on", CloseMenu, "", "Saved. The foes are back at their posts"),
            new MenuLine("Grow stronger", () => ShowGrowMenu(0), $"{_journey.Souls} souls", "Souls of the fallen make the knight stronger"),
            new MenuLine("Travel", ShowTravelMenu, "", canTravel ? "Go to another lit fire" : "Light a second fire to travel", canTravel)
        ], CloseMenu, index);
    }

    private void ShowGrowMenu(int index)
    {
        var price = _journey.Price;
        var lines = Enum.GetValues<Trait>().Select(trait =>
        {
            var (now, next) = (Read(_journey.Build), Read(_journey.Foresee(trait)));
            var note = _journey.IsFull(trait) ? "It cannot grow more" : _journey.CanGrow(trait) ? $"Costs {price} of {_journey.Souls} souls"
                : $"Costs {price} souls, the knight has {_journey.Souls}";
            return new MenuLine(trait.ToString(), () => Grow(trait), _journey.IsFull(trait) ? $"{now}" : $"{now} to {next}", note, _journey.CanGrow(trait));

            float Read(Build build)
            {
                return trait switch { Trait.Health => build.Health, Trait.Stamina => build.Stamina, _ => build.Damage };
            }
        });
        _menu = new Menu("Grow stronger", [.. lines, new MenuLine("Back", () => ShowFireMenu(1))], () => ShowFireMenu(1), index);
    }

    private void Grow(Trait trait)
    {
        if (_journey.Grow(trait))
        {
            Player.Grow(_journey.Build);
            _file?.Save(_journey.ToData());
            _sounds?.Play("fire", 0.3f);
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

        _menu = new Menu("Pause", [new MenuLine("Go on", CloseMenu), new MenuLine("Begin a new journey", AskForNewJourney), new MenuLine("Quit", Exit)], CloseMenu);
    }

    private void AskForNewJourney()
    {
        _menu = new Menu("Forget this journey?", [new MenuLine("Keep it", CloseMenu), new MenuLine("Forget it and begin again", StartAgain)], Pause);
    }

    private void StartAgain()
    {
        CloseMenu();
        Begin(new Journey(_castle.Shrines.Count));
        _file?.Save(_journey.ToData());
    }

    private void CloseMenu()
    {
        (_menu, _isResting, _isRollBlocked) = (null, false, true);
    }

    private void StepMenu(Menu menu)
    {
        var step = (Input.IsRepeated(Keys.Down, Keys.S) ? 1 : 0) - (Input.IsRepeated(Keys.Up, Keys.W) ? 1 : 0);
        if (step != 0)
        {
            menu.Move(step);
            _sounds?.Play("move", 0.12f);
        }

        if (Input.IsPressed(Keys.Escape, Keys.Space))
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
        var guardian = _battle.Guardian;
        foreach (var (foe, actor) in _foes.Where(entry => entry.Foe.IsAwake))
        {
            if (foe != guardian && foe.Body.HealthShare < 1 && FindPixel(actor.Place + new Vector3(0, 2.15f, 0)) is { } head)
            {
                _lettering.ShowFoeBar(head, foe.Body.HealthShare);
            }

            if (foe == _battle.Target && FindPixel(actor.Place + new Vector3(0, 1.15f * foe.Body.Size, 0)) is { } chest)
            {
                _lettering.ShowMark(chest);
            }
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
