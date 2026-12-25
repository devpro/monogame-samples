using Microsoft.Xna.Framework;

namespace FallenKeep;

/// <summary>
/// Lists the fallen knights on the way to the keep, and their posts.
/// </summary>
public static class Garrison
{
    // begins with one foe alone, and leaves a free way back to each fire
    // turns some backs to the one who comes from the meadow, for a knight who crouches
    private static readonly (float Side, float Z, float Heading)[] s_posts =
    [
        (1.5f, 160, 0), (-2, 140, 2.8f), (2.4f, 92, 3.4f), (-6, 76, 1.4f), (3, 58, 0.2f), (-2.5f, 36, 0), (4, 33, -0.4f), (0, -27, 0)
    ];

    /// <param name="isGuardianBeaten">Tells that the guardian of the court must not come back.</param>
    /// <param name="isBlackKnightBeaten">Tells the same for the knight of the graveyard.</param>
    public static List<Foe> Create(Func<string, float, float> getTravel, bool isGuardianBeaten, bool isBlackKnightBeaten = false)
    {
        var foes = s_posts.Select(post => new Foe(
            "Fallen soldier", Build.Soldier, new Vector2(Land.GetPath(post.Z) + post.Side, post.Z), post.Heading, 13, 24, getTravel)).ToList();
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

        return foes;
    }
}
