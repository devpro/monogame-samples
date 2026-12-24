namespace StardustSalvage;

/// <summary>
/// One move of the hammer. The keys tie the time of the game to the time of the animation, so that each part has its own pace.
/// </summary>
public sealed record Blow(string Clip, float Length, float Impact, float Damage, bool IsRound, (float Game, float Clip)[] Keys)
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
