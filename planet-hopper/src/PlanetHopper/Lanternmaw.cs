using Microsoft.Xna.Framework;

namespace PlanetHopper;

public enum LanternmawState
{
    Asleep,
    Chasing,
    Inhaling,
    Bloated,
    Hurt,
    Calm
}

/// <summary>
/// The Lanternmaw, an old fish that carries the only light of the deep. It drinks everything in front of its mouth.
/// A bubble that it swallows blows it up like a balloon, and then a spin is enough.
/// </summary>
public sealed class Lanternmaw(Vector3 home, Wildlife wildlife, Action<AdventureEventKind, Vector3> report)
    : Boss<LanternmawState>(home, report, LanternmawState.Asleep, LanternmawState.Calm)
{
    public const float Radius = 2.1f;
    public const float InhaleTime = 3.4f;

    private const float WakeRange = 17;
    private const float PullRange = 14;

    // is slower than the hero, who can always swim away
    private const float PullSpeed = 3.2f;
    private const float SpinReach = 3.8f;
    private const float MouthReach = 1.6f;

    private float _side = 1;

    public override string Name => "Lanternmaw";

    public override string Hint => State == LanternmawState.Bloated ? "Spin next to it" : "Blow a bubble into its open mouth";

    public Vector3 Mouth => Position + (Ahead * 1.9f);

    public override Vector3? BubbleTarget => State == LanternmawState.Inhaling ? Mouth : null;

    /// <summary>
    /// Gets how far the mouth is open, from 0 to 1.
    /// </summary>
    public float Opening => State == LanternmawState.Inhaling ? MathHelper.Clamp(MathF.Min(Time, InhaleTime - Time) * 3, 0, 1) : 0;

    public override Vector3? Update(Hero hero, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        Time += elapsed;
        var chest = hero.Position + new Vector3(0, 0.7f, 0);
        var rage = MaxHealth - Health;
        switch (State)
        {
            case LanternmawState.Asleep:
                if (Vector3.Distance(hero.Position, Position) < WakeRange)
                {
                    Wake(LanternmawState.Chasing);
                }

                break;
            case LanternmawState.Chasing:
                Face(chest, 2.5f, elapsed);
                Swim(chest, 2.6f + (rage * 0.6f), elapsed);
                if (EnterAfter(3.2f - (rage * 0.4f), LanternmawState.Inhaling))
                {
                    Report(AdventureEventKind.Inhale, Mouth);
                }

                break;
            case LanternmawState.Inhaling:
                Face(chest, 1.6f, elapsed);
                // follows the height, so that a bubble flies straight into the mouth
                Swim(Position with { Y = chest.Y }, 1.5f, elapsed);
                if (Time > 0.3f && wildlife.TakeBubble(Mouth, MouthReach))
                {
                    Enter(LanternmawState.Bloated);
                    Report(AdventureEventKind.Swallowed, Mouth);
                    break;
                }

                Drink(hero, chest, solids, elapsed);
                EnterAfter(InhaleTime, LanternmawState.Chasing);
                break;
            case LanternmawState.Bloated:
                Swim(Position + Vector3.Up, 0.4f, elapsed);
                if (hero.IsSpinning && Vector3.Distance(chest, Position) < SpinReach)
                {
                    LoseHealth(Position, LanternmawState.Hurt);
                    _side = -_side;
                    break;
                }

                EnterAfter(6, LanternmawState.Chasing);
                break;
            case LanternmawState.Hurt:
                // flees to the other side, as a balloon that loses its air
                var refuge = Home + new Vector3(_side * 7, 1 + (MathF.Sin(Time * 6) * 2), _side * -8);
                Face(refuge, 5, elapsed);
                Swim(refuge, 9, elapsed);
                EnterAfter(2.2f, LanternmawState.Chasing);
                break;
        }

        return Touch(hero, chest, solids) ? Position : null;
    }

    private void Swim(Vector3 target, float speed, float elapsed)
    {
        var offset = target - Position;
        if (offset.Length() < 0.5f)
        {
            return;
        }

        var next = Position + (Vector3.Normalize(offset) * speed * elapsed);
        // stays between the cliffs, and away from the ship
        Position = new Vector3(
            MathHelper.Clamp(next.X, Home.X - 9, Home.X + 9), MathHelper.Clamp(next.Y, Home.Y - 3.6f, Home.Y + 6.5f),
            MathHelper.Clamp(next.Z, Home.Z - 14, Home.Z + 22));
    }

    private void Drink(Hero hero, Vector3 chest, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        var offset = Mouth - chest;
        var distance = offset.Length();
        if (distance < PullRange && distance > 0.1f && Vector3.Dot(-offset / distance, Ahead) > 0.5f)
        {
            var move = offset / distance * PullSpeed * elapsed;
            hero.Shift(move, solids);
        }
    }

    private bool Touch(Hero hero, Vector3 chest, IReadOnlyList<BoundingBox> solids)
    {
        var isBitten = State == LanternmawState.Inhaling && Vector3.Distance(chest, Mouth) < 1.2f;
        if (Vector3.Distance(chest, Position) > Radius + 0.6f)
        {
            return isBitten;
        }

        KeepOut(hero, solids, Radius, Radius);
        return State is LanternmawState.Chasing or LanternmawState.Inhaling;
    }
}
