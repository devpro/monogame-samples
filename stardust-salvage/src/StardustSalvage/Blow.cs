using Microsoft.Xna.Framework;

namespace StardustSalvage;

/// <summary>
/// One move of the hammer. The keys tie the time of the game to the time of the animation, so that each part has its own pace.
/// A blow with a hold turns the body over in the air, waits with the hammer up until the hero lands, and then slams the ground.
/// </summary>
public sealed record Blow(string Clip, float Length, float Impact, float Damage, bool IsRound, (float Game, float Clip)[] Keys, float Hold = 0, float Slam = 0)
{
    /// <summary>
    /// Gets the three moves of a combo: a swing, a blow from above, and a turn that hits everybody around.
    /// </summary>
    public static IReadOnlyList<Blow> All { get; } =
    [
        new("2H_Melee_Attack_Slice", 0.44f, 0.15f, 1, false, [(0, 0.2f), (0.09f, 0.35f), (0.18f, 0.48f), (0.28f, 0.64f), (0.44f, 0.84f)]),
        new("2H_Melee_Attack_Chop", 0.52f, 0.23f, 1.2f, false, [(0, 0.28f), (0.13f, 0.62f), (0.24f, 0.89f), (0.36f, 1), (0.52f, 1.26f)]),
        new("2H_Melee_Attack_Spin", 0.68f, 0.22f, 1.8f, true, [(0, 0.38f), (0.13f, 0.61f), (0.4f, 1.27f), (0.52f, 1.42f), (0.68f, 1.5f)])
    ];

    /// <summary>
    /// Gets the move of a hero who is in the air.
    /// </summary>
    public static Blow Air { get; } =
        new("2H_Melee_Attack_Chop", 0.74f, 0.17f, 0.8f, true, [(0, 0.3f), (0.3f, 0.62f), (0.36f, 0.89f), (0.5f, 1), (0.74f, 1.26f)], 0.3f, 1.8f);

    /// <summary>
    /// Gets how far the body has turned over, in radians.
    /// </summary>
    public float GetFlip(float age)
    {
        return Hold > 0 ? MathHelper.TwoPi * MathHelper.SmoothStep(0, 1, MathHelper.Clamp(age / Hold, 0, 1)) : 0;
    }

    public float GetClipTime(float age)
    {
        for (var i = 1; i < Keys.Length; i++)
        {
            if (age <= Keys[i].Game)
            {
                var (from, to) = (Keys[i - 1], Keys[i]);
                return from.Clip + ((to.Clip - from.Clip) * MathF.Max(0, age - from.Game) / (to.Game - from.Game));
            }
        }

        return Keys[^1].Clip;
    }
}
