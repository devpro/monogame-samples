using Microsoft.Xna.Framework;

namespace Rogue3D;

public enum BossMoveKind
{
    Chop,
    Sweep,
    Leap,
    Charge,
    Whirl,
    Cast,
    Call
}

/// <summary>
/// One attack of a boss: the time to see it come, the time to strike back, and the ground it reaches.
/// </summary>
public sealed record BossMove(BossMoveKind Kind, float PrepareTime, float RecoverTime, float Reach = 0, float MinimumCosine = 0.4f)
{
    private const float LeapDistance = 6;

    private static readonly BossMove s_chop = new(BossMoveKind.Chop, 0.75f, 1, 2);
    private static readonly BossMove s_sweep = new(BossMoveKind.Sweep, 1, 1.2f, 2.3f, -1);
    private static readonly BossMove s_slice = new(BossMoveKind.Chop, 0.5f, 0.65f, 1.7f);
    private static readonly BossMove s_leap = new(BossMoveKind.Leap, 0.6f, 1.1f, 1);
    private static readonly BossMove s_hew = new(BossMoveKind.Chop, 0.7f, 0.9f, 2);
    private static readonly BossMove s_charge = new(BossMoveKind.Charge, 0.9f, 1, 1.1f);
    private static readonly BossMove s_whirl = new(BossMoveKind.Whirl, 1, 1.7f, 1.8f, -1);
    private static readonly BossMove s_staff = new(BossMoveKind.Sweep, 0.75f, 0.9f, 2.1f, -1);
    private static readonly BossMove s_cast = new(BossMoveKind.Cast, 0.8f, 0.8f);
    private static readonly BossMove s_call = new(BossMoveKind.Call, 1.2f, 0.8f);

    /// <summary>
    /// Chooses the next attack, or none when the boss must come closer first.
    /// </summary>
    public static BossMove? Choose(Creature boss, float distance, Random random)
    {
        var health = boss.Health / (float)boss.MaxHealth;
        return boss.Kind switch
        {
            CreatureKind.Warden when distance < 1.7f => random.Next(3) == 0 ? s_sweep : s_chop,
            // never whirls twice in a row, which would leave no moment to strike back
            CreatureKind.Reaver when distance < 1.8f => boss.Move != s_whirl && random.Next(2) == 0 ? s_whirl : s_hew,
            CreatureKind.Reaver when distance > 3 => s_charge,
            CreatureKind.Stalker when distance < 1.4f => s_slice,
            CreatureKind.Stalker when distance is > 2.2f and < LeapDistance => s_leap,
            // calls help once when it is hurt, and once more when it is weak
            CreatureKind.King when health < 0.7f && boss.Calls == 0 => s_call,
            CreatureKind.King when health < 0.35f && boss.Calls == 1 => s_call,
            CreatureKind.King when distance < 1.7f => s_staff,
            CreatureKind.King when distance > 2.4f => s_cast,
            _ => null
        };
    }
}

/// <summary>
/// A slow ball of ash that the king throws, or the arrow of an archer. A sword breaks it, and a perfect block sends it back.
/// </summary>
public sealed class Bolt(Creature owner, Vector2 position, Vector2 velocity)
{
    public const float Radius = 0.45f;

    public Creature Owner { get; } = owner;

    public Vector2 Position { get; internal set; } = position;

    public Vector2 Velocity { get; internal set; } = velocity;

    public bool IsArrow => Owner.Kind == CreatureKind.Archer;

    public bool IsReturned { get; internal set; }

    public bool IsGone { get; internal set; }
}
