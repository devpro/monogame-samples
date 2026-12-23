using Microsoft.Xna.Framework;

namespace PlanetHopper;

public enum BossState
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
/// A ring that runs over the ground after a stomp.
/// </summary>
public sealed class Wave(Vector3 center)
{
    public const float Reach = 13;
    public const float HalfWidth = 0.4f;

    private const float Speed = 6;

    public Vector3 Center { get; } = center;

    public float Radius { get; private set; } = 1.5f;

    public void Update(float elapsed)
    {
        Radius += Speed * elapsed;
    }
}

/// <summary>
/// The Grandmoss, an old and huge grumble with a garden on its back, which sleeps in front of the ship.
/// Only a hero that bounces from a bubble is high enough to land on its flowers.
/// </summary>
public sealed class Boss(Vector3 home, Wildlife wildlife, Action<AdventureEventKind, Vector3> report)
{
    public const float Radius = 2.2f;

    // is higher than two jumps from the ground, which reach 4.2 m
    public const float Height = 4.6f;
    public const int MaxHealth = 3;
    public const float RearTime = 0.9f;

    private const float FlowerMargin = 0.3f;
    private const float WakeRange = 9.5f;
    private const float LureRange = 14;
    private const int MaxMinions = 2;

    private readonly Vector3 _home = home;
    private readonly List<Wave> _waves = [];

    public BossState State { get; private set; }

    /// <summary>
    /// Gets the time since the state has changed.
    /// </summary>
    public float Time { get; private set; }

    public Vector3 Position { get; private set; } = home;

    public float Heading { get; private set; } = MathHelper.Pi;

    /// <summary>
    /// Gets the box inside the round body, only for the camera.
    /// </summary>
    public BoundingBox Bounds => new(Position - new Vector3(1.9f, 0, 1.9f), Position + new Vector3(1.9f, 4.1f, 1.9f));

    /// <summary>
    /// Gets the number of flowers that are left.
    /// </summary>
    public int Health { get; private set; } = MaxHealth;

    public IReadOnlyList<Wave> Waves => _waves;

    public bool IsAwake => State is not BossState.Asleep and not BossState.Calm;

    /// <summary>
    /// Moves the boss, and gives the place that has hurt the hero, if any.
    /// </summary>
    public Vector3? Update(Hero hero, IReadOnlyList<BoundingBox> solids, float elapsed)
    {
        Time += elapsed;
        var target = wildlife.FindLure(Position, LureRange) ?? hero.Position;
        switch (State)
        {
            case BossState.Asleep:
                if (hero.IsGrounded && Vector3.Distance(hero.Position, Position) < WakeRange)
                {
                    Enter(BossState.Walking);
                    report(AdventureEventKind.BossAwake, Position);
                }

                break;
            case BossState.Walking:
                Walk(target, elapsed);
                // hurries when it loses its flowers
                EnterAfter(1.3f + (Health * 0.3f), BossState.Rearing);
                break;
            case BossState.Rearing:
                if (EnterAfter(RearTime, BossState.Resting))
                {
                    _waves.Add(new Wave(Position));
                    report(AdventureEventKind.Stomp, Position);
                }

                break;
            case BossState.Resting:
                EnterAfter(1.4f, wildlife.Creatures.Count(creature => creature.IsMinion) < MaxMinions ? BossState.Shaking : BossState.Walking);
                break;
            case BossState.Shaking:
                if (EnterAfter(1, BossState.Walking))
                {
                    DropMinions();
                }

                break;
            case BossState.Hurt:
                EnterAfter(1.8f, BossState.Walking);
                break;
        }

        var isHurt = MoveWaves(hero, elapsed);
        return Touch(hero, solids) || isHurt ? Position : null;
    }

    private void Enter(BossState state)
    {
        (State, Time) = (state, 0);
    }

    private bool EnterAfter(float time, BossState state)
    {
        if (Time < time)
        {
            return false;
        }

        Enter(state);
        return true;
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
            MathHelper.Clamp(Position.X + step.X, _home.X - 7, _home.X + 7), Position.Y,
            MathHelper.Clamp(Position.Z + step.Y, _home.Z - 1.5f, _home.Z + 3));
    }

    private void DropMinions()
    {
        var right = new Vector3(MathF.Cos(Heading), 0, -MathF.Sin(Heading));
        for (var side = -1; side <= 1; side += 2)
        {
            wildlife.AddMinion(Position + (right * side * 1.8f) + new Vector3(0, 2.2f, 0), (right * side * 3) + new Vector3(0, 5, 0));
        }
    }

    private bool MoveWaves(Hero hero, float elapsed)
    {
        var isHurt = false;
        foreach (var wave in _waves)
        {
            wave.Update(elapsed);
            var distance = Vector2.Distance(new Vector2(hero.Position.X, hero.Position.Z), new Vector2(wave.Center.X, wave.Center.Z));
            var isLow = MathF.Abs(hero.Position.Y - wave.Center.Y) < 0.35f;
            isHurt |= isLow && MathF.Abs(distance - wave.Radius) < Wave.HalfWidth;
        }

        _waves.RemoveAll(wave => wave.Radius > Wave.Reach);
        return isHurt;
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
        if (height > Height - FlowerMargin && hero.Velocity.Y < 0 && IsAwake && State != BossState.Hurt)
        {
            hero.Push(new Vector3(away.X * 7, 9, away.Y * 7));
            LoseFlower();
            return false;
        }

        // keeps the hero out of the body, which would hide it
        var shift = away * (Radius + Hero.HalfWidth - distance);
        hero.Shift(new Vector3(shift.X, 0, shift.Y), solids);

        // lets the round shoulders slide, because only the feet and the belly are dangerous
        return height < 3 && IsAwake && State != BossState.Hurt;
    }

    private void LoseFlower()
    {
        Health--;
        _waves.Clear();
        Enter(Health > 0 ? BossState.Hurt : BossState.Calm);
        report(Health > 0 ? AdventureEventKind.BossHit : AdventureEventKind.BossCalmed, Position + new Vector3(0, Height, 0));
        if (Health == 0)
        {
            wildlife.RemoveMinions();
        }
    }
}
