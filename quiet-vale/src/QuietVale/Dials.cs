using Microsoft.Xna.Framework;

namespace QuietVale;

/// <summary>
/// A sun dial with its mirrors. The light goes from the glass to the first mirror, then from each mirror to the next one, and to the crystal at last.
/// </summary>
public sealed record Dial(string Name, Vector2 Center, Vector2 Glass, IReadOnlyList<Vector2> Mirrors, IReadOnlyList<int> Turns, Vector2 Crystal)
{
    private const float FreeLength = 7;

    /// <summary>
    /// Gets the ways in which a mirror can look: north, east, south and west.
    /// </summary>
    public static readonly Vector2[] Ways = [new(0, -1), new(1, 0), new(0, 1), new(-1, 0)];

    public string GetMirror(int index)
    {
        return $"{Name} {index}";
    }

    /// <summary>
    /// Follows the light over the mirrors. Tells where it goes, how many mirrors it touches, and if it reaches the crystal.
    /// </summary>
    public (IReadOnlyList<Vector2> Points, int Lit, bool IsDone) Trace(IReadOnlyList<int> turns)
    {
        var points = new List<Vector2> { Glass };
        for (var i = 0; i < Mirrors.Count; i++)
        {
            points.Add(Mirrors[i]);
            var next = i + 1 < Mirrors.Count ? Mirrors[i + 1] : Crystal;
            var way = Ways[turns[i]];
            if (Vector2.Distance(Vector2.Normalize(next - Mirrors[i]), way) > 0.01f)
            {
                points.Add(Mirrors[i] + (way * FreeLength));
                return (points, i + 1, false);
            }
        }

        points.Add(Crystal);
        return (points, Mirrors.Count, true);
    }
}

public static class Dials
{
    /// <summary>
    /// Gets the dials, from the easy one to the longest one.
    /// </summary>
    public static IReadOnlyList<Dial> All { get; } =
    [
        Place("Dial of the pools", new Vector2(48, 8), new(-5, 3), [new(1, 3)], [2], new(1, -4)),
        Place("Dial of the grove", new Vector2(-45, 16), new(-6, 4), [new(0, 4), new(0, -4)], [1, 3], new(6, -4)),
        Place("Dial of the garden", new Vector2(-32, -42), new(-7, -4), [new(-1, -4), new(-1, 4), new(6, 4)], [3, 0, 2], new(6, -4))
    ];

    public static Dial? Find(string mirror)
    {
        return All.FirstOrDefault(dial => mirror.StartsWith(dial.Name, StringComparison.Ordinal));
    }

    private static Dial Place(string name, Vector2 center, Vector2 glass, Vector2[] mirrors, int[] turns, Vector2 crystal)
    {
        return new Dial(name, center, center + glass, [.. mirrors.Select(mirror => center + mirror)], turns, center + crystal);
    }
}
