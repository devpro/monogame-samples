using Microsoft.Xna.Framework;

namespace PlanetHopper.UnitTests;

/// <summary>
/// Beats the Grandmoss as a player does: jumps over the waves, traps a small grumble, and bounces from it to the flowers.
/// </summary>
public sealed class GrandmossPilot(Adventure adventure) : IBossPilot
{
    private bool _wasPressed;

    public Orders Play()
    {
        var hero = adventure.Hero;
        var boss = adventure.Boss!;
        var toBoss = Flat(boss.Position - hero.Position);
        if (!hero.IsGrounded)
        {
            // uses the second jump at the top of the first one, only after a bounce
            var isHigh = hero.Position.Y > 2;
            var isPressed = isHigh && hero.Velocity.Y < 1 && !_wasPressed;
            _wasPressed = isPressed;
            var target = isHigh ? toBoss : FindTrapped() is { } near ? Flat(near.Position - hero.Position) : Vector2.Zero;
            return new Orders(Limit(target), isPressed, hero.Velocity.Y > 0);
        }

        _wasPressed = false;
        var isWaveNear = boss.Waves.Any(wave =>
        {
            var gap = Vector2.Distance(Flat(hero.Position), Flat(wave.Center)) - wave.Radius;
            return gap is > 0 and < 1.7f;
        });
        if (isWaveNear)
        {
            return new Orders(Vector2.Zero, true, true);
        }

        if (FindTrapped() is { } trapped)
        {
            var offset = Flat(trapped.Position - hero.Position);
            var isClose = offset.Length() < 2.4f && trapped.Time > 0.3f;
            return new Orders(Limit(offset), isClose, isClose);
        }

        // turns to a small grumble before it blows, and keeps away from the boss
        var minion = adventure.Wildlife.Creatures.Where(creature => creature.IsMinion && creature.State == CreatureState.Angry)
            .OrderBy(creature => Vector3.Distance(creature.Position, hero.Position)).FirstOrDefault();
        if (minion is not null && toBoss.Length() > 3.6f)
        {
            var offset = Flat(minion.Position - hero.Position);
            var turn = MathHelper.WrapAngle(MathF.Atan2(-offset.X, -offset.Y) - hero.Heading);
            return new Orders(Vector2.Normalize(offset) * 0.3f, false, false, false, MathF.Abs(turn) < 0.4f);
        }

        // runs to the wide side of the island, because the corners are small
        var side = boss.Position.X > 0 ? -1 : 1;
        return new Orders(Limit(new Vector2(boss.Position.X + (side * 6), -80.5f) - Flat(hero.Position)), false, false);
    }

    private static Vector2 Flat(Vector3 value)
    {
        return new Vector2(value.X, value.Z);
    }

    private static Vector2 Limit(Vector2 move)
    {
        return move.Length() > 1 ? Vector2.Normalize(move) : move;
    }

    private Creature? FindTrapped()
    {
        return adventure.Wildlife.Creatures.Where(creature => creature.State == CreatureState.Bubbled)
            .OrderBy(creature => Vector3.Distance(creature.Position, adventure.Hero.Position)).FirstOrDefault();
    }
}
