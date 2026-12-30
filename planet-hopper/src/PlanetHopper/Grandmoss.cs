using Microsoft.Xna.Framework;

namespace PlanetHopper;

public enum GrandmossState
{
    Asleep,
    Walking,
    Rearing,
    Resting,
    Shaking,
    Hurt,
    Calm
}

/// <summary>
/// The Grandmoss, an old and huge grumble with a garden on its back, which sleeps in front of the ship.
/// Only a hero that bounces from a bubble is high enough to land on its flowers.
/// </summary>
public sealed class Grandmoss(Vector3 home, Wildlife wildlife, Action<AdventureEventKind, Vector3> report)
    : Boss<GrandmossState>(home, report, GrandmossState.Asleep, GrandmossState.Calm)
{
    public const float Radius = 2.2f;

    // is higher than two jumps from the ground, which reach 4.2 m
    public const float Height = 4.6f;
    public const float RearTime = 0.9f;

    private const float FlowerMargin = 0.3f;
    private const float WakeRange = 9.5f;
    private const float LureRange = 14;
    private const int MaxMinions = 2;

    public override string Name => "Grandmoss";

    public override string Hint => "Bounce on a bubble, jump again, and land on its flowers";

    /// <summary>
    /// Gets the box inside the round body, only for the camera.
    /// </summary>
    public override BoundingBox? Bounds => new(Position - new Vector3(1.9f, 0, 1.9f), Position + new Vector3(1.9f, 4.1f, 1.9f));

    public override Vector3? Update(Hero hero, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        Time += elapsed;
        var target = wildlife.FindLure(Position, LureRange) ?? hero.Position;
        switch (State)
        {
            case GrandmossState.Asleep:
                if (hero.IsGrounded && Vector3.Distance(hero.Position, Position) < WakeRange)
                {
                    Enter(GrandmossState.Walking);
                    Report(AdventureEventKind.BossAwake, Position);
                }

                break;
            case GrandmossState.Walking:
                Walk(target, elapsed);
                // hurries when it loses its flowers
                EnterAfter(1.3f + (Health * 0.3f), GrandmossState.Rearing);
                break;
            case GrandmossState.Rearing:
                if (EnterAfter(RearTime, GrandmossState.Resting))
                {
                    AddWave(Position);
                    Report(AdventureEventKind.Stomp, Position);
                }

                break;
            case GrandmossState.Resting:
                EnterAfter(1.4f, wildlife.Creatures.Count(creature => creature.IsMinion) < MaxMinions ? GrandmossState.Shaking : GrandmossState.Walking);
                break;
            case GrandmossState.Shaking:
                if (EnterAfter(1, GrandmossState.Walking))
                {
                    DropMinions();
                }

                break;
            case GrandmossState.Hurt:
                EnterAfter(1.8f, GrandmossState.Walking);
                break;
        }

        var isHurt = MoveWaves(hero, elapsed);
        return Touch(hero, solids) || isHurt ? Position : null;
    }

    private void Walk(Vector3 target, float elapsed)
    {
        var offset = new Vector2(target.X - Position.X, target.Z - Position.Z);
        if (offset.Length() < 0.5f)
        {
            return;
        }

        var direction = Vector2.Normalize(offset);
        var turn = MathHelper.WrapAngle(MathF.Atan2(-direction.X, -direction.Y) - Heading);
        Heading = MathHelper.WrapAngle(Heading + (turn * (1 - MathF.Exp(-3 * elapsed))));

        // stays between the edge of the island and the ship
        var step = direction * 1.6f * elapsed;
        Position = new Vector3(
            MathHelper.Clamp(Position.X + step.X, Home.X - 7, Home.X + 7), Position.Y,
            MathHelper.Clamp(Position.Z + step.Y, Home.Z - 1.5f, Home.Z + 3));
    }

    private void DropMinions()
    {
        var right = new Vector3(MathF.Cos(Heading), 0, -MathF.Sin(Heading));
        for (var side = -1; side <= 1; side += 2)
        {
            wildlife.AddMinion(Position + (right * side * 1.8f) + new Vector3(0, 2.2f, 0), (right * side * 3) + new Vector3(0, 5, 0));
        }
    }

    /// <summary>
    /// Makes the hero and the boss meet. Tells if the hero is hurt.
    /// </summary>
    private bool Touch(Hero hero, IReadOnlyList<BoundingBox> solids)
    {
        var offset = new Vector2(hero.Position.X - Position.X, hero.Position.Z - Position.Z);
        var distance = offset.Length();
        var height = hero.Position.Y - Position.Y;
        if (distance > Radius + Hero.HalfWidth || height > Height)
        {
            return false;
        }

        var away = distance > 0.01f ? offset / distance : Vector2.UnitY;
        if (height > Height - FlowerMargin && hero.Velocity.Y < 0 && IsAwake && State != GrandmossState.Hurt)
        {
            hero.Push(new Vector3(away.X * 7, 9, away.Y * 7));
            LoseFlower();
            return false;
        }

        // keeps the hero out of the body, which would hide it
        var shift = away * (Radius + Hero.HalfWidth - distance);
        hero.Shift(new Vector3(shift.X, 0, shift.Y), solids);

        // lets the round shoulders slide, because only the feet and the belly are dangerous
        return height < 3 && IsAwake && State != GrandmossState.Hurt;
    }

    private void LoseFlower()
    {
        LoseHealth(Position + new Vector3(0, Height, 0), GrandmossState.Hurt);
        if (Health == 0)
        {
            wildlife.RemoveMinions();
        }
    }
}
