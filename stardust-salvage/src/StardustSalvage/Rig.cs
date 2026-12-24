using Microsoft.Xna.Framework;
using SampleKit.Models;

namespace StardustSalvage;

/// <summary>
/// A model with a chosen size, which stands on the ground and looks at -Z. The packs use very different units.
/// </summary>
public sealed class Rig
{
    private readonly Matrix _fit;

    /// <summary>
    /// Loads a model, and gives its largest side or its height a size. A model with an axis keeps its own center and is measured by its width.
    /// </summary>
    public Rig(string path, float size, bool isHeight = true, float turn = MathHelper.Pi, bool isCentered = false, string? pose = null, bool hasAxis = false)
    {
        Model = GltfModel.Load(path);
        // measures the model as it stands in the game, because the rest pose can lie down
        var nodes = pose is null ? Model.RestMatrices : new Animator(Model, pose).Matrices;
        var (min, max) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
        foreach (var part in Model.Parts)
        {
            foreach (var vertex in part.Vertices)
            {
                var place = Place(part, vertex, nodes);
                (min, max) = (Vector3.Min(min, place), Vector3.Max(max, place));
            }
        }

        var sides = max - min;
        Scale = size / (isHeight ? sides.Y : hasAxis ? sides.X : MathF.Max(sides.X, sides.Z));
        var foot = new Vector3(hasAxis ? 0 : (min.X + max.X) / 2, isCentered ? (min.Y + max.Y) / 2 : min.Y, hasAxis ? 0 : (min.Z + max.Z) / 2);
        _fit = Matrix.CreateTranslation(-foot) * Matrix.CreateScale(Scale) * Matrix.CreateRotationY(turn);
    }

    public GltfModel Model { get; }

    public float Scale { get; }

    public Matrix GetWorld(Vector3 position, float heading, float size = 1)
    {
        return _fit * Matrix.CreateScale(size) * Matrix.CreateRotationY(heading) * Matrix.CreateTranslation(position);
    }

    public Matrix GetWorld(Matrix world)
    {
        return _fit * world;
    }

    private static Vector3 Place(ModelPart part, ModelVertex vertex, Matrix[] nodes)
    {
        if (part.Skin is not { } skin)
        {
            return Vector3.Transform(vertex.Position, nodes[part.Node]);
        }

        var joints = vertex.Joints.ToVector4();
        return (Follow((int)joints.X) * vertex.Weights.X) + (Follow((int)joints.Y) * vertex.Weights.Y)
            + (Follow((int)joints.Z) * vertex.Weights.Z) + (Follow((int)joints.W) * vertex.Weights.W);

        Vector3 Follow(int joint)
        {
            return Vector3.Transform(vertex.Position, skin.InverseBinds[joint] * nodes[skin.Joints[joint]]);
        }
    }
}
