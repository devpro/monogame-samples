using Microsoft.Xna.Framework;

namespace PlanetHopper;

public enum DuskwingState
{
    Asleep,
    Circling,
    Aiming,
    Diving,
    Gusting,
    Hurt,
    Calm
}

/// <summary>
/// The Duskwing, a moth as wide as a house, which circles over its nest out of reach.
/// Only a hero that glides out of a wind is higher than its back.
/// </summary>
public sealed class Duskwing(Vector3 home, Action<AdventureEventKind, Vector3> report)
    : Boss<DuskwingState>(home, report, DuskwingState.Asleep, DuskwingState.Calm)
{
    public const float Radius = 1.9f;

    // is higher than two jumps from the ground, which reach 4.2 m
    public const float FlyHeight = 6.5f;
    public const float AimTime = 1;

    private const float WakeRange = 11;
    private const float DiveTime = 1.6f;
    private const float RestHeight = 0.9f;

    private float _angle;
    private int _turns;
    private Vector3 _from = home;
    private Vector3 _aim;

    public override string Name => "Duskwing";

    public override string Hint => "Glide up in a wind, then land on its back";

    public override Vector3? Update(Hero hero, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        Time += elapsed;
        var rage = MaxHealth - Health;
        switch (State)
        {
            case DuskwingState.Asleep:
                Position = Home + new Vector3(0, RestHeight, 0);
                if (hero.IsGrounded && Vector3.Distance(hero.Position, Home) < WakeRange)
                {
                    Wake(DuskwingState.Circling);
                }

                break;
            case DuskwingState.Circling:
                Circle(FlyHeight, 4.5f + rage, elapsed);
                if (Time > 3.4f - (rage * 0.5f))
                {
                    _turns++;
                    Enter(_turns % 3 == 0 ? DuskwingState.Gusting : DuskwingState.Aiming);
                }

                break;
            case DuskwingState.Aiming:
                Face(hero.Position, 6, elapsed);
                if (EnterAfter(AimTime, DuskwingState.Diving))
                {
                    (_from, _aim) = (Position, hero.Position);
                    Report(AdventureEventKind.Dive, Position);
                }

                break;
            case DuskwingState.Diving:
                Dive();
                EnterAfter(DiveTime, DuskwingState.Circling);
                break;
            case DuskwingState.Gusting:
                Face(hero.Position, 6, elapsed);
                Blow(hero, solids, elapsed);
                EnterAfter(2.2f, DuskwingState.Circling);
                break;
            case DuskwingState.Hurt:
                Circle(FlyHeight - 1.5f, 2, elapsed);
                EnterAfter(2, DuskwingState.Circling);
                break;
            case DuskwingState.Calm:
                // goes back to its nest beside the ship
                var nest = Home + new Vector3(-7, RestHeight, -2);
                Position = Vector3.Lerp(Position, nest, 1 - MathF.Exp(-1.2f * elapsed));
                break;
        }

        return Touch(hero) ? Position : null;
    }

    private void Circle(float height, float speed, float elapsed)
    {
        _angle += speed / 8 * elapsed;
        var target = Home + new Vector3(MathF.Cos(_angle) * 7.5f, height, MathF.Sin(_angle) * 4);
        var offset = target - Position;
        Face(target, 3, elapsed);
        Position += offset * MathF.Min(1, speed * elapsed / MathF.Max(offset.Length(), 0.01f));
    }

    /// <summary>
    /// Swoops through the place where the hero was, and up on the other side.
    /// </summary>
    private void Dive()
    {
        const float low = 1;
        var amount = MathF.Min(1, Time / DiveTime);
        var height = MathF.Pow((2 * amount) - 1, 2);
        var place = _from + ((_aim - _from) * 2 * amount);
        Position = new Vector3(
            MathHelper.Clamp(place.X, Home.X - 15, Home.X + 15), MathHelper.Lerp(Home.Y + low, Home.Y + FlyHeight, height),
            MathHelper.Clamp(place.Z, Home.Z - 15, Home.Z + 11));
        // falls at once from any height, so that the sweep starts where the moth is
        Position = Position with { Y = MathHelper.Lerp(_from.Y, Position.Y, MathF.Min(1, amount * 4)) };
    }

    private void Blow(Hero hero, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        var away = Flat(hero.Position - Position);
        if (hero.IsGrounded && away.Length() > 0.1f)
        {
            // is slower than the run of the hero, who can always hold the place
            away = Vector2.Normalize(away) * 4 * elapsed;
            hero.Shift(new Vector3(away.X, 0, away.Y), solids);
        }
    }

    /// <summary>
    /// Makes the hero and the moth meet. Tells if the hero is hurt.
    /// </summary>
    private bool Touch(Hero hero)
    {
        var height = hero.Position.Y - Position.Y;
        var isTouching = Vector2.Distance(Flat(hero.Position), Flat(Position)) < Radius + Hero.HalfWidth && height < 0.9f && height + Hero.Height > -0.7f;
        if (!isTouching || !IsAwake || State == DuskwingState.Hurt)
        {
            return false;
        }

        if (height > 0.1f && hero.Velocity.Y < 0)
        {
            hero.Bounce(13);
            LoseHealth(Position + Vector3.Up, DuskwingState.Hurt);
            return false;
        }

        // hurts only in a dive, which the player sees come
        return State == DuskwingState.Diving;
    }
}
