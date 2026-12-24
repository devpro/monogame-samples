using Microsoft.Xna.Framework;

namespace StardustSalvage;

public enum FoeKind
{
    Grunt,
    Beetle,
    Drone,
    Brute,
    Target
}

public sealed record FoeSpec(float Health, float Radius, float Middle, float Speed, float Reach, float Damage, float WindUp, float Pause, int Cogs)
{
    private static readonly FoeSpec[] s_all =
    [
        new(42, 0.65f, 0.8f, 4.2f, 15, 7, 0.55f, 2.1f, 14),
        new(26, 0.65f, 0.6f, 9.5f, 3.2f, 8, 0.42f, 1.5f, 9),
        new(30, 0.7f, 0.45f, 5.5f, 16, 6, 0.6f, 2.4f, 12),
        new(170, 1.15f, 1.3f, 5.6f, 3.4f, 16, 0.75f, 1.6f, 55),
        new(18, 0.7f, 0.45f, 0, 0, 0, 1, 1, 5)
    ];

    public static FoeSpec Get(FoeKind kind)
    {
        return s_all[(int)kind];
    }
}

/// <summary>
/// An enemy of a world. Soldiers and drones shoot from far, beetles and brutes come near.
/// </summary>
public sealed class Foe : Target
{
    private const float WakeDistance = 21;
    private const float HoverHeight = 2.4f;

    private readonly Vector3 _home;
    private readonly float _side;
    private float _pause;
    private float _fall;
    private Vector3 _push;

    public Foe(Spawn spawn, float strength, Random random)
        : base(FoeSpec.Get(spawn.Kind).Health * strength)
    {
        (Kind, Group, Position, _home) = (spawn.Kind, spawn.Group, spawn.Place, spawn.Place);
        if (Kind == FoeKind.Drone)
        {
            Position += new Vector3(0, HoverHeight, 0);
        }

        Heading = MathHelper.Pi + ((random.NextSingle() - 0.5f) * 1.5f);
        _side = random.Next(2) == 0 ? 1 : -1;
        // spreads the first attacks of a group
        _pause = 0.6f + (random.NextSingle() * 1.6f);
        Phase = random.NextSingle() * 10;
    }

    public FoeKind Kind { get; }

    public FoeSpec Spec => FoeSpec.Get(Kind);

    public string Group { get; }

    /// <summary>
    /// Gets a number that keeps the bodies of a group from moving together.
    /// </summary>
    public float Phase { get; }

    public bool IsAwake { get; private set; }

    /// <summary>
    /// Gets the time that is left before the blow or the shot, or zero.
    /// </summary>
    public float WindUp { get; private set; }

    /// <summary>
    /// Gets the time since the last blow or shot.
    /// </summary>
    public float SinceAttack { get; private set; } = 9;

    /// <summary>
    /// Gets the time since the defeat.
    /// </summary>
    public float DownTime { get; private set; }

    public bool IsMoving { get; private set; }

    public override Vector3 Center => Position + new Vector3(0, Spec.Middle, 0);

    public override float Radius => Spec.Radius;

    // lets a dancer take more, which makes the music worth its price
    public override float Weakness => DanceLeft > 0 ? 1.25f : 1;

    public override float Hurt(float damage)
    {
        IsAwake = true;
        return base.Hurt(damage);
    }

    public void Push(Vector3 speed)
    {
        // moves the heavy ones less
        _push += speed * (Kind == FoeKind.Brute ? 0.3f : 1);
    }

    /// <summary>
    /// Goes back to the place where it was, after a defeat of the hero.
    /// </summary>
    public void Calm()
    {
        (IsAwake, WindUp, DanceLeft, Position) = (false, 0, 0, Kind == FoeKind.Drone ? _home + new Vector3(0, HoverHeight, 0) : _home);
    }

    public void Update(Mission mission, float elapsed)
    {
        SinceHit += elapsed;
        SinceAttack += elapsed;
        IsMoving = false;
        if (!IsAlive)
        {
            DownTime += elapsed;
            return;
        }

        if (Kind == FoeKind.Target)
        {
            Position = _home + new Vector3(MathF.Sin(mission.Time + Phase) * 1.2f, 0, 0);
            return;
        }

        var hero = mission.Hero;
        var way = hero.Position - Position;
        var distance = new Vector2(way.X, way.Z).Length();
        if (!IsAwake)
        {
            if (distance > WakeDistance || MathF.Abs(way.Y) > 9 || !mission.Zone.IsClear(Center + Vector3.Up, hero.Center))
            {
                return;
            }

            IsAwake = true;
            mission.WakeGroup(this);
        }

        Slide(mission.Zone, elapsed);
        if (DanceLeft > 0)
        {
            (DanceLeft, WindUp) = (DanceLeft - elapsed, 0);
            Fall(mission.Zone, elapsed);
            return;
        }

        TurnTo(hero.Position, WindUp > 0 && Kind == FoeKind.Brute ? 1.6f : 7, elapsed);
        _pause -= elapsed;
        if (WindUp > 0)
        {
            WindUp -= elapsed;
            if (WindUp <= 0)
            {
                Attack(mission, distance);
            }
        }
        else if (_pause <= 0 && distance < Spec.Reach && mission.MayAttack(this) && mission.Zone.IsClear(Center, hero.Center))
        {
            WindUp = Spec.WindUp;
        }
        else
        {
            Walk(mission, distance, elapsed);
        }

        Fall(mission.Zone, elapsed);
    }

    private void Attack(Mission mission, float distance)
    {
        (WindUp, SinceAttack) = (0, 0);
        _pause = Spec.Pause * (0.8f + (0.5f * mission.Random.NextSingle()));
        var forward = GetForward();
        switch (Kind)
        {
            case FoeKind.Grunt:
            case FoeKind.Drone:
                // aims at the place of the hero now, so that a run aside is the answer
                var from = Center + (forward * 0.7f);
                var way = Vector3.Normalize(mission.Hero.Center - from);
                mission.Shots.Add(new Shot(ShotKind.Dart, from, way * (Kind == FoeKind.Grunt ? 15 : 13), Spec.Damage) { IsFoe = true });
                mission.Tell(EventKind.FoeShot, from);
                break;
            default:
                // jumps at the hero, and hits only what is near its front
                _push += forward * (Kind == FoeKind.Beetle ? 7 : 5);
                mission.Tell(EventKind.Bite, Center);
                var isInFront = distance < 1 || Vector3.Dot(Vector3.Normalize(mission.Hero.Position - Position), forward) > 0.3f;
                if (distance < Spec.Reach && isInFront && MathF.Abs(mission.Hero.Position.Y - Position.Y) < (Kind == FoeKind.Brute ? 2 : 1.3f))
                {
                    mission.HurtHero(Spec.Damage, Position);
                }

                break;
        }
    }

    private void Walk(Mission mission, float distance, float elapsed)
    {
        var way = mission.Hero.Position - Position;
        way.Y = 0;
        way = distance > 0.01f ? way / distance : Vector3.Forward;
        var side = new Vector3(-way.Z, 0, way.X) * _side;
        var wish = Kind switch
        {
            FoeKind.Grunt or FoeKind.Drone => distance > 11 ? way : distance < 6 ? -way : side * 0.6f,
            // waits around the hero for its turn
            _ => distance > Spec.Reach * 0.7f ? way + (side * (_pause > 0.4f ? 0.7f : 0)) : side * 0.5f
        };
        foreach (var other in mission.Foes)
        {
            var apart = Position - other.Position;
            if (other != this && other.IsAlive && apart.LengthSquared() is > 0.001f and < 3.2f)
            {
                wish += Vector3.Normalize(new Vector3(apart.X, 0, apart.Z)) * 0.8f;
            }
        }

        Step(mission.Zone, wish * (Spec.Speed * elapsed));
        IsMoving = wish.LengthSquared() > 0.1f;
        if (Kind == FoeKind.Drone)
        {
            var height = mission.Hero.Position.Y + HoverHeight + (MathF.Sin((mission.Time * 1.7f) + Phase) * 0.4f);
            Position = Position with { Y = MathHelper.Lerp(Position.Y, height, 1 - MathF.Exp(-2 * elapsed)) };
        }
    }

    private void Slide(Zone zone, float elapsed)
    {
        Step(zone, _push * elapsed);
        _push *= MathF.Exp(-6 * elapsed);
    }

    private void Step(Zone zone, Vector3 move)
    {
        Try(zone, new Vector3(move.X, 0, 0));
        Try(zone, new Vector3(0, 0, move.Z));
    }

    private void Try(Zone zone, Vector3 move)
    {
        var next = Position + move;
        if (move == Vector3.Zero || zone.IsInside(next + new Vector3(0, Spec.Middle, 0) + (Vector3.Normalize(move) * (Radius * 0.7f))))
        {
            return;
        }

        // stays on its deck, because an enemy that falls is no fun for anybody
        var floor = zone.GetFloor(next + (Vector3.Normalize(move) * Radius));
        if (Kind != FoeKind.Drone && (floor < Position.Y - 1.4f || floor < zone.WaterLevel - 0.3f))
        {
            return;
        }

        Position = next;
    }

    private void Fall(Zone zone, float elapsed)
    {
        if (Kind == FoeKind.Drone)
        {
            return;
        }

        var floor = zone.GetFloor(Position);
        _fall = Position.Y > floor + 0.05f ? _fall + (30 * elapsed) : 0;
        Position = Position with { Y = MathF.Max(floor, Position.Y - (_fall * elapsed)) };
    }
}
