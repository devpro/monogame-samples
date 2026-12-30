using Microsoft.Xna.Framework;

namespace PlanetHopper.UnitTests;

/// <summary>
/// Plays the fight against one boss.
/// </summary>
public interface IBossPilot
{
    Orders Play();
}

public static class BossPilots
{
    public static IBossPilot? Create(Adventure adventure)
    {
        return adventure.Boss switch
        {
            Grandmoss => new GrandmossPilot(adventure),
            Duskwing boss => new DuskwingPilot(adventure, boss),
            Hornhush boss => new HornhushPilot(adventure, boss),
            OldRime boss => new OldRimePilot(adventure, boss),
            BaronPinch boss => new BaronPinchPilot(adventure, boss),
            Lanternmaw boss => new LanternmawPilot(adventure, boss),
            _ => null
        };
    }

    public static Vector2 Flat(Vector3 value)
    {
        return new Vector2(value.X, value.Z);
    }

    public static Vector2 Limit(Vector2 move)
    {
        return move.Length() > 1 ? Vector2.Normalize(move) : move;
    }

    public static bool IsWaveNear(Adventure adventure)
    {
        var hero = Flat(adventure.Hero.Position);
        return adventure.Boss!.Waves.Any(wave => Vector2.Distance(hero, Flat(wave.Center)) - wave.Radius is > 0 and < 1.7f);
    }
}

/// <summary>
/// Glides up in a wind, then lands on the back of the moth.
/// </summary>
public sealed class DuskwingPilot(Adventure adventure, Duskwing boss) : IBossPilot
{
    private bool _wasPressed;
    private bool _isHigh;

    public Orders Play()
    {
        var hero = adventure.Hero;
        var toBoss = BossPilots.Flat(boss.Position - hero.Position);
        var wind = adventure.Course.Winds.Where(wind => wind.Area.Min.Z < -30).Select(wind => (wind.Area.Min + wind.Area.Max) / 2)
            .MinBy(center => Vector2.Distance(BossPilots.Flat(center), BossPilots.Flat(hero.Position)));
        var toWind = BossPilots.Flat(wind - hero.Position);
        if (hero.IsGrounded)
        {
            _isHigh = false;
            _wasPressed = toWind.Length() < 1.2f;
            return new Orders(BossPilots.Limit(toWind), _wasPressed, _wasPressed);
        }

        _isHigh |= hero.Position.Y > 11;
        var isPressed = !_wasPressed && hero.Velocity.Y < 0 && !hero.IsGliding && !_isHigh;
        _wasPressed = isPressed;
        return new Orders(BossPilots.Limit(_isHigh ? toBoss : toWind), isPressed, true);
    }
}

/// <summary>
/// Stands behind a crystal, and spins when the beetle is dizzy.
/// </summary>
public sealed class HornhushPilot(Adventure adventure, Hornhush boss) : IBossPilot
{
    private float _side;
    private float _last;

    public Orders Play()
    {
        var hero = adventure.Hero;
        var toBoss = BossPilots.Flat(boss.Position - hero.Position);
        var elapsed = adventure.Time - _last;
        _last = adventure.Time;
        if (boss.State == HornhushState.Dazed)
        {
            return new Orders(BossPilots.Limit(toBoss), false, false, toBoss.Length() < 3);
        }

        var crystal = boss.Crystals.Where(crystal => crystal.IsWhole).MinBy(crystal => Vector3.Distance(crystal.Foot, hero.Position));
        if (crystal is null)
        {
            return new Orders(-BossPilots.Limit(toBoss), false, false);
        }

        var behind = crystal.Foot + (Vector3.Normalize(crystal.Foot - boss.Position) * 2.4f);
        var move = BossPilots.Limit(BossPilots.Flat(behind - hero.Position));
        // goes around the crystal instead of against it
        var isBlocked = move.Length() > 0.5f && Vector3.Distance(hero.Position, crystal.Foot) < 1.8f && BossPilots.Flat(hero.Velocity).Length() < 1.5f;
        _side = isBlocked ? 0.4f : _side - elapsed;
        return new Orders(_side > 0 ? new Vector2(-move.Y, move.X) : move, false, false);
    }
}

/// <summary>
/// Sends the white balls back, avoids the blue ones, and jumps over the waves.
/// </summary>
public sealed class OldRimePilot(Adventure adventure, OldRime boss) : IBossPilot
{
    public Orders Play()
    {
        var hero = adventure.Hero;
        var chest = hero.Position + new Vector3(0, 0.8f, 0);
        var ice = boss.Balls.FirstOrDefault(ball => ball.IsIce && Vector3.Distance(ball.Position, chest) < 12);
        var place = ice is null ? new Vector2(-2, -40) : new Vector2(5, -40);
        var isHit = boss.Balls.Any(ball => !ball.IsIce && !ball.IsBack && Vector3.Distance(ball.Position, chest) < 2.4f);
        var isJumping = hero.IsGrounded && BossPilots.IsWaveNear(adventure);
        return new Orders(BossPilots.Limit(place - BossPilots.Flat(hero.Position)), isJumping, isJumping || hero.Velocity.Y > 0, isHit);
    }
}

/// <summary>
/// Steps aside, spins at the claw, and climbs a rock when the sea comes.
/// </summary>
public sealed class BaronPinchPilot(Adventure adventure, BaronPinch boss) : IBossPilot
{
    private bool _wasPressed;

    public Orders Play()
    {
        var hero = adventure.Hero;
        var position = BossPilots.Flat(hero.Position);
        var toClaw = BossPilots.Flat(boss.Claw) - position;
        switch (boss.State)
        {
            case BaronPinchState.Hurt or BaronPinchState.Calling or BaronPinchState.Flooding:
                var rock = new Vector2(position.X > 0 ? 12 : -12, -36) - position;
                var isJumping = hero.IsGrounded && hero.Position.Y < 1 && rock.Length() < 3.4f && !_wasPressed;
                _wasPressed = isJumping;
                return new Orders(BossPilots.Limit(rock), isJumping, isJumping || hero.Velocity.Y > 0);
            case BaronPinchState.Raising when boss.Time > BaronPinch.RaiseTime * 0.65f:
            case BaronPinchState.Striking:
                return new Orders(new Vector2(position.X > 0 ? -1 : 1, 0), false, false);
            case BaronPinchState.Stuck:
                return new Orders(BossPilots.Limit(toClaw), false, false, toClaw.Length() < 2.4f);
            default:
                return new Orders(BossPilots.Limit(new Vector2(position.X > 0 ? 4 : -4, -30) - position), false, false);
        }
    }
}

/// <summary>
/// Keeps away from the fish, blows a bubble into its mouth, then spins next to it.
/// </summary>
public sealed class LanternmawPilot(Adventure adventure, Lanternmaw boss) : IBossPilot
{
    public Orders Play()
    {
        var hero = adventure.Hero;
        var offset = boss.Position - hero.Position;
        var toBoss = BossPilots.Limit(BossPilots.Flat(offset));
        var isUnder = offset.Y > 0.7f;
        switch (boss.State)
        {
            case LanternmawState.Bloated:
                return new Orders(toBoss, false, isUnder, offset.Length() < 3.4f);
            case LanternmawState.Inhaling:
                // looks at the mouth, and lets the pull bring it nearer
                return new Orders(toBoss * 0.2f, false, isUnder, false, boss.Time > 0.4f && offset.Length() < 13);
            default:
                var side = new Vector2(-toBoss.Y, toBoss.X);
                var isFar = offset.Length() > 9;
                return new Orders(isFar ? toBoss * 0.3f : BossPilots.Limit((side * 0.7f) - toBoss), false, isUnder);
        }
    }
}
