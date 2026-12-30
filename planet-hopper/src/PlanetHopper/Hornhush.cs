using Microsoft.Xna.Framework;

namespace PlanetHopper;

public enum HornhushState
{
    Asleep,
    Walking,
    Aiming,
    Charging,
    Resting,
    Dazed,
    Hurt,
    Calm
}

/// <summary>
/// A pillar of moon crystal, which breaks and grows again.
/// </summary>
public sealed class Crystal(Vector3 foot)
{
    public const float HalfWidth = 0.8f;
    public const float Height = 3.4f;

    private const float GrowTime = 9;

    private float _time = GrowTime;

    public Vector3 Foot { get; } = foot;

    public bool IsWhole => _time >= GrowTime;

    /// <summary>
    /// Gets how much of the crystal is there, from 0 to 1.
    /// </summary>
    public float Growth => MathHelper.Clamp(_time / GrowTime, 0, 1);

    public BoundingBox Bounds => new(Foot - new Vector3(HalfWidth, 0, HalfWidth), Foot + new Vector3(HalfWidth, Height, HalfWidth));

    public void Break()
    {
        _time = 0;
    }

    public void Update(float elapsed)
    {
        _time = MathF.Min(GrowTime, _time + elapsed);
    }
}

/// <summary>
/// The Hornhush, a deaf and stubborn beetle, which runs straight ahead with its horn down.
/// A hero that stands behind a crystal makes it hit its head, and only then its belly is soft.
/// </summary>
public sealed class Hornhush : Boss<HornhushState>
{
    public const float Radius = 1.7f;
    public const float Height = 2;
    public const float AimTime = 1.1f;

    private const float WakeRange = 11;
    private const float ChargeSpeed = 14;
    private const float SpinReach = 3.4f;

    private static readonly Vector3 s_bed = new(-12, 0, 0);

    private readonly Crystal[] _crystals;
    private Vector3 _way;

    public Hornhush(Vector3 home, Action<AdventureEventKind, Vector3> report)
        : base(home, report, HornhushState.Asleep, HornhushState.Calm)
    {
        _crystals = [.. new Vector3[] { new(-8, 0, 4.5f), new(8, 0, 4.5f), new(-8, 0, -4), new(8, 0, -4) }.Select(place => new Crystal(home + place))];
    }

    public override string Name => "Hornhush";

    public override string Hint => "Hide behind a crystal, then spin when it is dizzy";

    public IReadOnlyList<Crystal> Crystals => _crystals;

    public override IReadOnlyList<BoundingBox> Solids => [.. _crystals.Where(crystal => crystal.IsWhole).Select(crystal => crystal.Bounds)];

    public override Vector3? Update(Hero hero, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        Time += elapsed;
        foreach (var crystal in _crystals)
        {
            // does not grow into someone who stands there
            if (Vector2.Distance(Flat(crystal.Foot), Flat(hero.Position)) > 1.6f && Vector2.Distance(Flat(crystal.Foot), Flat(Position)) > 3)
            {
                crystal.Update(elapsed);
            }
        }

        switch (State)
        {
            case HornhushState.Asleep:
                if (hero.IsGrounded && Vector3.Distance(hero.Position, Position) < WakeRange)
                {
                    Wake(HornhushState.Walking);
                }

                break;
            case HornhushState.Walking:
                Face(hero.Position, 4, elapsed);
                if (!Step(Ahead * 2 * elapsed))
                {
                    // goes around the ship, which would part it from the hero for ever
                    Step(new Vector3(0, 0, 3 * elapsed));
                }

                EnterAfter(0.9f + (Health * 0.3f), HornhushState.Aiming);
                break;
            case HornhushState.Aiming:
                Face(hero.Position, 8, elapsed);
                if (EnterAfter(AimTime, HornhushState.Charging))
                {
                    _way = Ahead;
                    Report(AdventureEventKind.Charge, Position);
                }

                break;
            case HornhushState.Charging:
                Charge(elapsed);
                break;
            case HornhushState.Resting:
                EnterAfter(1, HornhushState.Walking);
                break;
            case HornhushState.Dazed:
                EnterAfter(3.4f, HornhushState.Walking);
                break;
            case HornhushState.Hurt:
                EnterAfter(1.6f, HornhushState.Walking);
                break;
            case HornhushState.Calm when Vector3.Distance(Position, Home + s_bed) > 0.5f:
                // leaves the way to the ship free
                Face(Home + s_bed, 4, elapsed);
                Step(Vector3.Normalize(Home + s_bed - Position) * 3 * elapsed);
                break;
        }

        return Touch(hero, solids) ? Position : null;
    }

    private void Charge(float elapsed)
    {
        var next = Position + (_way * ChargeSpeed * elapsed);
        var hit = _crystals.FirstOrDefault(crystal => crystal.IsWhole && Vector2.Distance(Flat(crystal.Foot), Flat(next)) < Radius + Crystal.HalfWidth);
        if (hit is not null)
        {
            hit.Break();
            Enter(HornhushState.Dazed);
            Report(AdventureEventKind.CrystalBroken, hit.Foot + new Vector3(0, 1.5f, 0));
        }
        else if (!Step(_way * ChargeSpeed * elapsed))
        {
            Enter(HornhushState.Resting);
        }
    }

    /// <summary>
    /// Moves on the ground, and tells if nothing stops it: the edge or the ship.
    /// </summary>
    private bool Step(Vector3 move)
    {
        var next = Position + move;
        var place = next - Home;
        var isAtShip = MathF.Abs(place.X) < 5 && place.Z < -3.8f;
        if (MathF.Abs(place.X) > 15 || place.Z > 8.5f || place.Z < -8.5f || isAtShip)
        {
            return false;
        }

        Position = next;
        return true;
    }

    /// <summary>
    /// Makes the hero and the beetle meet. Tells if the hero is hurt.
    /// </summary>
    private bool Touch(Hero hero, IReadOnlyList<BoundingBox> solids)
    {
        var distance = Vector2.Distance(Flat(hero.Position), Flat(Position));
        var isOn = distance < Radius + Hero.HalfWidth && hero.Position.Y < Position.Y + Height && hero.Velocity.Y < 0 && hero.Position.Y > Position.Y + 0.9f;
        if (State == HornhushState.Dazed && (isOn || (hero.IsSpinning && distance < SpinReach && hero.Position.Y < Position.Y + Height)))
        {
            LoseHealth(Position + new Vector3(0, Height, 0), HornhushState.Hurt);
            var away = distance > 0.01f ? Flat(hero.Position - Position) / distance : Vector2.UnitY;
            hero.Push(new Vector3(away.X * 5, 6, away.Y * 5));
            return false;
        }

        if (isOn)
        {
            // slides off the hard back without harm
            hero.Bounce(9);
            return false;
        }

        return KeepOut(hero, solids, Radius, Height) && State is HornhushState.Charging or HornhushState.Walking && distance < Radius + Hero.HalfWidth
            && hero.Position.Y < Position.Y + Height;
    }
}
