using Microsoft.Xna.Framework;

namespace FallenKeep;

/// <summary>
/// Holds what the knight cannot walk through, seen from above: round things, straight walls, and the small squares under a model.
/// </summary>
public sealed class Obstacles
{
    private readonly List<(Vector2 Center, float Radius)> _rounds = [];
    private readonly List<(Vector2 Low, Vector2 High)> _walls = [];
    private readonly List<(Vector2 Center, float Radius)> _ruins = [];
    private readonly List<(Vector2 Center, float Radius)> _ghosts = [];
    private readonly HashSet<(int X, int Z)> _cells = [];

    private const float CellSize = 0.3f;

    // is the part of a model that a body meets: it steps over what is lower, and walks under what is higher
    private const float StepHeight = 0.55f;
    private const float BodyHeight = 1.9f;

    /// <summary>
    /// Gets or sets if the next round things belong to a ruin. The trees and the rocks are drawn by lot without them,
    /// so that a new ruin never moves the rest of the land.
    /// </summary>
    public bool IsRuin { get; set; }

    public void AddRound(float x, float z, float radius)
    {
        (IsRuin ? _ruins : _rounds).Add((new Vector2(x, z), radius));
    }

    /// <summary>
    /// Remembers a rock or a tree that gave its place to a ruin. It stops nobody, but keeps its space from the next ones.
    /// </summary>
    public void AddGhost(float x, float z, float radius)
    {
        _ghosts.Add((new Vector2(x, z), radius));
    }

    /// <summary>
    /// Stops the knight at the triangles of a model that are as high as his body.
    /// </summary>
    public void AddModel(Vector3[] corners, ushort[] triangles)
    {
        for (var i = 0; i + 2 < triangles.Length; i += 3)
        {
            var (a, b, c) = (corners[triangles[i]], corners[triangles[i + 1]], corners[triangles[i + 2]]);
            var ground = Land.GetFloor(a.X, a.Z);
            if (MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) < ground + StepHeight - 1 || MathF.Min(a.Y, MathF.Min(b.Y, c.Y)) > ground + BodyHeight + 1)
            {
                continue;
            }

            // walks over the triangle with steps that are shorter than a square
            var steps = (int)(MathF.Max(Vector3.Distance(a, b), MathF.Max(Vector3.Distance(b, c), Vector3.Distance(c, a))) / (CellSize * 0.6f)) + 1;
            for (var j = 0; j <= steps; j++)
            {
                for (var k = 0; k <= steps - j; k++)
                {
                    var place = a + ((b - a) * j / steps) + ((c - a) * k / steps);
                    var height = place.Y - Land.GetFloor(place.X, place.Z);
                    if (height is > StepHeight and < BodyHeight)
                    {
                        _cells.Add(GetCell(new Vector2(place.X, place.Z)));
                    }
                }
            }
        }
    }

    public void AddWall(float x1, float z1, float x2, float z2)
    {
        _walls.Add((new Vector2(MathF.Min(x1, x2), MathF.Min(z1, z2)), new Vector2(MathF.Max(x1, x2), MathF.Max(z1, z2))));
    }

    /// <summary>
    /// Takes a wall away, such as a gate that opens.
    /// </summary>
    public void RemoveWall(float x1, float z1, float x2, float z2)
    {
        _walls.Remove((new Vector2(MathF.Min(x1, x2), MathF.Min(z1, z2)), new Vector2(MathF.Max(x1, x2), MathF.Max(z1, z2))));
    }

    public bool Contains(Vector2 place, float margin)
    {
        return Contains(_rounds, place, margin) || ContainsWall(place, margin) || ContainsRuin(place, margin) || (Depths.Contains(place) && Depths.GetDistance(place) > -margin);
    }

    /// <summary>
    /// Tells if a hill, a wall or a ruin stands between the eyes of two knights.
    /// </summary>
    public bool IsHidden(Vector2 from, Vector2 to)
    {
        const float step = 0.4f;
        const float eye = 1.7f;
        // looks over the small rocks and the graves
        const float least = 1.2f;
        var steps = (int)(Vector2.Distance(from, to) / step);
        var (first, last) = (Land.GetFloor(from.X, from.Y) + eye, Land.GetFloor(to.X, to.Y) + eye);
        for (var i = 1; i < steps; i++)
        {
            var share = i / (float)steps;
            var place = Vector2.Lerp(from, to, share);
            var isInRock = Depths.Contains(place) ? Depths.GetDistance(place) > 0 : Land.GetFloor(place.X, place.Y) > MathHelper.Lerp(first, last, share);
            if (isInRock || ContainsWall(place, 0) || FindCells(place, 0).Any()
                || _rounds.Concat(_ruins).Any(round => round.Radius > least && Vector2.DistanceSquared(place, round.Center) < round.Radius * round.Radius))
            {
                return true;
            }
        }

        return false;
    }

    public bool ContainsRuin(Vector2 place, float margin)
    {
        return Contains(_ruins, place, margin) || FindCells(place, margin).Any();
    }

    /// <summary>
    /// Tells if something would be there without the ruins.
    /// </summary>
    public bool ContainsWild(Vector2 place, float margin)
    {
        return Contains(_rounds, place, margin) || Contains(_ghosts, place, margin) || ContainsWall(place, margin);
    }

    /// <summary>
    /// Moves a round body out of everything that it touches, so that it slides along a wall.
    /// </summary>
    public Vector2 PushOut(Vector2 place, float radius)
    {
        foreach (var (center, size) in _rounds.Concat(_ruins))
        {
            var away = place - center;
            var distance = away.Length();
            if (distance < size + radius)
            {
                place = center + ((distance > 0.001f ? away / distance : Vector2.UnitY) * (size + radius));
            }
        }

        // begins with the closest square, because it alone gives the direction of a flat wall
        var start = place;
        var cells = FindCells(place, radius).OrderBy(cell => Vector2.DistanceSquared(start, Vector2.Clamp(start, cell.Low, cell.High)));
        foreach (var (low, high) in _walls.Concat(cells))
        {
            var closest = Vector2.Clamp(place, low, high);
            var away = place - closest;
            var distance = away.Length();
            if (distance >= radius)
            {
                continue;
            }

            if (distance > 0.001f)
            {
                place = closest + (away / distance * radius);
                continue;
            }

            // leaves a wall by its closest side when the middle of the body is already inside
            var (left, right, top, bottom) = (place.X - low.X, high.X - place.X, place.Y - low.Y, high.Y - place.Y);
            var least = MathF.Min(MathF.Min(left, right), MathF.Min(top, bottom));
            place = least == left ? place with { X = low.X - radius }
                : least == right ? place with { X = high.X + radius }
                : least == top ? place with { Y = low.Y - radius }
                : place with { Y = high.Y + radius };
        }

        return Depths.Contains(place) ? Depths.PushIn(place, radius) : place;
    }

    private static bool Contains(List<(Vector2 Center, float Radius)> rounds, Vector2 place, float margin)
    {
        return rounds.Exists(round => Vector2.DistanceSquared(place, round.Center) < (round.Radius + margin) * (round.Radius + margin));
    }

    private bool ContainsWall(Vector2 place, float margin)
    {
        return _walls.Exists(wall => Vector2.DistanceSquared(place, Vector2.Clamp(place, wall.Low, wall.High)) <= margin * margin);
    }

    private static (int X, int Z) GetCell(Vector2 place)
    {
        return ((int)MathF.Floor(place.X / CellSize), (int)MathF.Floor(place.Y / CellSize));
    }

    private IEnumerable<(Vector2 Low, Vector2 High)> FindCells(Vector2 place, float margin)
    {
        var (first, last) = (GetCell(place - new Vector2(margin)), GetCell(place + new Vector2(margin)));
        for (var x = first.X; x <= last.X; x++)
        {
            for (var z = first.Z; z <= last.Z; z++)
            {
                var low = new Vector2(x, z) * CellSize;
                var high = low + new Vector2(CellSize);
                if (_cells.Contains((x, z)) && Vector2.DistanceSquared(place, Vector2.Clamp(place, low, high)) <= margin * margin)
                {
                    yield return (low, high);
                }
            }
        }
    }
}
