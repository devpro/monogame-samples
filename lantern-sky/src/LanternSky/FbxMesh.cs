using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LanternSky;

/// <summary>
/// The triangles of a text FBX file with one mesh, for each of its materials. It reads the ship as its author saved it, without a content pipeline.
/// </summary>
public sealed class FbxMesh
{
    private FbxMesh(IReadOnlyList<VertexPositionNormalTexture[]> parts)
    {
        Parts = parts;
    }

    /// <summary>
    /// Gets the corners of the triangles, in the order of the materials.
    /// </summary>
    public IReadOnlyList<VertexPositionNormalTexture[]> Parts { get; }

    public static FbxMesh Parse(string text)
    {
        var places = ReadVectors(text, "Vertices");
        var normals = ReadVectors(text, "Normals");
        var spots = ReadNumbers(text, "UV");
        var spotIndexes = ReadNumbers(text, "UVIndex");
        var corners = ReadNumbers(text, "PolygonVertexIndex");
        var materials = ReadNumbers(text, "Materials");
        var parts = new List<List<VertexPositionNormalTexture>>();
        var (start, polygon) = (0, 0);
        for (var i = 0; i < corners.Length; i++)
        {
            // marks the last corner of a polygon by a number under zero
            if (corners[i] >= 0)
            {
                continue;
            }

            var material = (int)materials[Math.Min(polygon, materials.Length - 1)];
            while (parts.Count <= material)
            {
                parts.Add([]);
            }

            for (var next = start + 1; next < i; next++)
            {
                parts[material].AddRange([GetCorner(start), GetCorner(next), GetCorner(next + 1)]);
            }

            (start, polygon) = (i + 1, polygon + 1);
        }

        return new FbxMesh([.. parts.Select(part => part.ToArray())]);

        VertexPositionNormalTexture GetCorner(int corner)
        {
            var index = (int)corners[corner];
            index = index < 0 ? ~index : index;
            var spot = (int)spotIndexes[corner] * 2;
            // turns the image over, because FBX counts from its bottom
            return new VertexPositionNormalTexture(places[index], normals[index], new Vector2((float)spots[spot], 1 - (float)spots[spot + 1]));
        }
    }

    private static Vector3[] ReadVectors(string text, string name)
    {
        var numbers = ReadNumbers(text, name);
        return [.. Enumerable.Range(0, numbers.Length / 3).Select(i => new Vector3((float)numbers[i * 3], (float)numbers[(i * 3) + 1], (float)numbers[(i * 3) + 2]))];
    }

    private static double[] ReadNumbers(string text, string name)
    {
        var place = text.IndexOf($"{name}: *", StringComparison.Ordinal);
        var start = place < 0 ? -1 : text.IndexOf("a: ", place, StringComparison.Ordinal);
        var end = start < 0 ? -1 : text.IndexOf('}', start);
        if (end < 0)
        {
            throw new InvalidDataException($"The FBX file has no list '{name}'.");
        }

        return [.. text[(start + 3)..end].Split(',').Select(number => double.Parse(number, NumberStyles.Float, CultureInfo.InvariantCulture))];
    }
}
