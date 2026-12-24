using Microsoft.Xna.Framework;

namespace StardustSalvage;

/// <summary>
/// An old animal that protects a world. Magnate Grasp gives it orders through its mask, until the hero sets it free.
/// </summary>
public abstract class Guardian(string name, float health, Vector3 arena, float ring) : Boss(name, health)
{
    protected Vector3 Arena { get; } = arena;

    protected float Ring { get; } = ring;

    /// <summary>
    /// Gets the time since the last change of state, for the movements of the body.
    /// </summary>
    public float Since { get; protected set; }

    /// <summary>
    /// Gets how the body leans to a side or turns on itself.
    /// </summary>
    public float Roll { get; protected set; }

    public float Pitch { get; protected set; }

    /// <summary>
    /// Gets if the legs or the wings move.
    /// </summary>
    public bool IsMoving { get; protected set; }

    /// <summary>
    /// Goes to the side of the arena, and leaves the middle to the hearth.
    /// </summary>
    public override void Rest(Mission mission, float elapsed)
    {
        (Pitch, Roll, IsMoving) = (0, 0, false);
        var (x, z) = (Arena.X + 11, Arena.Z - 9);
        Position = Vector3.Lerp(Position, new Vector3(x, GetFloor(mission, x, z), z), 1 - MathF.Exp(-1.6f * elapsed));
        TurnTo(mission.Hero.Position, 2, elapsed);
    }

    /// <summary>
    /// Moves on the ground, and tells if the border of the arena stopped the body.
    /// </summary>
    protected bool Go(Mission mission, Vector3 move)
    {
        var next = Position + move;
        var away = new Vector2(next.X - Arena.X, next.Z - Arena.Z);
        var isOut = away.Length() > Ring;
        if (isOut)
        {
            away = Vector2.Normalize(away) * Ring;
        }

        Position = new Vector3(Arena.X + away.X, GetFloor(mission, Arena.X + away.X, Arena.Z + away.Y), Arena.Z + away.Y);
        IsMoving |= move.LengthSquared() > 0.000001f;
        return isOut;
    }

    protected float GetFloor(Mission mission, float x, float z)
    {
        var ground = mission.Zone.GetGround(x, z);
        return float.IsInfinity(ground) ? Arena.Y : ground;
    }

    /// <summary>
    /// Hurts a hero who touches the body.
    /// </summary>
    protected void Touch(Mission mission, float reach, float damage)
    {
        if (GetFlatDistance(Position, mission.Hero.Position) < reach && MathF.Abs(mission.Hero.Position.Y - Position.Y) < 3)
        {
            mission.HurtHero(damage, Position);
        }
    }

    protected void Fan(Mission mission, Vector3 from, ShotKind kind, int count, float angle, float speed, float damage)
    {
        var way = Vector3.Normalize(mission.Hero.Center - from);
        for (var i = 0; i < count; i++)
        {
            var turned = Vector3.Transform(way, Matrix.CreateRotationY((i - ((count - 1) / 2f)) * angle));
            mission.Shots.Add(new Shot(kind, from, turned * speed, damage) { IsFoe = true });
        }

        mission.Tell(EventKind.FoeShot, from);
    }
}

/// <summary>
/// King Clack walks aside behind his claws, which stop every shot from the front. His claws stay in the sand after a charge.
/// </summary>
public sealed class ClawKing(Vector3 arena) : Guardian("King Clack", 3300, arena, 20)
{
    private const float RushTime = 0.85f;

    private float _left = 2.5f;
    private float _side = 1;
    private int _rushes;
    private bool _isFront = true;

    public enum Mode
    {
        Scuttle,
        Raise,
        Rush,
        Stuck,
        Spray
    }

    public Mode State { get; private set; } = Mode.Scuttle;

    public override Vector3 Center => Position + new Vector3(0, 1.5f, 0);

    public override float Radius => 2.5f;

    public override float Weakness => IsOpen ? 1.5f : _isFront ? 0.15f : 1;

    public override bool IsOpen => State == Mode.Stuck;

    public override string Hint => State switch
    {
        Mode.Stuck => "His claws are stuck! Shoot!",
        Mode.Raise or Mode.Rush => "Dash aside!",
        _ => _isFront ? "His claws stop the shots. Go behind him" : "You are behind him. Shoot!"
    };

    protected override void Act(Mission mission, float elapsed)
    {
        _left -= elapsed;
        Since += elapsed;
        IsMoving = false;
        var hero = mission.Hero.Position;
        var way = Vector3.Normalize((hero - Position) with { Y = 0 } + new Vector3(0.0001f, 0, 0));
        _isFront = Vector3.Dot(way, GetForward()) > 0.1f;
        switch (State)
        {
            case Mode.Scuttle:
                // turns slower than the hero runs, so that his back can be reached
                TurnTo(hero, Left < 0.5f ? 1.25f : 1, elapsed);
                var distance = GetFlatDistance(Position, hero);
                var side = new Vector3(-way.Z, 0, way.X) * _side;
                if (Go(mission, (side + (way * (distance > 11 ? 0.8f : distance < 6 ? -0.5f : 0))) * (4.6f * elapsed)))
                {
                    _side = -_side;
                }

                if (_left <= 0)
                {
                    _rushes = Left < 0.5f ? 2 : 1;
                    Change(mission, mission.Random.Next(3) == 0 ? Mode.Spray : Mode.Raise, 0.9f);
                }

                break;
            case Mode.Spray:
                if (_left <= 0)
                {
                    Fan(mission, Center + (GetForward() * 2), ShotKind.Orb, Left < 0.5f ? 7 : 5, 0.22f, 11, 8);
                    Change(mission, Mode.Raise, 0.9f);
                }

                break;
            case Mode.Raise:
                TurnTo(hero, 3.4f, elapsed);
                if (_left <= 0)
                {
                    Change(mission, Mode.Rush, RushTime);
                    mission.Tell(EventKind.Roar, Position);
                }

                break;
            case Mode.Rush:
                Go(mission, GetForward() * (19 * elapsed));
                Touch(mission, 2.7f, 15);
                if (_left <= 0)
                {
                    mission.Waves.Add(new Wave(Position + (GetForward() * 2), 10, 9, 12));
                    mission.Tell(EventKind.Slam, Position + (GetForward() * 2));
                    Change(mission, --_rushes > 0 ? Mode.Raise : Mode.Stuck, _rushes > 0 ? 0.75f : 4.4f);
                }

                break;
            case Mode.Stuck:
                if (_left <= 0)
                {
                    _side = -_side;
                    Change(mission, Mode.Scuttle, 2.6f);
                }

                break;
        }
    }

    private void Change(Mission mission, Mode state, float time)
    {
        (State, _left, Since) = (state, time, 0);
        if (state == Mode.Stuck)
        {
            mission.Tell(EventKind.Sand, Position + (GetForward() * 2));
        }
    }
}

/// <summary>
/// Mudwick throws mud, then rolls in its shell from one side of the marsh to the other, until it is dizzy.
/// </summary>
public sealed class ShellRoller(Vector3 arena) : Guardian("Mudwick", 3900, arena, 21)
{
    private float _left = 3.5f;
    private float _sinceMud;
    private int _bounces;
    private Vector3 _way;

    public enum Mode
    {
        Crawl,
        Hide,
        Roll,
        Dizzy
    }

    public Mode State { get; private set; } = Mode.Crawl;

    public override Vector3 Center => Position + new Vector3(0, 1.8f, 0);

    public override float Radius => 2.4f;

    public override float Weakness => State switch { Mode.Dizzy => 1.5f, Mode.Crawl => 0.55f, _ => 0.06f };

    public override bool IsOpen => State == Mode.Dizzy;

    public override string Hint => State switch
    {
        Mode.Dizzy => "It is dizzy! Now!",
        Mode.Hide => "It hides. Be ready to dash!",
        Mode.Roll => "Dash out of its way!",
        _ => "Shoot, and run from the mud"
    };

    protected override void Act(Mission mission, float elapsed)
    {
        _left -= elapsed;
        _sinceMud += elapsed;
        Since += elapsed;
        IsMoving = false;
        var hero = mission.Hero.Position;
        switch (State)
        {
            case Mode.Crawl:
                TurnTo(hero, 1.2f, elapsed);
                Go(mission, GetForward() * (2.4f * elapsed));
                Touch(mission, 2.6f, 10);
                if (_sinceMud > (Left < 0.5f ? 0.75f : 1.05f))
                {
                    _sinceMud = 0;
                    Spit(mission, hero);
                }

                if (_left <= 0)
                {
                    Change(Mode.Hide, 1.1f);
                    mission.Tell(EventKind.Shield, Position);
                }

                break;
            case Mode.Hide:
                TurnTo(hero, 4, elapsed);
                if (_left <= 0)
                {
                    _bounces = Left < 0.35f ? 7 : Left < 0.7f ? 5 : 4;
                    _way = Aim(hero, 0);
                    Change(Mode.Roll, 14);
                }

                break;
            case Mode.Roll:
                var speed = Left < 0.5f ? 19 : 16;
                Pitch -= speed / 2.2f * elapsed;
                Heading = MathF.Atan2(-_way.X, -_way.Z);
                Touch(mission, 2.5f, 15);
                if (Go(mission, _way * (speed * elapsed)))
                {
                    Bounce(mission, hero);
                }

                break;
            case Mode.Dizzy:
                Pitch = 0;
                Roll = 0.16f * MathF.Sin(Since * 5);
                if (_left <= 0)
                {
                    Roll = 0;
                    Change(Mode.Crawl, Left < 0.5f ? 3.4f : 4.6f);
                }

                break;
        }
    }

    private void Bounce(Mission mission, Vector3 hero)
    {
        mission.Tell(EventKind.Crash, Position);
        if (Left < 0.5f)
        {
            mission.Waves.Add(new Wave(Position, 11, 12, 10));
        }

        if (--_bounces <= 0)
        {
            Change(Mode.Dizzy, 5.2f);
            return;
        }

        // misses the hero a little most of the time, so that the way is not always the same
        _way = Aim(hero, (mission.Random.NextSingle() - 0.5f) * 0.7f);
    }

    private Vector3 Aim(Vector3 hero, float turn)
    {
        var way = (hero - Position) with { Y = 0 };
        // leaves the border even when the hero stands on it
        way = GetFlatDistance(Position, Arena) > Ring - 1 && Vector3.Dot(way, Arena - Position) < 0 ? (Arena - Position) with { Y = 0 } : way;
        return Vector3.Transform(Vector3.Normalize(way + new Vector3(0.001f, 0, 0)), Matrix.CreateRotationY(turn));
    }

    private void Spit(Mission mission, Vector3 hero)
    {
        const float weight = 20;
        const float time = 1.15f;
        var from = Position + new Vector3(0, 3, 0) + (GetForward() * 1.5f);
        var place = hero + (new Vector3(mission.Hero.Velocity.X, 0, mission.Hero.Velocity.Z) * 0.5f);
        mission.Shots.Add(new Shot(ShotKind.Mud, from, ((place - from) / time) + new Vector3(0, weight * time / 2, 0), 10) { IsFoe = true, Weight = weight, Blast = 2 });
        mission.Tell(EventKind.FoeShot, from);
    }

    private void Change(Mode state, float time)
    {
        (State, _left, Since, _sinceMud) = (state, time, 0, 0);
    }
}

/// <summary>
/// Grumblefrost rolls large snowballs over the frozen lake. A blow of the hammer sends one back.
/// </summary>
public sealed class SnowBear(Vector3 arena) : Guardian("Grumblefrost", 5400, arena, 21)
{
    public const float BallRadius = 1.15f;

    private float _left = 2;
    private int _balls;
    private int _round;
    private Vector3 _from;
    private Vector3 _to;

    public enum Mode
    {
        Walk,
        Throw,
        Pounce,
        Rest,
        Stunned
    }

    public Mode State { get; private set; } = Mode.Walk;

    public override Vector3 Center => Position + new Vector3(0, 2.1f, 0);

    public override float Radius => 2.5f;

    public override float Weakness => State == Mode.Stunned ? 1.5f : 0.4f;

    public override bool IsOpen => State == Mode.Stunned;

    public override string Hint => State switch
    {
        Mode.Stunned => "Right on the nose! Shoot!",
        Mode.Throw => "Hit the snowball with the hammer!",
        Mode.Pounce => "Run, then jump over the wave!",
        _ => "Wait for the snowballs"
    };

    public void Stun(Mission mission)
    {
        (State, _left, Since, Pitch) = (Mode.Stunned, 5, 0, 0);
        Position = Position with { Y = GetFloor(mission, Position.X, Position.Z) };
        mission.Tell(EventKind.Crash, Center);
    }

    protected override void Act(Mission mission, float elapsed)
    {
        _left -= elapsed;
        Since += elapsed;
        IsMoving = false;
        var hero = mission.Hero.Position;
        switch (State)
        {
            case Mode.Walk:
                TurnTo(hero, 2, elapsed);
                if (GetFlatDistance(Position, hero) > 9)
                {
                    Go(mission, GetForward() * (5 * elapsed));
                }

                Touch(mission, 2.8f, 14);
                if (_left <= 0)
                {
                    if (++_round % 3 == 0)
                    {
                        (_from, _to) = (Position, hero);
                        Change(Mode.Pounce, 2.2f);
                        mission.Tell(EventKind.Roar, Position);
                    }
                    else
                    {
                        _balls = Left < 0.35f ? 5 : Left < 0.7f ? 4 : 3;
                        Change(Mode.Throw, 1);
                    }
                }

                break;
            case Mode.Throw:
                TurnTo(hero, 4, elapsed);
                if (_left <= 0)
                {
                    RollBall(mission, hero);
                    _balls--;
                    if (_balls > 0)
                    {
                        Change(Mode.Throw, Left < 0.5f ? 1.05f : 1.35f);
                    }
                    else
                    {
                        Change(Mode.Rest, 1.6f);
                    }
                }

                break;
            case Mode.Pounce:
                Pounce(mission);
                break;
            case Mode.Rest:
            case Mode.Stunned:
                if (_left <= 0)
                {
                    Change(Mode.Walk, Left < 0.5f ? 1.2f : 2);
                }

                break;
        }
    }

    private void RollBall(Mission mission, Vector3 hero)
    {
        var way = Vector3.Normalize((hero - Position) with { Y = 0 } + new Vector3(0.001f, 0, 0));
        var place = Position + (way * 3.4f) + new Vector3(0, BallRadius, 0);
        mission.Shots.Add(new Shot(ShotKind.Snowball, place, way * (Left < 0.5f ? 15 : 12.5f), 14) { IsFoe = true, Life = 4 });
        mission.Tell(EventKind.Sand, place);
    }

    private void Pounce(Mission mission)
    {
        var amount = MathHelper.Clamp((Since - 0.7f) / 0.95f, 0, 1);
        var place = Vector3.Lerp(_from, _to, amount);
        Position = place + new Vector3(0, 6 * 4 * amount * (1 - amount), 0);
        Pitch = amount is > 0 and < 1 ? 0.7f - (1.3f * amount) : 0;
        if (amount >= 1)
        {
            mission.Waves.Add(new Wave(Position, 12, 26, 13));
            mission.Tell(EventKind.Slam, Position);
            Touch(mission, 3.6f, 16);
            Go(mission, Vector3.Zero);
            Change(Mode.Rest, 2);
        }
    }

    private void Change(Mode state, float time)
    {
        (State, _left, Since) = (state, time, 0);
    }
}

/// <summary>
/// Skyrend flies around the deck, dives over it, and drinks the storm from a rod. It falls when it is hit enough while it drinks.
/// </summary>
public sealed class StormDragon : Guardian
{
    private const float FlightHeight = 8;
    private const float DrinkTime = 5.5f;

    // is small enough for a player with weak weapons who never stops shooting
    private const float Thirst = 0.055f;

    private float _left = 4;
    private float _sinceShot;
    private float _drunk;
    private int _round;
    private float _angle;
    private Vector3 _way;

    public StormDragon(Vector3 arena)
        : base("Skyrend", 6400, arena, 23)
    {
        Position = arena + new Vector3(0, 12, -20);
        Rods = [.. new[] { (-15f, -9f), (15f, -9f), (0f, 16f) }.Select(place => arena + new Vector3(place.Item1, 0, place.Item2))];
    }

    public enum Mode
    {
        Fly,
        Aim,
        Dive,
        Drink,
        Fallen
    }

    /// <summary>
    /// Gets the height of the place on a rod where the dragon sits.
    /// </summary>
    public static float RodHeight => 4.2f;

    public Mode State { get; private set; } = Mode.Fly;

    public IReadOnlyList<Vector3> Rods { get; }

    /// <summary>
    /// Gets the rod in use.
    /// </summary>
    public Vector3 Rod { get; private set; }

    /// <summary>
    /// Gets how much of the storm is drunk, from 0 to 1.
    /// </summary>
    public float Charge => State == Mode.Drink ? MathHelper.Clamp(Since / DrinkTime, 0, 1) : 0;

    public override IEnumerable<BoundingBox> Solids => Rods.Select(rod => new BoundingBox(rod - new Vector3(0.7f, 0.2f, 0.7f), rod + new Vector3(0.7f, RodHeight - 0.4f, 0.7f)));

    public override Vector3 Center => Position + new Vector3(0, 1.5f, 0);

    public override float Radius => 2.5f;

    public override float Weakness => State switch { Mode.Fallen => 1.5f, Mode.Drink => 1, _ => 0.5f };

    public override bool IsOpen => State is Mode.Fallen or Mode.Drink;

    public override string Hint => State switch
    {
        Mode.Fallen => "It is down! Give it everything!",
        Mode.Drink => "It drinks the storm. Shoot until it falls!",
        Mode.Aim or Mode.Dive => "It dives! Dash aside!",
        _ => "Dash through the sparks, and wait for its thirst"
    };

    public override float Hurt(float damage)
    {
        var real = base.Hurt(damage);
        _drunk += State == Mode.Drink ? real : 0;
        return real;
    }

    protected override void Act(Mission mission, float elapsed)
    {
        _left -= elapsed;
        _sinceShot += elapsed;
        Since += elapsed;
        IsMoving = State != Mode.Fallen;
        var hero = mission.Hero.Position;
        switch (State)
        {
            case Mode.Fly:
                _angle += 0.55f * elapsed;
                Fly(Arena + new Vector3(MathF.Sin(_angle) * 19, FlightHeight, MathF.Cos(_angle) * 19), 14, elapsed);
                TurnTo(hero, 3, elapsed);
                if (_sinceShot > (Left < 0.5f ? 0.9f : 1.25f))
                {
                    _sinceShot = 0;
                    Fan(mission, Center + (GetForward() * 2), ShotKind.Orb, 3, 0.2f, 13, 9);
                }

                if (_left <= 0)
                {
                    _round++;
                    if (_round % 2 == 1)
                    {
                        Change(Mode.Aim, 1);
                        mission.Tell(EventKind.Roar, Position);
                    }
                    else
                    {
                        Rod = Rods.MaxBy(rod => Vector3.DistanceSquared(rod, hero));
                        _drunk = 0;
                        Change(Mode.Drink, DrinkTime);
                        mission.Tell(EventKind.Shield, Position);
                    }
                }

                break;
            case Mode.Aim:
                TurnTo(hero, 6, elapsed);
                Pitch = MathHelper.Lerp(Pitch, -0.35f, 1 - MathF.Exp(-5 * elapsed));
                if (_left <= 0)
                {
                    var target = hero + new Vector3(0, 0.4f, 0);
                    _way = Vector3.Normalize(target - Position);
                    Change(Mode.Dive, 1.9f);
                }

                break;
            case Mode.Dive:
                Dive(mission, elapsed);
                break;
            case Mode.Drink:
                Pitch = MathHelper.Lerp(Pitch, 0, 1 - MathF.Exp(-5 * elapsed));
                Fly(Rod + new Vector3(0, RodHeight, 0), 22, elapsed);
                TurnTo(hero, 3, elapsed);
                if (_drunk > MaxHealth * Thirst)
                {
                    Change(Mode.Fallen, 5.5f);
                    mission.Tell(EventKind.Crash, Position);
                }
                else if (_left <= 0)
                {
                    Release(mission);
                    Change(Mode.Fly, 3);
                }

                break;
            case Mode.Fallen:
                var floor = new Vector3(Position.X, Arena.Y, Position.Z);
                Position = Vector3.Lerp(Position, floor + ((Arena - floor) * 0.02f), 1 - MathF.Exp(-6 * elapsed));
                Roll = 0.35f;
                if (_left <= 0)
                {
                    Roll = 0;
                    Change(Mode.Fly, 3.5f);
                }

                break;
        }
    }

    private void Dive(Mission mission, float elapsed)
    {
        var speed = Left < 0.5f ? 25 : 21;
        var next = Position + (_way * (speed * elapsed));
        // stays just over the deck, then goes up again on the other side
        if (next.Y < Arena.Y + 0.8f)
        {
            next.Y = Arena.Y + 0.8f;
            _way = Vector3.Normalize(_way with { Y = 0 });
        }

        Position = next;
        Heading = MathF.Atan2(-_way.X, -_way.Z);
        Touch(mission, 2.6f, 16);
        if (_left <= 0 || (Since > 0.4f && GetFlatDistance(Position, Arena) > 27))
        {
            Pitch = 0;
            _angle = MathF.Atan2(Position.X - Arena.X, Position.Z - Arena.Z);
            Change(Mode.Fly, Left < 0.5f ? 2.6f : 3.6f);
        }
    }

    /// <summary>
    /// Sends the storm to all sides, in two circles with holes to run through.
    /// </summary>
    private void Release(Mission mission)
    {
        for (var i = 0; i < 26; i++)
        {
            var angle = i * MathHelper.TwoPi / 26;
            var from = Rod + new Vector3(0, 1, 0);
            if (i % 5 != 4)
            {
                mission.Shots.Add(new Shot(ShotKind.Orb, from, new Vector3(MathF.Sin(angle), 0, MathF.Cos(angle)) * 10.5f, 11) { IsFoe = true, Life = 5 });
            }
        }

        mission.Waves.Add(new Wave(Rod, 9, 40, 10));
        mission.Tell(EventKind.Slam, Rod);
    }

    private void Fly(Vector3 place, float speed, float elapsed)
    {
        var way = place - Position;
        Position += way.Length() < 0.05f ? Vector3.Zero : Vector3.Normalize(way) * MathF.Min(way.Length(), speed * elapsed);
    }

    private void Change(Mode state, float time)
    {
        (State, _left, Since) = (state, time, 0);
    }
}

/// <summary>
/// Hush hides in the dark, where only its eye can be seen, and dives. The light of all the lamps together makes it fall.
/// </summary>
public sealed class NightOwl : Guardian
{
    private readonly Beacon[] _beacons;
    private float _left = 3;
    private int _round;
    private float _angle;
    private float _snuffLeft = 11;
    private Vector3 _way;

    public NightOwl(Vector3 arena)
        : base("Hush", 6600, arena, 23)
    {
        Position = arena + new Vector3(0, 6, -16);
        _beacons = [.. new[] { (-14f, 9f), (14f, 9f), (-12f, -13f), (12f, -13f) }.Select(place => new Beacon(arena + new Vector3(place.Item1, 0, place.Item2)))];
    }

    public enum Mode
    {
        Hide,
        Stare,
        Dive,
        Snuff,
        Dazzled
    }

    public Mode State { get; private set; } = Mode.Hide;

    /// <summary>
    /// Gets how much of the body is seen, from 0 to 1.
    /// </summary>
    public float Sight { get; private set; } = 0.2f;

    public override IReadOnlyList<Target> Parts => _beacons;

    public override Vector3 Center => Position + new Vector3(0, 1.4f, 0);

    public override float Radius => 2.4f;

    public override float Weakness => State == Mode.Dazzled ? 1.6f : 0.3f;

    public override bool CanBeAimed => IsAlive && Sight > 0.5f;

    public override bool IsOpen => State == Mode.Dazzled;

    public override string Hint => State switch
    {
        Mode.Dazzled => "The light blinds it! Shoot!",
        Mode.Stare => "Its eye! Be ready to dash!",
        Mode.Dive => "Dash aside!",
        Mode.Snuff => "It blows out a lamp. Light it again!",
        _ => $"Light the four lamps: {_beacons.Count(beacon => beacon.IsLit)}/4"
    };

    /// <summary>
    /// Hears that a lamp was lit.
    /// </summary>
    public void Answer(Mission mission, Target target)
    {
        if (target is Beacon)
        {
            mission.Tell(EventKind.LampLit, target.Center);
        }
    }

    protected override void Act(Mission mission, float elapsed)
    {
        _left -= elapsed;
        _snuffLeft -= elapsed;
        Since += elapsed;
        IsMoving = State != Mode.Dazzled;
        if (State != Mode.Dazzled && _beacons.All(beacon => beacon.IsLit))
        {
            Change(Mode.Dazzled, 7);
            mission.Tell(EventKind.Crash, Position);
        }

        var hero = mission.Hero.Position;
        var sight = State switch { Mode.Hide => 0.15f, Mode.Stare => 0.45f, _ => 1 };
        Sight = MathHelper.Lerp(Sight, sight, 1 - MathF.Exp(-4 * elapsed));
        switch (State)
        {
            case Mode.Hide:
                _angle += 0.8f * elapsed;
                Fly(Arena + new Vector3(MathF.Sin(_angle) * 18, 5.5f + MathF.Sin(Since * 2), MathF.Cos(_angle) * 18), 13, elapsed);
                TurnTo(hero, 4, elapsed);
                if (_left <= 0)
                {
                    Choose(mission);
                }

                break;
            case Mode.Stare:
                TurnTo(hero, 7, elapsed);
                if (_left <= 0)
                {
                    _way = Vector3.Normalize(hero + new Vector3(0, 0.3f, 0) - Position);
                    Change(Mode.Dive, 1.6f);
                }

                break;
            case Mode.Dive:
                var next = Position + (_way * ((Left < 0.5f ? 25 : 21) * elapsed));
                if (next.Y < Arena.Y + 0.7f)
                {
                    next.Y = Arena.Y + 0.7f;
                    _way = Vector3.Normalize(_way with { Y = 0 });
                }

                Position = next;
                Heading = MathF.Atan2(-_way.X, -_way.Z);
                Touch(mission, 2.4f, 16);
                if (_left <= 0 || (Since > 0.4f && GetFlatDistance(Position, Arena) > 25))
                {
                    _angle = MathF.Atan2(Position.X - Arena.X, Position.Z - Arena.Z);
                    Change(Mode.Hide, Left < 0.5f ? 1.6f : 2.4f);
                }

                break;
            case Mode.Snuff:
                Snuff(mission, elapsed);
                break;
            case Mode.Dazzled:
                Position = Vector3.Lerp(Position, new Vector3(Position.X * 0.98f + (Arena.X * 0.02f), Arena.Y, Position.Z * 0.98f + (Arena.Z * 0.02f)), 1 - MathF.Exp(-5 * elapsed));
                Roll = 0.3f + (0.08f * MathF.Sin(Since * 4));
                if (_left <= 0)
                {
                    Roll = 0;
                    foreach (var beacon in _beacons)
                    {
                        beacon.PutOut();
                    }

                    mission.Tell(EventKind.LampOut, Arena);
                    _snuffLeft = 11;
                    Change(Mode.Hide, 2.5f);
                }

                break;
        }
    }

    private void Choose(Mission mission)
    {
        // gives the player the time to light several lamps before it blows one out
        if (_snuffLeft <= 0 && _beacons.Count(beacon => beacon.IsLit) > 1)
        {
            _snuffLeft = Left < 0.5f ? 10 : 13;
            Change(Mode.Snuff, 4);
            return;
        }

        if (++_round % 3 == 0)
        {
            Fan(mission, Center, ShotKind.Dart, Left < 0.5f ? 9 : 7, 0.17f, 13, 8);
            Change(Mode.Hide, 1.6f);
            return;
        }

        Change(Mode.Stare, 1);
        mission.Tell(EventKind.Roar, Position);
    }

    private void Snuff(Mission mission, float elapsed)
    {
        var beacon = _beacons.Where(beacon => beacon.IsLit).MinBy(beacon => Vector3.DistanceSquared(beacon.Position, Position));
        if (beacon is null || _left <= 0)
        {
            Change(Mode.Hide, 2);
            return;
        }

        TurnTo(beacon.Position, 6, elapsed);
        Fly(beacon.Position + new Vector3(0, 3, 0), 11, elapsed);
        if (GetFlatDistance(Position, beacon.Position) < 1)
        {
            beacon.PutOut();
            mission.Tell(EventKind.LampOut, beacon.Center);
            Change(Mode.Hide, 2);
        }
    }

    private void Fly(Vector3 place, float speed, float elapsed)
    {
        var way = place - Position;
        Position += way.Length() < 0.05f ? Vector3.Zero : Vector3.Normalize(way) * MathF.Min(way.Length(), speed * elapsed);
    }

    private void Change(Mode state, float time)
    {
        (State, _left, Since) = (state, time, 0);
    }

    /// <summary>
    /// A lamp of the arena. It burns when it is hit, and the owl can blow it out.
    /// </summary>
    public sealed class Beacon : Target
    {
        public Beacon(Vector3 place)
            : base(1)
        {
            Position = place;
        }

        public bool IsLit => !IsAlive;

        public override Vector3 Center => Position + new Vector3(0, 1.7f, 0);

        public override float Radius => 1;

        public void PutOut()
        {
            Health = MaxHealth;
        }
    }
}
