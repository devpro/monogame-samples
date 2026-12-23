using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace SampleKit.Models;

/// <summary>
/// The vertex that <see cref="SkinnedEffect"/> expects: each one follows up to four joints.
/// </summary>
public readonly record struct ModelVertex(
    Vector3 Position, Vector3 Normal, Vector2 TextureCoordinate, Byte4 Joints, Vector4 Weights) : IVertexType
{
    private static readonly VertexDeclaration s_declaration = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
        new VertexElement(24, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
        new VertexElement(32, VertexElementFormat.Byte4, VertexElementUsage.BlendIndices, 0),
        new VertexElement(36, VertexElementFormat.Vector4, VertexElementUsage.BlendWeight, 0));

    VertexDeclaration IVertexType.VertexDeclaration => s_declaration;
}
