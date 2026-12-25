using Microsoft.Xna.Framework;

namespace FallenKeep;

/// <summary>
/// A room of the crypt, seen from above. Its sides lie on a grid of half a meter.
/// </summary>
/// <param name="Rise">How much higher the vault is in the middle than at the walls.</param>
public readonly record struct Room(float Left, float Top, float Right, float Bottom, float Floor, float Ceiling, float Rise)
{
    /// <summary>
    /// Gets the height of the vault, which goes from the left to the right.
    /// </summary>
    public float GetCeiling(float x)
    {
        var side = MathHelper.Clamp(((2 * x) - Left - Right) / (Right - Left), -1, 1);
        return Ceiling - (Rise * (1 - MathF.Sqrt(1 - (side * side))));
    }

    public bool Contains(Vector2 place, float margin = 0)
    {
        return place.X > Left - margin && place.X < Right + margin && place.Y > Top - margin && place.Y < Bottom + margin;
    }

    /// <summary>
    /// Gets the distance to the side, which is negative inside.
    /// </summary>
    public float GetDistance(Vector2 place)
    {
        var (x, z) = (MathF.Max(Left - place.X, place.X - Right), MathF.Max(Top - place.Y, place.Y - Bottom));
        return x > 0 && z > 0 ? MathF.Sqrt((x * x) + (z * z)) : MathF.Max(x, z);
    }
}

/// <summary>
/// A way from the open land to the depths, and back.
/// </summary>
/// <param name="Outside">The place in front of the entrance, and the direction of the one who comes out.</param>
/// <param name="Inside">The same, below.</param>
/// <param name="Title">The name of the place below.</param>
public sealed record Passage(string Name, string Title, (Vector2 Place, float Heading) Outside, (Vector2 Place, float Heading) Inside);

/// <summary>
/// Knows the crypt, the cave and the hall of the Queen, which are three places without a way between them.
/// They lie far beside the land, because the ground there has only one height for each place.
/// </summary>
public static class Depths
{
    /// <summary>
    /// Is the middle of the crypt along X.
    /// </summary>
    public const float Middle = 400;

    /// <summary>
    /// Is how far from a door the knight arrives.
    /// </summary>
    public const float Entry = 2.4f;

    public const float Deep = -5;

    /// <summary>
    /// Is the side of the crypt behind which the rock of the cave begins.
    /// </summary>
    public const float CaveSide = Middle - 10;

    /// <summary>
    /// Is the middle of the hall of the Queen along X.
    /// </summary>
    public const float Throne = Middle + 150;

    /// <summary>
    /// Is how high the throne stands over the hall.
    /// </summary>
    public const float DaisHeight = DaisSteps * DaisRise;

    private const int DaisSteps = 6;
    private const float DaisRise = 0.17f;
    private const float DaisFront = -16;
    private const float ThroneSide = Middle + 100;
    private const float StairsTop = 91;
    private const float StairsBottom = 80;
    private const float Edge = 250;

    /// <summary>
    /// Gets the end of the cave, where fallen stones close the way.
    /// </summary>
    public static Vector2 FarEnd { get; } = new(Middle - 92, -3);

    // is a chain of round hollows: each one is joined to the next one. It goes from the far end back to the mouth
    private static readonly (Vector2 Middle, float Radius)[] s_hollows =
    [
        (FarEnd, 2.8f), (new(Middle - 88, 12), 9.5f), (new(Middle - 76, 28), 3), (new(Middle - 63, 36), 6.5f), (new(Middle - 47, 42), 3), (new(Middle - 33, 50), 4.2f),
        (new(Middle - 42, 64), 9), (new(Middle - 35, 80), 3),
        (new(Middle - 24, 92), 7), (new(Middle - 24, 104), 2.6f), (new(Middle - 24, 112), 2.4f)
    ];

    // leaves the first chain in its widest hollow, and ends at a treasure
    private static readonly (Vector2 Middle, float Radius)[] s_branch =
    [
        (new(Middle - 42, 64), 9), (new(Middle - 58, 71), 2.8f), (new(Middle - 74, 72), 8.5f), (new(Middle - 84, 85), 3), (new(Middle - 80, 97), 5)
    ];

    private static readonly ((Vector2 Middle, float Radius) From, (Vector2 Middle, float Radius) To)[] s_links =
        [.. s_hollows.Zip(s_hollows.Skip(1)), .. s_branch.Zip(s_branch.Skip(1))];

    public static IReadOnlyList<Room> Rooms { get; } =
    [
        // the hall of the entrance, and the stairs
        new(Middle - 4, 92, Middle + 4, 104, 0, 5.5f, 2.2f),
        new(Middle - 2, 78, Middle + 2, 93, Deep, 4, 1),
        // the corridor of the niches, with a room on each side
        new(Middle - 2.5f, 52, Middle + 2.5f, 79, Deep, -0.5f, 1.6f),
        new(Middle + 1.5f, 62, Middle + 9.5f, 70, Deep, -1, 1.2f),
        new(Middle - 9.5f, 56, Middle - 1.5f, 64, Deep, -1, 1.2f),
        // the great hall, and the chamber of the keeper behind it
        new(Middle - 10, 26, Middle + 10, 53, Deep, 3, 3.4f),
        new(Middle - 2, 14, Middle + 2, 27, Deep, -0.5f, 1.3f),
        new(Middle - 13, -16, Middle + 13, 15, Deep, 5, 4),
        // the ossuary, east of the great hall, and the way to it
        new(Middle + 9, 38.5f, Middle + 18, 41.5f, Deep, -1.2f, 1),
        new(Middle + 17, 29, Middle + 33.5f, 51, Deep, 1, 2.8f),
        // the hall of the Queen, and the room in front of it
        new(Throne - 13, -32, Throne + 13, 37, Deep, 13, 8),
        new(Throne - 5, 36, Throne + 5, 50, Deep, 1.5f, 2.4f)
    ];

    public static IReadOnlyList<Passage> Passages { get; } =
    [
        new("the crypt", "The Silent Crypt", (Ruins.Graveyard + new Vector2(5.6f, 0), -MathHelper.PiOver2), (new(Middle, 102), MathHelper.Pi)),
        new("the cave", "The Weeping Hollow", (Ruins.CaveMouth + new Vector2(2.6f, 0), MathHelper.PiOver2), (new(Middle - 24, 111), MathHelper.Pi)),
        // is the stair behind the keeper, which spares the long way back
        new("the graves", "The Silent Crypt", (Ruins.Graveyard + new Vector2(5.6f, 0), -MathHelper.PiOver2), (new(Middle + 10.6f, -14.2f), 0)),
        new("the hall of the Queen", "Hall of the Veil", (new(0, Castle.GateZ - 57.2f), 0), (new(Throne, 48), MathHelper.Pi))
    ];

    /// <summary>
    /// Gets the chests, each one with the direction of its front.
    /// </summary>
    public static IReadOnlyList<(Vector2 Place, float Heading)> Chests { get; } = [(new(Middle + 8.3f, 66), -MathHelper.PiOver2), (new(Middle - 94.3f, 13.5f), MathHelper.PiOver2),
        (new(Middle + 32, 47.5f), -MathHelper.PiOver2), (new(Middle - 80.5f, 99.5f), MathHelper.Pi)];

    public static bool Contains(float x)
    {
        return x > Edge;
    }

    public static bool Contains(Vector2 place)
    {
        return Contains(place.X);
    }

    /// <summary>
    /// Tells if a place belongs to the cave and not to the crypt.
    /// </summary>
    public static bool IsCave(Vector2 place)
    {
        return place.X < CaveSide && Contains(place) && !Rooms.Any(room => room.Contains(place));
    }

    public static bool IsThrone(Vector2 place)
    {
        return place.X > ThroneSide;
    }

    /// <summary>
    /// Gets the distance to the nearest rock, which is negative where a body can stand.
    /// </summary>
    public static float GetDistance(Vector2 place)
    {
        return MathF.Min(Rooms.Min(room => room.GetDistance(place)), GetCaveDistance(place));
    }

    public static float GetCaveDistance(Vector2 place)
    {
        var least = float.MaxValue;
        foreach (var ((from, first), (to, last)) in s_links)
        {
            var share = MathHelper.Clamp(Vector2.Dot(place - from, to - from) / (to - from).LengthSquared(), 0, 1);
            // stays narrow between two hollows, so that each one feels like a room
            var width = MathHelper.Lerp(MathF.Min(first, 3), MathF.Min(last, 3), share);
            least = MathF.Min(least, Vector2.Distance(place, Vector2.Lerp(from, to, share)) - width);
            least = MathF.Min(least, MathF.Min(Vector2.Distance(place, from) - first, Vector2.Distance(place, to) - last));
        }

        // roughens the walls, but leaves the masonry of the crypt alone
        return least + ((Noise.Get(place.X * 0.45f, place.Y * 0.45f) - 0.5f) * 1.5f * Land.Ease(CaveSide, CaveSide - 6, place.X));
    }

    public static float GetFloor(float x, float z)
    {
        if (x > ThroneSide)
        {
            // leads up to the throne by steps of half a meter, on the grid of the rooms
            return Deep + (DaisRise * MathHelper.Clamp(MathF.Floor((DaisFront - z) * 2) + 1, 0, DaisSteps));
        }

        if (x > CaveSide)
        {
            return MathHelper.Lerp(Deep, 0, MathHelper.Clamp((z - StairsBottom) / (StairsTop - StairsBottom), 0, 1));
        }

        if (x > Middle - 14 && z < 20)
        {
            return Deep;
        }

        var rough = ((Noise.Get(x * 0.13f, z * 0.13f) - 0.5f) * 1.8f) + ((Noise.Get(x * 0.5f, z * 0.5f) - 0.5f) * 0.35f);
        return Deep + (rough * Land.Ease(CaveSide - 1, CaveSide - 9, x)) + (3 * Land.Ease(74, 108, z)) - (4 * Land.Ease(Middle - 42, Middle - 82, x));
    }

    /// <summary>
    /// Gets the height over which the stone begins again.
    /// </summary>
    public static float GetCeiling(float x, float z)
    {
        var place = new Vector2(x, z);
        var rooms = Rooms.Where(room => room.Contains(place)).ToList();
        return rooms.Count > 0 ? rooms.Max(room => room.GetCeiling(x)) : GetFloor(x, z) + GetCaveHeight(place);
    }

    /// <summary>
    /// Gets how high the cave is: steep at its sides, and higher where it is wide.
    /// </summary>
    public static float GetCaveHeight(Vector2 place)
    {
        var depth = MathF.Max(0, -GetCaveDistance(place));
        var rough = (Noise.Get((place.X * 0.35f) + 20, place.Y * 0.35f) - 0.5f) * 2.2f;
        return (3.5f * MathF.Sqrt(MathF.Min(1, depth))) + (0.55f * MathF.Max(0, depth - 1)) + (rough * MathF.Min(1, depth));
    }

    /// <summary>
    /// Moves a round body out of the rock, along the shortest way.
    /// </summary>
    public static Vector2 PushIn(Vector2 place, float radius)
    {
        const float step = 0.05f;
        // tries some times, because a corner pushes from two sides
        for (var i = 0; i < 4; i++)
        {
            var over = GetDistance(place) + radius;
            if (over <= 0)
            {
                break;
            }

            var away = new Vector2(
                GetDistance(place - new Vector2(step, 0)) - GetDistance(place + new Vector2(step, 0)),
                GetDistance(place - new Vector2(0, step)) - GetDistance(place + new Vector2(0, step)));
            if (away.LengthSquared() < 1e-8f)
            {
                break;
            }

            place += Vector2.Normalize(away) * MathF.Min(over + 0.001f, 0.5f);
        }

        return place;
    }
}
