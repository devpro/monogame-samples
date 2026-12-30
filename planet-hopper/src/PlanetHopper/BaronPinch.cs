using Microsoft.Xna.Framework;

namespace PlanetHopper;

public enum BaronPinchState
{
    Asleep,
    Waiting,
    Raising,
    Striking,
    Stuck,
    Hurt,
    Calling,
    Flooding,
    Calm
}

/// <summary>
/// Baron Pinch, a crab that keeps the ship for itself. Its claw sticks in the ground after a blow, where the hero can hit it.
/// It then calls the sea over its island, and the hero must climb a rock.
/// </summary>
public sealed class BaronPinch(Vector3 home, Action<AdventureEventKind, Vector3> report)
    : Boss<BaronPinchState>(home, report, BaronPinchState.Asleep, BaronPinchState.Calm)
{
    public const float Radius = 2.6f;
    public const float RaiseTime = 1.1f;

    private const float WakeRange = 13;
    private const float LiftHeight = 4.5f;
    private const float StrikeTime = 0.2f;
    private const float StrikeReach = 1.7f;
    private const float SpinReach = 2.7f;
    private const float CallTime = 3;
    private const float FloodTime = 3;

    // brings the sea a little over the ground
    private const float FloodHeight = 2.8f;

    public override string Name => "Baron Pinch";

    public override string Hint => State is BaronPinchState.Calling or BaronPinchState.Flooding or BaronPinchState.Hurt
        ? "The sea comes: climb a rock" : "Step aside, then spin at the claw when it is stuck";

    /// <summary>
    /// Gets the place of the claw that strikes.
    /// </summary>
    public Vector3 Claw { get; private set; } = home + new Vector3(2.8f, 1, 1.5f);

    public override BoundingBox? Bounds => new(Position - new Vector3(2.2f, 0, 1.8f), Position + new Vector3(2.2f, 3, 1.8f));

    public override float Flood => State switch
    {
        BaronPinchState.Calling => FloodHeight * MathHelper.SmoothStep(0, 1, (Time - CallTime + 1.2f) / 1.2f),
        BaronPinchState.Flooding => FloodHeight * MathHelper.SmoothStep(0, 1, (FloodTime - Time) / 1.2f),
        _ => 0
    };

    public override Vector3? Update(Hero hero, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        Time += elapsed;
        var hurt = false;
        switch (State)
        {
            case BaronPinchState.Asleep:
                if (hero.IsGrounded && Vector3.Distance(hero.Position, Position) < WakeRange)
                {
                    Wake(BaronPinchState.Waiting);
                }

                break;
            case BaronPinchState.Waiting:
                Sidle(hero.Position.X, elapsed);
                MoveClaw(GetRestPlace(), 6, elapsed);
                EnterAfter(0.7f + (Health * 0.25f), BaronPinchState.Raising);
                break;
            case BaronPinchState.Raising:
                // stops over a place before the blow, which leaves the time to step aside
                if (Time < RaiseTime * 0.65f)
                {
                    MoveClaw(GetAim(hero) + new Vector3(0, LiftHeight, 0), 9, elapsed);
                }

                EnterAfter(RaiseTime, BaronPinchState.Striking);
                break;
            case BaronPinchState.Striking:
                Claw = Claw with { Y = Home.Y + (LiftHeight * MathF.Max(0, 1 - (Time / StrikeTime))) };
                if (EnterAfter(StrikeTime, BaronPinchState.Stuck))
                {
                    Claw = Claw with { Y = Home.Y };
                    Report(AdventureEventKind.Stomp, Claw);
                    hurt = Vector2.Distance(Flat(hero.Position), Flat(Claw)) < StrikeReach && hero.Position.Y < Home.Y + 1.2f;
                }

                break;
            case BaronPinchState.Stuck:
                if (hero.IsSpinning && Vector2.Distance(Flat(hero.Position), Flat(Claw)) < SpinReach && hero.Position.Y < Home.Y + 2)
                {
                    LoseHealth(Claw + Vector3.Up, BaronPinchState.Hurt);
                    break;
                }

                EnterAfter(2.4f, BaronPinchState.Waiting);
                break;
            case BaronPinchState.Hurt:
                MoveClaw(GetRestPlace(), 4, elapsed);
                if (EnterAfter(1, BaronPinchState.Calling))
                {
                    Report(AdventureEventKind.FloodCalled, Position);
                }

                break;
            case BaronPinchState.Calling:
                EnterAfter(CallTime, BaronPinchState.Flooding);
                break;
            case BaronPinchState.Flooding:
                EnterAfter(FloodTime, BaronPinchState.Waiting);
                break;
            case BaronPinchState.Calm:
                // steps away from the ship
                Sidle(Home.X - 7, elapsed);
                MoveClaw(GetRestPlace(), 4, elapsed);
                break;
        }

        KeepOut(hero, solids, Radius, 3);
        return hurt ? Claw : null;
    }

    private Vector3 GetRestPlace()
    {
        return Position + new Vector3(2.8f, 1, 1.5f);
    }

    private Vector3 GetAim(Hero hero)
    {
        return new Vector3(
            MathHelper.Clamp(hero.Position.X, Home.X - 13, Home.X + 13), Home.Y, MathHelper.Clamp(hero.Position.Z, Home.Z - 6, Home.Z + 12.5f));
    }

    private void Sidle(float x, float elapsed)
    {
        var target = MathHelper.Clamp(x, Home.X - 7, Home.X + 7);
        var step = 3 * elapsed;
        Position += new Vector3(MathHelper.Clamp(target - Position.X, -step, step), 0, 0);
    }

    private void MoveClaw(Vector3 target, float speed, float elapsed)
    {
        Claw = Vector3.Lerp(Claw, target, 1 - MathF.Exp(-speed * elapsed));
    }
}
