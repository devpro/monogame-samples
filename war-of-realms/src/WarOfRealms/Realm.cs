namespace WarOfRealms;

public enum RealmKind
{
    Aldermark,
    Skarholm,
    Solmere,
    Hollow,
    Free
}

public enum Building
{
    None,
    Mill,
    Barracks,
    Fort
}

/// <summary>
/// One side of the war, and what makes it special.
/// </summary>
public sealed record RealmStyle(RealmKind Kind, string Name, string Leader, string Description, float Attack = 0, float Defence = 0, int Income = 0)
{
    public static IReadOnlyList<RealmStyle> All { get; } =
    [
        new(RealmKind.Aldermark, "Aldermark", "Marshal Edda", "holds its ground", Defence: 0.05f),
        new(RealmKind.Skarholm, "Skarholm", "Chief Brannoc", "strong in attack", Attack: 0.05f),
        new(RealmKind.Solmere, "Solmere", "Magister Oriane", "rich, but hard to defend", Income: 5),
        new(RealmKind.Hollow, "The Hollow", "The Pale Warden", "The shadow, which grows each turn"),
        new(RealmKind.Free, "Free lands", "", "Small towns that follow nobody")
    ];

    public static RealmStyle Get(RealmKind kind)
    {
        return All[(int)kind];
    }
}

public static class BuildingRules
{
    public static int GetCost(Building building)
    {
        return building switch { Building.Mill => 7, Building.Barracks => 9, _ => 6 };
    }

    public static string GetEffect(Building building)
    {
        return building switch { Building.Mill => "+2 gold each turn", Building.Barracks => "+1 soldier each turn", _ => "Harder to take" };
    }
}
