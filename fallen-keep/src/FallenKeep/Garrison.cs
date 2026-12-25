using Microsoft.Xna.Framework;

namespace FallenKeep;

/// <summary>
/// Lists the fallen knights on the way to the keep, and their posts.
/// </summary>
public static class Garrison
{
    // begins with one foe alone, and leaves a free way back to each fire
    // looks at the one who comes down the path. One back is turned, and some walk away on their beat, for a knight who crouches
    private static readonly (float Side, float Z, float Heading, float Beat, Build Build)[] s_posts =
    [
        (1.5f, 160, 0, 0, Build.Soldier), (-2, 140, 2.8f, 0, Build.Soldier), (3.4f, 146, 0.1f, 0, Build.Squire), (5, 143.5f, -0.2f, 0, Build.Squire),
        (2.4f, 92, 0, -8, Build.Northman), (-5, 83, 0.4f, 0, Build.Squire), (-6.8f, 81, 0.6f, 0, Build.Squire), (-6, 76, 0.5f, 0, Build.Hollow),
        (3, 58, 0.2f, 0, Build.Northman), (5, 52, -0.3f, 0, Build.Squire), (-3.6f, 50, 0.3f, 0, Build.Squire),
        (-2.5f, 36, 0, 7, Build.Soldier), (4, 33, -0.4f, 0, Build.Hollow), (0, -27, 0, 0, Build.Hollow)
    ];

    // hunts in the open meadow in the east, beside the way and never on it
    private static readonly (Vector2 Place, float Heading, Vector2 Beat, Build Build)[] s_wolves =
    [
        (new(16, 151), -1.2f, new(-5, 3), Build.Wolf), (new(20, 147), -1.6f, Vector2.Zero, Build.Wolf), (new(13, 155), -0.6f, new(6, 4), Build.Wolf),
        (new(22.5f, 153), -2, Vector2.Zero, Build.Wolf), (new(18.5f, 143.5f), -1.4f, new(3, -5), Build.OldWolf), (new(34, 96), -0.4f, new(-6, 2), Build.Wolf),
        (new(37, 92), -0.9f, Vector2.Zero, Build.Wolf)
    ];

    // counts from the middle of the crypt, and looks at the one who comes in. One prays at a tomb, for a knight who crouches.
    // the crypt belongs to the dead, and the cave to the spiders, whose nests grow with the depth
    private static readonly (float X, float Z, float Heading, Build Build)[] s_deepPosts =
    [
        (0.9f, 84, 0, Build.Squire), (0.4f, 75, 0, Build.Hollow), (7.9f, 68.2f, -1.2f, Build.Hollow), (0.8f, 45.5f, 0, Build.Hollow),
        (6.6f, 40.1f, MathHelper.PiOver2, Build.Hollow), (-4, 34, 0.2f, Build.Hollow),
        (2.6f, 30.5f, 0, Build.Squire), (4, 33.5f, -0.2f, Build.Squire), (0, 33, 0, Build.Squire),
        (-3, 41.5f, 0.3f, Build.Squire), (3, 39.5f, -0.2f, Build.Squire), (0, 20.5f, 0, Build.Hollow),
        (22.5f, 40, -MathHelper.PiOver2, Build.Hollow), (28.5f, 38, -1.4f, Build.Hollow), (28, 42.4f, -1.7f, Build.Squire), (24, 47, -2.6f, Build.Squire),
        (30, 45, 0.6f, Build.Hollow),
        (-36.5f, 75, 0.7f, Build.Spider), (-46.5f, 60, 2, Build.Spider), (-39.5f, 71, 2.6f, Build.Spider), (-37.5f, 61, 0.4f, Build.Spider),
        (-32.5f, 50, -0.4f, Build.Spider), (-47, 42.5f, 1.2f, Build.Spider), (-60.5f, 37.5f, 1.2f, Build.Spider), (-65, 33, 1.2f, Build.Spider),
        (-64.5f, 39.2f, 1.5f, Build.Spider),
        (-61, 32.4f, 1, Build.Spider), (-71.5f, 69, 1.3f, Build.Spider), (-77.5f, 70.5f, 1.4f, Build.Spider),
        (-74, 76.5f, 1.6f, Build.Spider), (-83.5f, 86, 2.9f, Build.Spider), (-79, 95, 2.9f, Build.Spider), (-75.5f, 27.5f, 1, Build.Spider)
    ];

    /// <param name="isGuardianBeaten">Tells that the guardian of the court must not come back.</param>
    /// <param name="isBlackKnightBeaten">Tells the same for the knight of the graveyard.</param>
    /// <param name="isKeeperBeaten">Tells the same for the keeper of the crypt.</param>
    /// <param name="isBroodmotherBeaten">Tells the same for the mother of the spiders.</param>
    /// <param name="isWerewolfBeaten">Tells the same for the beast of the watchtower.</param>
    /// <param name="isQueenBeaten">Tells the same for the Queen and the knights of her throne.</param>
    public static List<Foe> Create(
        Func<string, float, float> getTravel, bool isGuardianBeaten, bool isBlackKnightBeaten = false, bool isKeeperBeaten = false, bool isBroodmotherBeaten = false,
        bool isWerewolfBeaten = false, bool isQueenBeaten = false)
    {
        var foes = s_posts.Select(post => new Foe(
            GetName(post.Build), post.Build, new Vector2(Land.GetPath(post.Z) + post.Side, post.Z), post.Heading, 15, 26, getTravel)
        { Beat = new Vector2(0, post.Beat) }).ToList();
        foes.AddRange(s_deepPosts.Select(post => new Foe(GetName(post.Build), post.Build, new Vector2(Depths.Middle + post.X, post.Z), post.Heading,
            post.Build.Beast == Beast.None ? 12 : 9, 22, getTravel)));
        foes.AddRange(s_wolves.Select(wolf => new Foe(GetName(wolf.Build), wolf.Build, wolf.Place, wolf.Heading, 17, 34, getTravel) { Beat = wolf.Beat }));
        if (!isBroodmotherBeaten)
        {
            foes.Add(new Foe("Broodmother", Build.Broodmother, new Vector2(Depths.Middle - 89, 9), 0.6f, 11, 24, getTravel));
        }

        if (!isWerewolfBeaten)
        {
            // walks far from the path, so that only a curious knight finds him
            foes.Add(new Foe("Harrow, Beast of the Watchtower", Build.Werewolf, new Vector2(-31, 41), 1.4f, 15, 30, getTravel));
        }

        if (!isGuardianBeaten)
        {
            // stands far enough from the fire of the court, so that a knight who comes back can breathe
            foes.Add(new Foe("Aldric, Shield of the Veiled Queen", Build.Guardian, new Vector2(0, Castle.GateZ - 24), 0, 11.5f, 34, getTravel));
        }

        if (!isBlackKnightBeaten)
        {
            // looks at the gate, with his back to the crypt
            foes.Add(new Foe("The Black Knight", Build.BlackKnight, Ruins.Graveyard + new Vector2(4, 0), -MathHelper.PiOver2, 12, 17, getTravel));
        }

        if (!isKeeperBeaten)
        {
            // prays in front of the statue, and turns when the knight comes in
            foes.Add(new Foe("Morvane, Keeper of the Silent Crypt", Build.Keeper, new Vector2(Depths.Middle, -6), 0, 13.5f, 25, getTravel));
        }

        if (!isQueenBeaten)
        {
            // waits before the throne, and sees the knight when he has come through half of the hall
            foes.Add(new Foe("Ysolde, the Veiled Queen", Build.Queen, new Vector2(Depths.Throne, -21.5f), 0, 22, 56, getTravel));
            foes.AddRange(new[] { -1, 1 }.Select(side => new Foe(
                GetName(Build.Sentinel), Build.Sentinel, new Vector2(Depths.Throne + (side * 5.5f), -22.5f), 0, 0, 56, getTravel)));
        }

        return foes;
    }

    private static string GetName(Build build)
    {
        return build == Build.OldWolf ? "Old wolf"
            : build.Beast == Beast.Wolf ? "Wolf"
            : build.Beast == Beast.Spider ? "Cave spider"
            : build == Build.Northman ? "Northman"
            : build == Build.Sentinel ? "Sentinel of the throne"
            : build == Build.Squire ? "Hollow squire" : build == Build.Hollow ? "Hollow warrior" : "Fallen soldier";
    }
}
