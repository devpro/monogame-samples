using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace WindyCity;

/// <summary>
/// Collects models that never move, such as parked cars and houses, and joins what shares an image into one mesh.
/// </summary>
public sealed partial class PropBuilder
{
    private readonly Dictionary<string, (byte[]? Image, MeshBuilder Mesh)> _groups = [];

    /// <summary>
    /// Gets the image of each group, or null for a plain color, with its triangles.
    /// </summary>
    public IEnumerable<(byte[]? Image, MeshBuilder Mesh)> Groups => _groups.Values;

    /// <summary>
    /// Tells if a part of a car is a window or the cover of a light.
    /// </summary>
    public static bool IsGlass(ModelPart part)
    {
        return part.Material.EndsWith("Transperent", StringComparison.Ordinal);
    }

    /// <summary>
    /// Tells if a part is a thin sheet with a badge or a number plate, whose image has holes.
    /// </summary>
    public static bool IsSticker(ModelPart part)
    {
        return part.Material.StartsWith("Carbadges", StringComparison.Ordinal) || part.Material.StartsWith("Numberplates", StringComparison.Ordinal);
    }

    /// <summary>
    /// Gets the axle to which a part belongs, as "F" for the front one, or null.
    /// </summary>
    public static string? FindWheel(ModelPart part)
    {
        var match = WheelName().Match(part.Name);
        return match.Success ? match.Groups[1].Value[..1] : null;
    }

    /// <summary>
    /// Gets the wheel to which a part belongs, as "FL" for the front left one, or null.
    /// </summary>
    public static string? FindWheel(ModelPart part, GltfModel model)
    {
        // looks at the place for the side, because some models give both rear wheels the same name
        return FindWheel(part) is not { } axle ? null : GetBox(part, model) is var box && box.Min.Z + box.Max.Z < 0 ? $"{axle}L" : $"{axle}R";
    }

    public static BoundingBox GetBox(ModelPart part, GltfModel model)
    {
        return BoundingBox.CreateFromPoints(part.Vertices.Select(vertex => Vector3.Transform(vertex.Position, model.RestMatrices[part.Node])));
    }

    /// <summary>
    /// Adds a parked car, whose model looks to +X.
    /// </summary>
    public void AddCar(string file, GltfModel model, Vector2 place, float height, float heading, Vector3 paint)
    {
        var world = Matrix.CreateRotationY(MathHelper.PiOver2 + heading) * Matrix.CreateTranslation(MeshBuilder.At(place, height));
        foreach (var part in model.Parts)
        {
            // leaves out what nobody sees from the road
            if (part.Name.Contains("Suspension", StringComparison.OrdinalIgnoreCase) || part.Name.Contains("Caliper", StringComparison.Ordinal))
            {
                continue;
            }

            var isGlass = IsGlass(part);
            // paints the windows dark, because the light that goes through would need an order of drawing
            var color = isGlass ? new Vector3(0.012f, 0.015f, 0.018f) : part.Image is null ? paint : Vector3.One;
            var style = MeshBuilder.Plain(isGlass ? 0.08f : part.Coat > 0 ? 0.22f : 0.6f, part.Coat > 0 ? 0.25f : 0);
            Add(file, part, isGlass, model.RestMatrices[part.Node] * world, color, style);
        }
    }

    public void Add(string file, ModelPart part, bool isPlain, Matrix world, Vector3 color, Vector4 style)
    {
        var image = isPlain ? null : part.Image;
        var key = image is null ? "" : $"{file}/{part.Material}";
        if (!_groups.TryGetValue(key, out var group))
        {
            _groups[key] = group = (image, new MeshBuilder());
        }

        group.Mesh.Add(part, world, new Color(MathF.Pow(color.X, 1 / 2.2f), MathF.Pow(color.Y, 1 / 2.2f), MathF.Pow(color.Z, 1 / 2.2f)), style);
    }

    [GeneratedRegex("_(?:Wheel|Caliper)[A-Za-z]*_(FL|FR|RL|RR)_")]
    private static partial Regex WheelName();
}
