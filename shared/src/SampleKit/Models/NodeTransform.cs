using Microsoft.Xna.Framework;

namespace SampleKit.Models;

public readonly record struct NodeTransform(Vector3 Translation, Quaternion Rotation, Vector3 Scale)
{
    public static NodeTransform Lerp(in NodeTransform from, in NodeTransform to, float amount)
    {
        return new NodeTransform(
            Vector3.Lerp(from.Translation, to.Translation, amount),
            Quaternion.Slerp(from.Rotation, to.Rotation, amount),
            Vector3.Lerp(from.Scale, to.Scale, amount));
    }

    public Matrix ToMatrix()
    {
        return Matrix.CreateScale(Scale) * Matrix.CreateFromQuaternion(Rotation) * Matrix.CreateTranslation(Translation);
    }
}
