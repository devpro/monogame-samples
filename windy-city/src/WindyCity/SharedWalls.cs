using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// The walls of a building, or of a part of one.
/// </summary>
public sealed record Block(IReadOnlyList<Vector2> Outline, float Base, float Height);

/// <summary>
/// A part of a wall that is drawn. The first two numbers are in meters along the wall.
/// </summary>
public readonly record struct WallPiece(float From, float To, float Low, float High);

/// <summary>
/// Finds the walls that several parts of a building have in common.
/// The map often draws a tower and its lower floors on the same line, and two walls at one place flicker.
/// </summary>
public sealed class SharedWalls
{
    // is how near two walls are, in meters, before the depth of a far pixel mixes them up
    private const float Near = 0.2f;

    private readonly (Block Block, Vector2 Low, Vector2 High, float Turn)[] _blocks;
    // holds the higher blocks that touch each block
    private readonly int[][] _above;

    public SharedWalls(IReadOnlyList<Block> blocks)
    {
        _blocks = [.. blocks.Select(block => (block, block.Outline.Aggregate(Vector2.Min), block.Outline.Aggregate(Vector2.Max), Polygon.GetArea(block.Outline)))];
        _above = [.. Enumerable.Range(0, _blocks.Length).Select(number => Enumerable.Range(0, _blocks.Length).Where(i => IsAbove(i, number) && IsTouching(_blocks[i], _blocks[number])).ToArray())];
    }

    /// <summary>
    /// Gets what is left of a wall, once the higher blocks have taken what they cover.
    /// The wall goes the way of an outline with a positive area.
    /// </summary>
    public List<WallPiece> GetPieces(int number, Vector2 from, Vector2 to, float low, float high)
    {
        var length = Vector2.Distance(from, to);
        var way = (to - from) / length;
        List<WallPiece> pieces = [new(0, length, low, high)];
        foreach (var i in _above[number])
        {
            var other = _blocks[i];
            foreach (var (start, end) in FindCovers(other.Block.Outline, other.Turn, from, way, length))
            {
                pieces = [.. pieces.SelectMany(piece => Cut(piece, new(start, end, other.Block.Base, other.Block.Height)))];
            }
        }

        return pieces;
    }

    private static IEnumerable<(float Start, float End)> FindCovers(IReadOnlyList<Vector2> outline, float turn, Vector2 from, Vector2 way, float length)
    {
        var side = new Vector2(-way.Y, way.X);
        for (var i = 0; i < outline.Count; i++)
        {
            var (a, b) = (outline[i] - from, outline[(i + 1) % outline.Count] - from);
            if (turn < 0)
            {
                (a, b) = (b, a);
            }

            var (start, end) = (MathF.Max(0, Vector2.Dot(a, way)), MathF.Min(length, Vector2.Dot(b, way)));
            // keeps a wall that looks the other way, such as the one of a neighbour
            if (end - start < 0.05f)
            {
                continue;
            }

            // measures where the walls meet, because a long one that is a little crooked is far away at its ends
            var (low, high) = (Vector2.Dot(a, way), Vector2.Dot(b, way));
            var first = Vector2.Dot(Vector2.Lerp(a, b, (start - low) / (high - low)), side);
            var last = Vector2.Dot(Vector2.Lerp(a, b, (end - low) / (high - low)), side);
            if (MathF.Abs(first) < Near && MathF.Abs(last) < Near)
            {
                yield return (start, end);
            }
        }
    }

    private static IEnumerable<WallPiece> Cut(WallPiece piece, WallPiece hole)
    {
        var (from, to) = (MathF.Max(piece.From, hole.From), MathF.Min(piece.To, hole.To));
        var (low, high) = (MathF.Max(piece.Low, hole.Low), MathF.Min(piece.High, hole.High));
        if (from >= to || low >= high)
        {
            return [piece];
        }

        WallPiece[] rest = [piece with { To = from }, piece with { From = to }, new(from, to, piece.Low, low), new(from, to, high, piece.High)];
        return rest.Where(part => part.To - part.From > 0.01f && part.High - part.Low > 0.01f);
    }

    private static bool IsTouching((Block Block, Vector2 Low, Vector2 High, float Turn) one, (Block Block, Vector2 Low, Vector2 High, float Turn) two)
    {
        return one.Low.X < two.High.X + Near && two.Low.X < one.High.X + Near && one.Low.Y < two.High.Y + Near && two.Low.Y < one.High.Y + Near
            && one.Block.Base < two.Block.Height && two.Block.Base < one.Block.Height;
    }

    // gives a wall to the higher block, so that its windows go down in one line
    private bool IsAbove(int one, int two)
    {
        var (a, b) = (_blocks[one].Block.Height, _blocks[two].Block.Height);
        return a > b || (a == b && one < two);
    }
}
