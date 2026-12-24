using Microsoft.Xna.Framework;

namespace StardustSalvage;

/// <summary>
/// Boingo jumps very high on a moon where nothing is heavy. Each landing makes a wave, and too many jumps leave it without breath.
/// </summary>
public sealed class MoonFrog : Guardian
{
    private const float HopTime = 1.25f;
    private const float LongestHop = 14;

    private float _left = 2;
    private int _hops = 3;
    private int _croaks;
    private Vector3 _from;
    private Vector3 _to;

    public MoonFrog(Vector3 arena)
        : base("Boingo", 3100, arena, 20)
    {
        Position = arena + new Vector3(0, 0, -13);
    }

    public enum Mode
    {
        Sit,
        Hop,
        Croak,
        Breathless
    }

    public Mode State { get; private set; } = Mode.Sit;

    public override Vector3 Center => Position + new Vector3(0, 2, 0);

    public override float Radius => 2.4f;

    public override float Weakness => IsOpen ? 1.5f : 0.45f;

    public override bool IsOpen => State == Mode.Breathless;

    public override string Hint => State switch
    {
        Mode.Breathless => "It is out of breath! Shoot!",
        Mode.Hop => "Jump over the wave when it lands!",
        Mode.Croak => "Dash through the bubbles!",
        _ => "Let it jump until it is tired"
    };

    protected override void Act(Mission mission, float elapsed)
    {
        _left -= elapsed;
        Since += elapsed;
        IsMoving = false;
        var hero = mission.Hero.Position;
        switch (State)
        {
            case Mode.Sit:
                TurnTo(hero, 4, elapsed);
                if (_left <= 0)
                {
                    (_from, _to) = (Position, GetLanding(hero));
                    Change(Mode.Hop, HopTime);
                    mission.Tell(EventKind.Spring, Position);
                }

                break;
            case Mode.Hop:
                Fly(mission);
                break;
            case Mode.Croak:
                TurnTo(hero, 3, elapsed);
                if (_left <= 0)
                {
                    Fan(mission, Center + (GetForward() * 2.4f), ShotKind.Orb, Left < 0.5f ? 7 : 5, 0.24f, 10, 8);
                    Change(--_croaks > 0 ? Mode.Croak : Mode.Breathless, _croaks > 0 ? 0.8f : 4.8f);
                }

                break;
            case Mode.Breathless:
                if (_left <= 0)
                {
                    _hops = Left < 0.5f ? 5 : 3;
                    Change(Mode.Sit, 0.8f);
                }

                break;
        }
    }

    private void Fly(Mission mission)
    {
        var amount = MathHelper.Clamp(Since / HopTime, 0, 1);
        Position = Vector3.Lerp(_from, _to, amount) + new Vector3(0, 9 * 4 * amount * (1 - amount), 0);
        Pitch = 0.45f - (0.9f * amount);
        if (amount < 1)
        {
            return;
        }

        Pitch = 0;
        Go(mission, Vector3.Zero);
        Touch(mission, 3.2f, 14);
        mission.Waves.Add(new Wave(Position, 10, 22, 11));
        mission.Tell(EventKind.Slam, Position);
        if (--_hops > 0)
        {
            Change(Mode.Sit, Left < 0.5f ? 0.4f : 0.65f);
            return;
        }

        _croaks = 2;
        Change(Mode.Croak, 0.9f);
    }

    private Vector3 GetLanding(Vector3 hero)
    {
        var way = (hero - Position) with { Y = 0 };
        var place = Position + (way.Length() > LongestHop ? Vector3.Normalize(way) * LongestHop : way);
        var away = (place - Arena) with { Y = 0 };
        place = away.Length() > Ring ? Arena + (Vector3.Normalize(away) * Ring) : place;
        return place with { Y = Arena.Y };
    }

    private void Change(Mode state, float time)
    {
        (State, _left, Since) = (state, time, 0);
    }
}

/// <summary>
/// Madame Trumpo runs through her circus. She cannot pass a podium without climbing on it to bow, and this is the moment to shoot.
/// </summary>
public sealed class CircusElephant : Guardian
{
    public const float PodiumHeight = 1.1f;
    public const float PodiumHalf = 1.7f;
    private const float PodiumReach = 2.9f;

    private float _left = 4;
    private float _sinceSpray;
    private int _charges;
    private Vector3 _way;
    private Vector3? _last;

    public CircusElephant(Vector3 arena)
        : base("Madame Trumpo", 4700, arena, 21)
    {
        Position = arena + new Vector3(0, 0, -15);
        Podiums = [.. new[] { (-11f, -7f), (11f, -7f), (0f, 11f) }.Select(place => arena + new Vector3(place.Item1, 0, place.Item2))];
    }

    public enum Mode
    {
        March,
        Aim,
        Charge,
        Bow,
        Tired
    }

    public Mode State { get; private set; } = Mode.March;

    public IReadOnlyList<Vector3> Podiums { get; }

    public override IEnumerable<BoundingBox> Solids =>
        Podiums.Select(place => new BoundingBox(place - new Vector3(PodiumHalf, 0.5f, PodiumHalf), place + new Vector3(PodiumHalf, PodiumHeight, PodiumHalf)));

    public override Vector3 Center => Position + new Vector3(0, 2.3f, 0);

    public override float Radius => 2.6f;

    public override float Weakness => IsOpen ? 1.5f : 0.4f;

    public override bool IsOpen => State is Mode.Bow or Mode.Tired;

    public override string Hint => State switch
    {
        Mode.Bow => "She bows to the public. Shoot!",
        Mode.Tired => "She needs a pause. Shoot!",
        Mode.Aim or Mode.Charge => "Stand behind a podium, or dash aside!",
        _ => "Run from the water"
    };

    protected override void Act(Mission mission, float elapsed)
    {
        _left -= elapsed;
        Since += elapsed;
        IsMoving = false;
        var hero = mission.Hero.Position;
        switch (State)
        {
            case Mode.March:
                TurnTo(hero, 1.6f, elapsed);
                Go(mission, GetForward() * (3.2f * elapsed));
                LeavePodiums(mission);
                Touch(mission, 2.8f, 12);
                _sinceSpray += elapsed;
                if (_sinceSpray > (Left < 0.5f ? 0.8f : 1.15f))
                {
                    _sinceSpray = 0;
                    Spray(mission, hero);
                }

                if (_left <= 0)
                {
                    _charges = Left < 0.5f ? 4 : 3;
                    Change(Mode.Aim, 1.1f);
                    mission.Tell(EventKind.Roar, Position);
                }

                break;
            case Mode.Aim:
                TurnTo(hero, 5, elapsed);
                if (_left <= 0)
                {
                    _way = Vector3.Normalize((hero - Position) with { Y = 0 } + new Vector3(0.001f, 0, 0));
                    Change(Mode.Charge, 3);
                }

                break;
            case Mode.Charge:
                Charge(mission, elapsed);
                break;
            case Mode.Bow:
                Roll = 0.07f * MathF.Sin(Since * 3);
                Pitch = 0.3f * MathF.Min(1, Since * 3);
                if (_left <= 0)
                {
                    (Pitch, Roll) = (0, 0);
                    Go(mission, Vector3.Zero);
                    Change(Mode.March, 4);
                }

                break;
            case Mode.Tired:
                if (_left <= 0)
                {
                    Change(Mode.March, 4);
                }

                break;
        }
    }

    private void Charge(Mission mission, float elapsed)
    {
        Heading = MathF.Atan2(-_way.X, -_way.Z);
        var isOut = Go(mission, _way * ((Left < 0.5f ? 22 : 19) * elapsed));
        Touch(mission, 2.9f, 16);
        foreach (var podium in Podiums)
        {
            // needs another podium each time, so that the hero has to move
            if (podium != _last && GetFlatDistance(podium, Position) < PodiumReach)
            {
                _last = podium;
                Position = podium + new Vector3(0, PodiumHeight, 0);
                mission.Tell(EventKind.Crash, Center);
                Change(Mode.Bow, 5.2f);
                return;
            }
        }

        if (isOut || _left <= 0)
        {
            mission.Waves.Add(new Wave(Position, 11, 14, 11));
            mission.Tell(EventKind.Slam, Position);
            Change(--_charges > 0 ? Mode.Aim : Mode.Tired, _charges > 0 ? 0.8f : 3.4f);
        }
    }

    private void LeavePodiums(Mission mission)
    {
        foreach (var podium in Podiums)
        {
            var away = (Position - podium) with { Y = 0 };
            if (away.Length() < 3.6f && away.LengthSquared() > 0.001f)
            {
                Position = podium + (Vector3.Normalize(away) * 3.6f);
                Go(mission, Vector3.Zero);
            }
        }
    }

    private void Spray(Mission mission, Vector3 hero)
    {
        const float weight = 20;
        const float time = 1.1f;
        var from = Position + new Vector3(0, 4, 0) + (GetForward() * 2);
        for (var i = 0; i < 2; i++)
        {
            // sends one where the hero is, and one where he runs
            var place = hero + (new Vector3(mission.Hero.Velocity.X, 0, mission.Hero.Velocity.Z) * (0.75f * i));
            mission.Shots.Add(new Shot(ShotKind.Orb, from, ((place - from) / time) + new Vector3(0, weight * time / 2, 0), 9) { IsFoe = true, Weight = weight, Blast = 1.6f });
        }

        mission.Tell(EventKind.FoeShot, from);
    }

    private void Change(Mode state, float time)
    {
        (State, _left, Since, _sinceSpray) = (state, time, 0, 0);
    }
}

/// <summary>
/// Cindertail swims in the lava around the crater, where shots do little. It jumps on the rock to bite, and has to cool there for a while.
/// </summary>
public sealed class LavaSalamander : Guardian
{
    private const float SwimRing = 30;
    private const float LeapTime = 1.05f;

    private float _left = 5;
    private float _sinceShot;
    private float _angle = MathHelper.Pi;
    private float _side = 1;
    private int _leaps = 1;
    private Vector3 _from;
    private Vector3 _to;

    public LavaSalamander(Vector3 arena)
        : base("Cindertail", 6600, arena, 19)
    {
        Position = (arena + new Vector3(0, 0, -SwimRing)) with { Y = 0 };
    }

    public enum Mode
    {
        Swim,
        Rise,
        Leap,
        Cool,
        Return
    }

    public Mode State { get; private set; } = Mode.Swim;

    public override Vector3 Center => Position + new Vector3(0, State == Mode.Swim ? 2.3f : 1.5f, 0);

    public override float Radius => 2.3f;

    public override float Weakness => IsOpen ? 1.5f : 0.4f;

    public override bool IsOpen => State == Mode.Cool;

    public override string Hint => State switch
    {
        Mode.Cool => "It cools on the rock. Shoot!",
        Mode.Rise or Mode.Leap => "It jumps! Run, then jump over the wave!",
        _ => "Dash through the fire, and wait until it leaves the lava"
    };

    protected override void Act(Mission mission, float elapsed)
    {
        _left -= elapsed;
        Since += elapsed;
        IsMoving = false;
        var hero = mission.Hero.Position;
        switch (State)
        {
            case Mode.Swim:
                Swim(mission, elapsed);
                break;
            case Mode.Rise:
                TurnTo(hero, 6, elapsed);
                if (_left <= 0)
                {
                    var away = (hero - Arena) with { Y = 0 };
                    away = away.Length() > Ring - 4 ? Vector3.Normalize(away) * (Ring - 4) : away;
                    Leap(Mode.Leap, Arena + away);
                    mission.Tell(EventKind.Roar, Position);
                }

                break;
            case Mode.Leap:
                if (Fly())
                {
                    Go(mission, Vector3.Zero);
                    Touch(mission, 3.4f, 17);
                    mission.Waves.Add(new Wave(Position, 12, 24, 13));
                    mission.Tell(EventKind.Slam, Position);
                    Change(--_leaps > 0 ? Mode.Rise : Mode.Cool, _leaps > 0 ? 0.75f : 5.4f);
                }

                break;
            case Mode.Cool:
                if (_left <= 0)
                {
                    var way = (Position - Arena) with { Y = 0 };
                    way = way.LengthSquared() < 1 ? Vector3.Backward : Vector3.Normalize(way);
                    _angle = MathF.Atan2(way.X, way.Z);
                    Leap(Mode.Return, GetSwimPlace(mission));
                }

                break;
            case Mode.Return:
                if (Fly())
                {
                    _side = -_side;
                    _leaps = Left < 0.5f ? 2 : 1;
                    mission.Tell(EventKind.Splash, Position);
                    Change(Mode.Swim, Left < 0.5f ? 4 : 5);
                }

                break;
        }
    }

    private void Swim(Mission mission, float elapsed)
    {
        IsMoving = true;
        _angle += _side * 11 / SwimRing * elapsed;
        var before = Position;
        Position = GetSwimPlace(mission);
        var way = Position - before;
        Heading = way.LengthSquared() > 0.00001f ? MathF.Atan2(-way.X, -way.Z) : Heading;
        _sinceShot += elapsed;
        if (_sinceShot > (Left < 0.5f ? 1 : 1.35f))
        {
            _sinceShot = 0;
            Fan(mission, Center, ShotKind.Orb, Left < 0.5f ? 5 : 3, 0.2f, 14, 9);
        }

        if (_left <= 0)
        {
            Change(Mode.Rise, 0.9f);
        }
    }

    private Vector3 GetSwimPlace(Mission mission)
    {
        return new Vector3(Arena.X + (MathF.Sin(_angle) * SwimRing), mission.Zone.WaterLevel - 0.5f, Arena.Z + (MathF.Cos(_angle) * SwimRing));
    }

    private void Leap(Mode state, Vector3 place)
    {
        (_from, _to) = (Position, place);
        var way = place - Position;
        Heading = MathF.Atan2(-way.X, -way.Z);
        Change(state, LeapTime);
    }

    private bool Fly()
    {
        var amount = MathHelper.Clamp(Since / LeapTime, 0, 1);
        Position = Vector3.Lerp(_from, _to, amount) + new Vector3(0, 6 * 4 * amount * (1 - amount), 0);
        Pitch = amount < 1 ? 0.6f - (1.2f * amount) : 0;
        return amount >= 1;
    }

    private void Change(Mode state, float time)
    {
        (State, _left, Since, _sinceShot) = (state, time, 0, 0);
    }
}
