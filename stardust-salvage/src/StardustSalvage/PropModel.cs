using System.Globalization;
using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace StardustSalvage;

/// <summary>
/// The colored triangles of a thing that dresses a world. It stands on the ground, in its middle.
/// The packs of these models have plain colors, so a whole world of them fits in one mesh.
/// </summary>
public sealed class PropModel
{
    private PropModel(List<Face> faces)
    {
        var (min, max) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
        foreach (var face in faces)
        {
            min = Vector3.Min(min, Vector3.Min(face.A, Vector3.Min(face.B, face.C)));
            max = Vector3.Max(max, Vector3.Max(face.A, Vector3.Max(face.B, face.C)));
        }

        var foot = new Vector3((min.X + max.X) / 2, min.Y, (min.Z + max.Z) / 2);
        Faces = [.. faces.Select(face => new Face(face.A - foot, face.B - foot, face.C - foot, face.Color))];
        Size = max - min;
    }

    public IReadOnlyList<Face> Faces { get; }

    public Vector3 Size { get; }

    /// <summary>
    /// Finds a model by its name in the folders of the packs.
    /// </summary>
    public static PropModel Load(string folder, string name)
    {
        var path = Path.Combine(folder, "space", $"{name}.obj");
        return new PropModel(File.Exists(path) ? ReadObj(path) : ReadGltf(Path.Combine(folder, "nature", $"{name}.glb")));
    }

    private static List<Face> ReadGltf(string path)
    {
        var model = GltfModel.Load(path);
        var faces = new List<Face>();
        foreach (var part in model.Parts)
        {
            var matrix = model.RestMatrices[part.Node];
            for (var i = 0; i + 2 < part.Indices.Length; i += 3)
            {
                faces.Add(new(Get(i), Get(i + 1), Get(i + 2), part.Color));
            }

            Vector3 Get(int index)
            {
                return Vector3.Transform(part.Vertices[part.Indices[index]].Position, matrix);
            }
        }

        return faces;
    }

    private static List<Face> ReadObj(string path)
    {
        var colors = ReadColors(Path.ChangeExtension(path, ".mtl"));
        var (points, faces, color) = (new List<Vector3>(), new List<Face>(), Vector3.One);
        foreach (var line in File.ReadLines(path))
        {
            var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            switch (words.FirstOrDefault())
            {
                case "v":
                    points.Add(ReadVector(words));
                    break;
                case "usemtl":
                    color = colors.GetValueOrDefault(words[1], Vector3.One);
                    break;
                case "f":
                    // cuts a face with many corners into triangles
                    var corners = words.Skip(1).Select(word => points[int.Parse(word.Split('/')[0], CultureInfo.InvariantCulture) - 1]).ToList();
                    for (var i = 1; i + 1 < corners.Count; i++)
                    {
                        faces.Add(new(corners[0], corners[i], corners[i + 1], color));
                    }

                    break;
            }
        }

        return faces;
    }

    private static Dictionary<string, Vector3> ReadColors(string path)
    {
        var (colors, name) = (new Dictionary<string, Vector3>(), "");
        foreach (var words in File.ReadLines(path).Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)))
        {
            if (words.FirstOrDefault() == "newmtl")
            {
                name = words[1];
            }
            else if (words.FirstOrDefault() == "Kd")
            {
                colors[name] = ReadVector(words);
            }
        }

        return colors;
    }

    private static Vector3 ReadVector(string[] words)
    {
        return new Vector3(float.Parse(words[1], CultureInfo.InvariantCulture), float.Parse(words[2], CultureInfo.InvariantCulture), float.Parse(words[3], CultureInfo.InvariantCulture));
    }

    public readonly record struct Face(Vector3 A, Vector3 B, Vector3 C, Vector3 Color);
}
