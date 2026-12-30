using Microsoft.Xna.Framework;

namespace PlanetHopper;

public enum OldRimeState
{
    Asleep,
    Waiting,
    Lifting,
    Pounding,
    Hurt,
    Calm
}

/// <summary>
/// A ball that the giant throws. A ball of snow flies back when the hero spins, and a ball of ice does not.
/// </summary>
public sealed class GiantBall(Vector3 position, Vector3 velocity, bool isIce)
{
    public Vector3 Position { get; set; } = position;

    public Vector3 Velocity { get; set; } = velocity;

    public bool IsIce { get; } = isIce;

    /// <summary>
    /// Gets or sets whether the ball flies back to the giant.
    /// </summary>
    public bool IsBack { get; set; }

    /// <summary>
    /// Gets or sets how often the giant has hit it back.
    /// </summary>
    public int Returns { get; set; }

    public float Life { get; set; } = 4;
}

/// <summary>
/// Old Rime, a giant that sits behind the ice and throws snowballs. The hero sends them back, and the giant learns to return them.
/// </summary>
public sealed class OldRime(Vector3 home, Action<AdventureEventKind, Vector3> report)
    : Boss<OldRimeState>(home, report, OldRimeState.Asleep, OldRimeState.Calm)
{
    public const float LiftTime = 1;

    private const float WakeRange = 24;
    private const float SpinReach = 2.6f;

    private readonly List<GiantBall> _balls = [];
    private int _turn;

    // is the height of the ground of the hero over the seat of the giant
    private readonly float _floor = home.Y + 2;

    public override string Name => "Old Rime";

    public override string Hint => "Spin to send the white snowballs back. The blue ice only wants to be avoided";

    public IReadOnlyList<GiantBall> Balls => _balls;

    /// <summary>
    /// Gets whether the ball in the hand is made of ice, which the player sees before the throw.
    /// </summary>
    public bool HoldsIce => _turn % 4 == 3;

    public Vector3 Chest => Position + new Vector3(0, 4, 0.5f);

    public Vector3 Hand => Position + new Vector3(2.6f, 6, 1.5f);

    public override Vector3? Update(Hero hero, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        Time += elapsed;
        switch (State)
        {
            case OldRimeState.Asleep:
                if (hero.IsGrounded && hero.Position.Y > _floor - 0.2f && Vector3.Distance(hero.Position, Position) < WakeRange)
                {
                    Wake(OldRimeState.Waiting);
                }

                break;
            case OldRimeState.Waiting:
                // waits for the ball that is still in play
                if (_balls.Count == 0)
                {
                    EnterAfter(0.8f, _turn % 4 == 1 ? OldRimeState.Pounding : OldRimeState.Lifting);
                }

                break;
            case OldRimeState.Lifting:
                if (Time >= LiftTime)
                {
                    Throw(hero);
                }

                break;
            case OldRimeState.Pounding:
                if (EnterAfter(LiftTime, OldRimeState.Waiting))
                {
                    _turn++;
                    var front = new Vector3(Position.X, _floor, Position.Z + 7);
                    AddWave(front);
                    Report(AdventureEventKind.Stomp, front);
                }

                break;
            case OldRimeState.Hurt:
                EnterAfter(1.8f, OldRimeState.Waiting);
                break;
        }

        var isHurt = MoveWaves(hero, elapsed);
        return MoveBalls(hero, elapsed) ?? (isHurt ? Position : null);
    }

    private static Vector3 GetChest(Hero hero)
    {
        return hero.Position + new Vector3(0, 0.8f, 0);
    }

    private void Throw(Hero hero)
    {
        var speed = 10 + ((MaxHealth - Health) * 1.5f);
        _balls.Add(new GiantBall(Hand, Vector3.Normalize(GetChest(hero) - Hand) * speed, HoldsIce));
        Report(AdventureEventKind.Throw, Hand);
        _turn++;
        Enter(OldRimeState.Waiting);
    }

    private Vector3? MoveBalls(Hero hero, float elapsed)
    {
        Vector3? hurt = null;
        foreach (var ball in _balls.ToList())
        {
            ball.Position += ball.Velocity * elapsed;
            ball.Life -= elapsed;
            var distance = Vector3.Distance(ball.Position, GetChest(hero));
            if (ball.IsBack)
            {
                if (Vector3.Distance(ball.Position, Chest) < 1.8f)
                {
                    Meet(ball, hero);
                }
            }
            else if (hero.IsSpinning && !ball.IsIce && distance < SpinReach)
            {
                ball.IsBack = true;
                (ball.Life, ball.Velocity) = (4, Vector3.Normalize(Chest - ball.Position) * 16);
                Report(AdventureEventKind.Returned, ball.Position);
            }
            else if (distance < 1.1f)
            {
                hurt = ball.Position;
                ball.Life = 0;
                Report(AdventureEventKind.SnowballBroken, ball.Position);
            }
            else if (ball.Position.Y < _floor)
            {
                ball.Life = 0;
                Report(AdventureEventKind.SnowballBroken, ball.Position);
            }
        }

        _balls.RemoveAll(ball => ball.Life <= 0);
        return hurt;
    }

    /// <summary>
    /// Hits the ball back once more for each hit that the giant has taken, or takes a new hit.
    /// </summary>
    private void Meet(GiantBall ball, Hero hero)
    {
        if (ball.Returns >= MaxHealth - Health)
        {
            ball.Life = 0;
            Report(AdventureEventKind.SnowballBroken, ball.Position);
            LoseHealth(Chest, OldRimeState.Hurt);
            return;
        }

        ball.Returns++;
        ball.IsBack = false;
        (ball.Life, ball.Velocity) = (4, Vector3.Normalize(GetChest(hero) - ball.Position) * (11 + (ball.Returns * 1.5f)));
        Report(AdventureEventKind.Returned, ball.Position);
    }
}
