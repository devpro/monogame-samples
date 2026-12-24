namespace StardustSalvage;

/// <summary>
/// The treasures, one at the end of a side path in each world. They have the same order as the worlds.
/// </summary>
public enum Treasure
{
    Compass,
    Magnet,
    Spring,
    Toaster,
    Sunstone,
    Umbrella,
    Ember,
    Coil,
    Lens
}

public sealed record TreasureSpec(string Name, string Effect)
{
    private static readonly TreasureSpec[] s_all =
    [
        new("Star Compass", "Shows the hidden stars and the treasures that are near."),
        new("Lucky Magnet", "Cogs come from far away, and there are more of them."),
        new("Cloud Spring", "One more jump in the air."),
        new("Golden Toaster", "All the weapons slowly fill themselves."),
        new("Sunstone", "Repairs Tock slowly when nobody fights."),
        new("Leaf Umbrella", "Glides much farther."),
        new("Ember Heart", "Saves Tock from one defeat, once for each goal."),
        new("Storm Coil", "The wrench also hits everybody around."),
        new("Moon Lens", "The weapons learn much faster.")
    ];

    public static TreasureSpec Get(Treasure treasure)
    {
        return s_all[(int)treasure];
    }

    /// <summary>
    /// Gets the name of the talk about a treasure.
    /// </summary>
    public static string GetTalk(Treasure treasure)
    {
        return $"treasure-{treasure}";
    }
}
