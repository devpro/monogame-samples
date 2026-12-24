using Microsoft.Xna.Framework;

namespace StardustSalvage;

/// <summary>
/// The last enemy of a world. Each one has its own way to move, its own attacks and its own weak moment.
/// </summary>
public abstract class Boss(string name, float health) : Target(health)
{
    public string Name { get; } = name;

    /// <summary>
    /// Gets the other things that can be hit in the fight.
    /// </summary>
    public virtual IReadOnlyList<Target> Parts => [];

    /// <summary>
    /// Gets the boxes that the fight adds to the world.
    /// </summary>
    public virtual IEnumerable<BoundingBox> Solids => [];

    /// <summary>
    /// Gets if this is the moment to give everything.
    /// </summary>
    public abstract bool IsOpen { get; }

    /// <summary>
    /// Gets the words that tell the player what to do now.
    /// </summary>
    public abstract string Hint { get; }

    public float DownTime { get; private set; }

    protected float Left => Health / MaxHealth;

    public static Boss Create(int chapter, Vector3 arena)
    {
        return chapter switch
        {
            1 => new SandShark(arena),
            2 => new Saucer(arena),
            4 => new ClawKing(arena),
            5 => new ShellRoller(arena),
            6 => new SnowBear(arena),
            7 => new StormDragon(arena),
            8 => new NightOwl(arena),
            9 => new MoonFrog(arena),
            10 => new CircusElephant(arena),
            11 => new LavaSalamander(arena),
            _ => new Titan(arena)
        };
    }

    /// <summary>
    /// Moves the body after the end of the fight.
    /// </summary>
    public virtual void Rest(Mission mission, float elapsed)
    {
    }

    public void Update(Mission mission, float elapsed)
    {
        SinceHit += elapsed;
        if (!IsAlive)
        {
            DownTime += elapsed;
            Rest(mission, elapsed);
            return;
        }

        // dances a short time only, so that the music helps but does not win the fight
        DanceLeft = MathF.Max(0, MathF.Min(DanceLeft, 2.5f) - elapsed);
        Act(mission, DanceLeft > 0 ? elapsed * 0.35f : elapsed);
    }

    protected abstract void Act(Mission mission, float elapsed);

    protected static float GetFlatDistance(Vector3 a, Vector3 b)
    {
        return new Vector2(a.X - b.X, a.Z - b.Z).Length();
    }
}

/// <summary>
/// Old Sawtooth swims under the sand, jumps at the hero, and runs his head into the pillars.
/// </summary>
public sealed class SandShark : Boss
{
    private const float PillarSize = 3;
    private const float PillarRest = 16;
    private const float PillarHeight = 4.5f;
    // points the nose at the hero quickly, because a wide curve passes beside the pillar where the hero hides
    private const float RushTurn = 4;
    private const float LeapTime = 1.15f;
    private const float Ring = 25;
    private const float LastReach = 46;

    private readonly Vector3 _arena;
    private readonly Pillar[] _pillars;
    private float _left = 2.5f;
    private int _leaps;
    private Vector3 _from;
    private Vector3 _to;
    private bool _hasBitten;
    private bool _isAimed;
    private float _turn = 1;

    public SandShark(Vector3 arena)
        : base("Old Sawtooth", 3000)
    {
        _arena = arena;
        Position = arena + new Vector3(0, 0, -16);
        _pillars = [.. new[] { (-12, -11), (12, -11), (-12, 11), (12, 11) }.Select(place => new Pillar(arena + new Vector3(place.Item1, 0, place.Item2)))];
    }

    public enum Mode
    {
        Circle,
        Rush,
        Leap,
        Rest,
        Stunned
    }

    public Mode State { get; private set; } = Mode.Circle;

    /// <summary>
    /// Gets how much of the body is under the sand, from 0 to 1.
    /// </summary>
    public float Depth { get; private set; } = 1;

    /// <summary>
    /// Gets the angle of the body in a jump. It is positive when the nose goes up.
    /// </summary>
    public float Pitch { get; private set; }

    public IReadOnlyList<Pillar> Pillars => _pillars;

    public override Vector3 Center => Position + new Vector3(0, MathHelper.Lerp(1.3f, 0.5f, Depth), 0);

    public override float Radius => MathHelper.Lerp(2.1f, 1.3f, Depth);

    public override float Weakness => State == Mode.Stunned ? 1.6f : Depth > 0.6f ? 0.35f : 1;

    public override bool IsOpen => State == Mode.Stunned;

    public override string Hint => State switch
    {
        Mode.Stunned => "Now! Give him everything!",
        Mode.Rush => "Stay behind a pillar, or dash aside!",
        Mode.Leap => "Run from under him!",
        _ => "Stand behind a stone pillar when he charges"
    };

    public override IEnumerable<BoundingBox> Solids => _pillars.Where(pillar => pillar.IsUp).Select(pillar => pillar.Box);

    protected override void Act(Mission mission, float elapsed)
    {
        foreach (var pillar in _pillars)
        {
            // does not come back around the hero
            if (!pillar.IsUp && GetFlatDistance(pillar.Place, mission.Hero.Position) > 4)
            {
                pillar.DownLeft -= elapsed;
            }
        }

        _left -= elapsed;
        var hero = mission.Hero.Position;
        var distance = GetFlatDistance(Position, hero);
        Depth = MathHelper.Lerp(Depth, State is Mode.Circle or Mode.Rush ? 1 : 0, 1 - MathF.Exp(-6 * elapsed));
        if (State != Mode.Leap)
        {
            Pitch = MathHelper.Lerp(Pitch, 0, 1 - MathF.Exp(-6 * elapsed));
        }

        switch (State)
        {
            case Mode.Circle:
                var angle = MathF.Atan2(Position.X - _arena.X, Position.Z - _arena.Z) + (0.5f * _turn);
                Swim(mission, _arena + new Vector3(MathF.Sin(angle) * 21, 0, MathF.Cos(angle) * 21), 14, 3, elapsed);
                if (_left <= 0)
                {
                    _isAimed = false;
                    Change(mission, Mode.Rush, 3.8f);
                    mission.Tell(EventKind.Roar, Position);
                }

                break;
            case Mode.Rush:
                // turns almost in place before the charge, which also warns the player
                var way = Vector3.Normalize((hero - Position) with { Y = 0 } + new Vector3(0, 0, 0.001f));
                _isAimed |= Vector3.Dot(GetForward(), way) > 0.98f;
                Swim(mission, hero, !_isAimed ? 2 : Left < 0.5f ? 17 : 15, RushTurn, elapsed);
                if (HitPillar(mission))
                {
                    break;
                }

                if (distance < 8.5f && mission.Zone.IsClear(Position + Vector3.Up, mission.Hero.Center))
                {
                    _leaps = Left < 0.5f ? 1 : 0;
                    StartLeap(mission, hero);
                }
                else if (_left <= 0)
                {
                    Change(mission, Mode.Circle, 1.5f);
                }

                break;
            case Mode.Leap:
                Fly(mission);
                break;
            case Mode.Rest:
            case Mode.Stunned:
                if (_left <= 0)
                {
                    _turn = -_turn;
                    Change(mission, Mode.Circle, Left < 0.5f ? 2.2f : 3);
                }

                break;
        }
    }

    private void Change(Mission mission, Mode state, float time)
    {
        (State, _left) = (state, time);
        mission.Tell(EventKind.Sand, Position);
    }

    private void Swim(Mission mission, Vector3 place, float speed, float turn, float elapsed)
    {
        TurnTo(place, turn, elapsed);
        var next = Position + (GetForward() * (speed * elapsed));
        // stays inside the ring of cliffs, but follows a hero into the entrance, which must not be a safe place
        var away = new Vector2(next.X - _arena.X, next.Z - _arena.Z);
        var limit = MathF.Max(Ring, State == Mode.Rush ? GetReach(mission) : GetFlatDistance(Position, _arena));
        if (away.Length() > limit)
        {
            away = Vector2.Normalize(away) * limit;
        }

        Position = new Vector3(_arena.X + away.X, mission.Zone.GetGround(_arena.X + away.X, _arena.Z + away.Y), _arena.Z + away.Y);
        if (State == Mode.Rush && GetFlatDistance(Position, mission.Hero.Position) < 1.9f && mission.Hero.Position.Y < Position.Y + 1.2f)
        {
            mission.HurtHero(14, Position);
        }
    }

    private bool HitPillar(Mission mission)
    {
        var nose = Position + (GetForward() * 1.6f);
        foreach (var pillar in _pillars)
        {
            if (pillar.IsUp && GetFlatDistance(pillar.Place, nose) < (PillarSize / 2) + 0.9f && Position.Y < pillar.Place.Y + PillarHeight)
            {
                // falls to the foot of the pillar when a jump ends there
                Position = Position with { Y = mission.Zone.GetGround(Position.X, Position.Z) };
                pillar.DownLeft = PillarRest;
                Change(mission, Mode.Stunned, 5.5f);
                mission.Tell(EventKind.Crash, pillar.Place + Vector3.Up);
                return true;
            }
        }

        return false;
    }

    private void StartLeap(Mission mission, Vector3 place)
    {
        var way = place - Position;
        way.Y = 0;
        // passes over the hero and lands behind
        _to = place + (Vector3.Normalize(way) * 5);
        var away = _to - _arena;
        var limit = MathF.Max(Ring - 1, GetReach(mission));
        _to = away.Length() > limit ? _arena + (Vector3.Normalize(away) * limit) : _to;
        (_from, _hasBitten) = (Position, false);
        Change(mission, Mode.Leap, LeapTime);
        mission.Tell(EventKind.Roar, Position);
    }

    private float GetReach(Mission mission)
    {
        return MathF.Min(LastReach, GetFlatDistance(mission.Hero.Position, _arena));
    }

    private void Fly(Mission mission)
    {
        var amount = MathHelper.Clamp(1 - (_left / LeapTime), 0, 1);
        var ground = Vector3.Lerp(_from, _to, amount);
        Position = new Vector3(ground.X, mission.Zone.GetGround(ground.X, ground.Z) + (5 * 4 * amount * (1 - amount)), ground.Z);
        Pitch = MathHelper.Lerp(0.9f, -0.9f, amount);
        if (!_hasBitten && Vector3.Distance(Center + (GetForward() * 0.8f), mission.Hero.Center) < 2.5f)
        {
            _hasBitten = true;
            mission.HurtHero(16, Position);
        }

        if (HitPillar(mission) || _left > 0)
        {
            return;
        }

        mission.Waves.Add(new Wave(Position, 11, 17, 10));
        mission.Tell(EventKind.Slam, Position);
        if (_leaps-- > 0)
        {
            StartLeap(mission, mission.Hero.Position);
        }
        else
        {
            Change(mission, Mode.Rest, 1.9f);
        }
    }

    public sealed class Pillar(Vector3 place)
    {
        public Vector3 Place { get; } = place;

        public float DownLeft { get; set; }

        public bool IsUp => DownLeft <= 0;

        public BoundingBox Box { get; } = new(place - new Vector3(PillarSize / 2, 1, PillarSize / 2), place + new Vector3(PillarSize / 2, PillarHeight, PillarSize / 2));
    }
}

/// <summary>
/// The Auditor flies over the deck behind a shield, which three pylons feed.
/// </summary>
public sealed class Saucer : Boss
{
    private const float FlightHeight = 9;
    private const float DownHeight = 1.4f;
    private const float FallenTime = 9.5f;

    private readonly Vector3 _arena;
    private readonly Pylon[] _pylons;
    private float _left = 3;
    private float _sinceShot;
    private int _round;

    public Saucer(Vector3 arena)
        : base("The Auditor", 4600)
    {
        _arena = arena;
        Position = arena + new Vector3(0, 14, -14);
        _pylons = [.. new[] { (-19, 6), (19, 6), (0, -19) }.Select(place => new Pylon(arena + new Vector3(place.Item1, 0, place.Item2)))];
    }

    public enum Mode
    {
        Drift,
        Volley,
        Beam,
        Fallen
    }

    public Mode State { get; private set; } = Mode.Drift;

    public bool HasShield => _pylons.Any(pylon => pylon.IsAlive);

    public override IReadOnlyList<Target> Parts => _pylons;

    public override Vector3 Center => Position + new Vector3(0, 0.5f, 0);

    public override float Radius => 3.2f;

    public override float Weakness => State == Mode.Fallen ? 1.4f : HasShield ? 0.1f : 0.7f;

    // leads the aim to the pylons while the shield is on
    public override bool CanBeAimed => IsAlive && !HasShield;

    public override bool IsOpen => State == Mode.Fallen;

    public override string Hint => State == Mode.Fallen ? "It is down! Shoot!" : State == Mode.Beam ? "Run from the beam!" : "Break the three pylons";

    /// <summary>
    /// Gets the height of the deck below.
    /// </summary>
    public float Deck => _arena.Y;

    /// <summary>
    /// Gets if the beam burns, and not only shows where it will be.
    /// </summary>
    public bool IsBeamHot => State == Mode.Beam && _left < 4;

    protected override void Act(Mission mission, float elapsed)
    {
        _left -= elapsed;
        _sinceShot += elapsed;
        foreach (var pylon in _pylons)
        {
            pylon.SinceHit += elapsed;
        }

        var hero = mission.Hero.Position;
        if (State != Mode.Fallen && !HasShield)
        {
            (State, _left) = (Mode.Fallen, FallenTime);
            mission.Tell(EventKind.Crash, Position);
        }

        var height = _arena.Y + (State == Mode.Fallen ? DownHeight : FlightHeight);
        Position = Position with { Y = MathHelper.Lerp(Position.Y, height, 1 - MathF.Exp(-(State == Mode.Fallen ? 3.5f : 1.5f) * elapsed)) };
        Heading += elapsed * (State == Mode.Fallen ? 0.2f : 0.7f);
        switch (State)
        {
            case Mode.Drift:
                GoTo(_arena + new Vector3(MathF.Sin(mission.Time * 0.5f) * 13, 0, MathF.Cos(mission.Time * 0.37f) * 11), 7, elapsed);
                if (_left <= 0)
                {
                    _round++;
                    (State, _left) = _round % 2 == 1 ? (Mode.Volley, 3.6f) : (Mode.Beam, 5f);
                    if (_round % 3 == 0 && mission.Foes.Count(foe => foe.IsAlive) < 3)
                    {
                        mission.Call(FoeKind.Drone, _arena + new Vector3(-8, 4, 0));
                        mission.Call(FoeKind.Drone, _arena + new Vector3(8, 4, 0));
                    }
                }

                break;
            case Mode.Volley:
                GoTo(_arena, 5, elapsed);
                if (_sinceShot > (Left < 0.5f ? 0.55f : 0.75f))
                {
                    _sinceShot = 0;
                    ShootFan(mission, hero);
                }

                Rest(3);
                break;
            case Mode.Beam:
                GoTo(hero, IsBeamHot ? (Left < 0.5f ? 5.8f : 5) : 9, elapsed);
                if (IsBeamHot && GetFlatDistance(Position, hero) < 2.1f && mission.Hero.Position.Y < Position.Y)
                {
                    mission.HurtHero(12, Position);
                }

                Rest(2.6f);
                break;
            case Mode.Fallen:
                if (_left <= 0)
                {
                    foreach (var pylon in _pylons)
                    {
                        pylon.Repair();
                    }

                    mission.Tell(EventKind.Shield, Position);
                    (State, _left) = (Mode.Drift, 2.5f);
                }

                break;
        }
    }

    private void Rest(float time)
    {
        if (_left <= 0)
        {
            (State, _left) = (Mode.Drift, Left < 0.5f ? time * 0.6f : time);
        }
    }

    private void GoTo(Vector3 place, float speed, float elapsed)
    {
        var way = new Vector3(place.X - Position.X, 0, place.Z - Position.Z);
        var distance = way.Length();
        Position += distance < 0.1f ? Vector3.Zero : way / distance * MathF.Min(distance, speed * elapsed);
    }

    private void ShootFan(Mission mission, Vector3 hero)
    {
        var from = Position + new Vector3(0, -0.6f, 0);
        var way = Vector3.Normalize(hero + new Vector3(0, 0.8f, 0) - from);
        for (var i = -2; i <= 2; i++)
        {
            var turned = Vector3.Transform(way, Matrix.CreateRotationY(i * 0.24f));
            mission.Shots.Add(new Shot(ShotKind.Orb, from, turned * 11.5f, 9) { IsFoe = true });
        }

        mission.Tell(EventKind.FoeShot, from);
    }

    public sealed class Pylon : Target
    {
        public Pylon(Vector3 place)
            : base(300)
        {
            Position = place;
        }

        public override Vector3 Center => Position + new Vector3(0, 1.6f, 0);

        public override float Radius => 1.1f;

        public void Repair()
        {
            Health = MaxHealth;
        }
    }
}

/// <summary>
/// The Better Tock, a giant copy of the hero that Magnate Grasp drives himself.
/// </summary>
public sealed class Titan : Boss
{
    private const float BodyRadius = 2.6f;

    private readonly Vector3 _arena;
    private float _left = 2;
    private int _blows;
    private int _round;
    private bool _hasLanded;
    private Vector3 _from;
    private Vector3 _to;
    private float _sinceRocket;

    public Titan(Vector3 arena)
        : base("The Better Tock", 11500)
    {
        _arena = arena;
        Position = arena + new Vector3(0, 0, -12);
        Heading = MathHelper.Pi;
    }

    public enum Mode
    {
        Walk,
        Slam,
        Leap,
        Rockets,
        Tired,
        Call
    }

    public Mode State { get; private set; } = Mode.Walk;

    /// <summary>
    /// Gets the time since the last change of state, for the animations.
    /// </summary>
    public float Since { get; private set; }

    public bool IsWalking => State == Mode.Walk;

    public override Vector3 Center => Position + new Vector3(0, State == Mode.Tired ? 3 : 4.2f, 0);

    public override float Radius => BodyRadius;

    public override float Weakness => State == Mode.Tired ? 1.5f : 0.6f;

    public override bool IsOpen => State == Mode.Tired;

    public override string Hint => State switch
    {
        Mode.Tired => "He is tired! Now!",
        Mode.Slam => "Jump over the waves!",
        Mode.Leap => "Run, then jump over the wave!",
        Mode.Rockets => "Dash away from the rockets!",
        _ => "Keep away, and wait until he sits down"
    };

    protected override void Act(Mission mission, float elapsed)
    {
        _left -= elapsed;
        Since += elapsed;
        var hero = mission.Hero.Position;
        var distance = GetFlatDistance(Position, hero);
        // pushes away a hero who stands under the feet
        if (State != Mode.Leap && distance < BodyRadius && hero.Y < Position.Y + 4)
        {
            mission.HurtHero(10, Position);
        }

        switch (State)
        {
            case Mode.Walk:
                TurnTo(hero, 2.2f, elapsed);
                if (distance > 7)
                {
                    Position += GetForward() * ((Left < 0.4f ? 6.2f : 4.8f) * elapsed);
                }

                if (_left <= 0)
                {
                    Choose(mission);
                }

                break;
            case Mode.Slam:
                TurnTo(hero, 1.6f, elapsed);
                if (_left <= 0)
                {
                    mission.Waves.Add(new Wave(Position + (GetForward() * 3.4f), 13, 34, 15));
                    mission.Tell(EventKind.Slam, Position + (GetForward() * 3.4f));
                    if (--_blows > 0)
                    {
                        Change(Mode.Slam, 0.95f);
                    }
                    else
                    {
                        Change(Mode.Tired, 4.6f);
                    }
                }

                break;
            case Mode.Leap:
                Leap(mission);
                break;
            case Mode.Rockets:
                TurnTo(hero, 3, elapsed);
                _sinceRocket += elapsed;
                if (_sinceRocket > 0.42f)
                {
                    _sinceRocket = 0;
                    var way = new Vector3(mission.Random.NextSingle() - 0.5f, 1.5f, mission.Random.NextSingle() - 0.5f);
                    mission.Shots.Add(new Shot(ShotKind.Rocket, Center + new Vector3(0, 3, 0), way * 7, 11) { IsFoe = true, Blast = 1.9f, Life = 5 });
                    mission.Tell(EventKind.FoeShot, Center);
                }

                if (_left <= 0)
                {
                    Change(Mode.Walk, 1.6f);
                }

                break;
            case Mode.Call:
                if (_left <= 0)
                {
                    Change(Mode.Walk, 1.5f);
                }

                break;
            case Mode.Tired:
                if (_left <= 0)
                {
                    Change(Mode.Walk, 1.4f);
                }

                break;
        }

        var away = Position - _arena;
        away.Y = 0;
        if (away.Length() > 23)
        {
            away = Vector3.Normalize(away) * 23;
            Position = new Vector3(_arena.X + away.X, Position.Y, _arena.Z + away.Z);
        }
    }

    private void Change(Mode state, float time)
    {
        (State, _left, Since) = (state, time, 0);
    }

    private void Choose(Mission mission)
    {
        _round++;
        switch (_round % 4)
        {
            case 1 or 3:
                _blows = Left > 0.7f ? 1 : Left > 0.4f ? 2 : 3;
                Change(Mode.Slam, 1.05f);
                break;
            case 2:
                Change(Mode.Rockets, Left > 0.5f ? 2.2f : 3.2f);
                break;
            default:
                if (Left < 0.75f && mission.Foes.Count(foe => foe.IsAlive) < 2)
                {
                    mission.Call(FoeKind.Beetle, _arena + new Vector3(-20, 0, 0));
                    mission.Call(FoeKind.Beetle, _arena + new Vector3(20, 0, 0));
                    mission.Tell(EventKind.Roar, Position);
                    Change(Mode.Call, 1.8f);
                }
                else
                {
                    (_from, _to, _hasLanded) = (Position, mission.Hero.Position with { Y = _arena.Y }, false);
                    Change(Mode.Leap, 2.4f);
                    mission.Tell(EventKind.Roar, Position);
                }

                break;
        }
    }

    private void Leap(Mission mission)
    {
        // bends the knees first, then flies for one second
        var amount = MathHelper.Clamp((Since - 0.6f) / 1.1f, 0, 1);
        Position = Vector3.Lerp(_from, _to, amount) + new Vector3(0, 9 * 4 * amount * (1 - amount), 0);
        if (amount >= 1 && !_hasLanded)
        {
            _hasLanded = true;
            mission.Waves.Add(new Wave(Position, 14, 34, 15));
            mission.Tell(EventKind.Slam, Position);
            if (GetFlatDistance(Position, mission.Hero.Position) < 4 && mission.Hero.Position.Y < Position.Y + 2)
            {
                mission.HurtHero(20, Position);
            }
        }

        if (_left <= 0)
        {
            Change(Mode.Tired, 3.4f);
        }
    }
}
