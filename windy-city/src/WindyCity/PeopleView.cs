using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;
using SampleKit.Models;

namespace WindyCity;

/// <summary>
/// Draws the people of the pavements. A few bodies with many clothes give a crowd in which nobody looks the same.
/// </summary>
public sealed class PeopleView : IDisposable
{
    // takes the pose from a table, because the movement of a whole crowd costs too much for each picture
    private const int Frames = 24;

    // is the speed for which the walk of the models is made, in meters per second
    private const float ClipSpeed = 1.35f;

    private static readonly (string File, string Clip, float Height)[] s_bodies =
    [
        ("man", "Man", 1.79f), ("man_suit", "Man", 1.8f), ("woman_casual", "Female", 1.68f), ("woman_dress", "Female", 1.67f), ("woman_jacket", "Female", 1.69f), ("woman_top", "Female", 1.66f)
    ];

    private static readonly (Motion Motion, string Clip)[] s_clips = [(Motion.Walk, "Walk"), (Motion.Idle, "Idle"), (Motion.Clap, "Clapping"), (Motion.Run, "Run")];

    private static readonly Color[] s_tops =
    [
        new(58, 64, 78), new(118, 48, 46), new(142, 128, 104), new(64, 88, 74), new(178, 172, 160), new(44, 44, 48), new(88, 108, 138), new(168, 124, 62), new(104, 72, 98), new(122, 126, 130)
    ];

    private static readonly Color[] s_legs = [new(44, 52, 72), new(38, 38, 42), new(104, 94, 78), new(70, 74, 80), new(58, 70, 96)];
    private static readonly Color[] s_hairs = [new(34, 28, 26), new(70, 48, 34), new(112, 82, 52), new(152, 122, 78), new(128, 126, 124), new(50, 34, 28)];
    private static readonly Color[] s_skins = [new(222, 178, 146), new(196, 148, 114), new(158, 110, 80), new(112, 76, 56), new(84, 58, 46), new(208, 162, 128)];

    private readonly Body[] _bodies;
    private readonly Matrix[] _bones;

    public PeopleView(GraphicsDevice device, string folder)
    {
        _bodies = [.. s_bodies.Select(body => Load(device, GltfModel.Load(Path.Combine(folder, $"{body.File}.glb")), body.Clip, body.Height))];
        _bones = new Matrix[_bodies[0].Clips[Motion.Walk].Poses[0].Length];
    }

    /// <summary>
    /// Draws somebody with the technique that the effect has now.
    /// </summary>
    public void Draw(Effect effect, Person person, float ground)
    {
        var body = _bodies[person.Look % _bodies.Length];
        var (length, poses) = body.Clips[person.Motion];
        var pace = person.Motion == Motion.Walk ? person.Stride / ClipSpeed : 1;
        var frame = person.Moment * pace / length * Frames;
        var first = (int)frame;
        for (var i = 0; i < _bones.Length; i++)
        {
            _bones[i] = Matrix.Lerp(poses[first % Frames][i], poses[(first + 1) % Frames][i], frame - first);
        }

        // takes other digits of the number for each choice, so that the same coat comes with any hair
        var look = person.Look;
        var isSuit = body == _bodies[1];
        effect.Parameters["TopDye"].SetValue(Dye(isSuit ? s_legs[look / 7 % 2] : s_tops[look / 7 % s_tops.Length]));
        effect.Parameters["LegsDye"].SetValue(Dye(isSuit ? s_legs[look / 7 % 2] : s_legs[look / 83 % s_legs.Length]));
        effect.Parameters["HairDye"].SetValue(Dye(s_hairs[look / 431 % s_hairs.Length]));
        effect.Parameters["SkinDye"].SetValue(Dye(s_skins[look / 2593 % s_skins.Length]));
        effect.Parameters["Bones"].SetValue(_bones);
        // turns the body, which looks to +Z, to the way it walks
        effect.Parameters["World"].SetValue(
            Matrix.CreateScale(body.Scale * (0.95f + (look % 11 * 0.01f))) * Matrix.CreateRotationY(MathHelper.Pi + person.Heading) * Matrix.CreateTranslation(MeshBuilder.At(person.Position, ground)));
        effect.CurrentTechnique.Passes[0].Apply();
        body.Mesh.Draw();
    }

    public void Dispose()
    {
        foreach (var body in _bodies)
        {
            body.Mesh.Dispose();
        }
    }

    private static Vector3 Dye(Color color)
    {
        var light = color.ToVector3();
        return new Vector3(MathF.Pow(light.X, 2.2f), MathF.Pow(light.Y, 2.2f), MathF.Pow(light.Z, 2.2f));
    }

    /// <summary>
    /// Joins the parts of a body into one mesh, because each part would cost as much as a whole body.
    /// </summary>
    private static Body Load(GraphicsDevice device, GltfModel model, string prefix, float height)
    {
        var vertices = new List<PersonVertex>();
        var indices = new List<int>();
        foreach (var part in model.Parts)
        {
            var first = vertices.Count;
            var color = new Color(MathF.Pow(part.Color.X, 1 / 2.2f), MathF.Pow(part.Color.Y, 1 / 2.2f), MathF.Pow(part.Color.Z, 1 / 2.2f)) { A = (byte)(FindDye(part.Material) * 50) };
            vertices.AddRange(part.Vertices.Select(vertex => new PersonVertex(vertex.Position, vertex.Normal, color, vertex.Joints, vertex.Weights)));
            indices.AddRange(part.Indices.Select(index => first + index));
        }

        var skin = model.Parts[0].Skin!;
        var clips = s_clips.ToDictionary(clip => clip.Motion, clip =>
        {
            var found = model.GetClip(model.FindClip($"{prefix}_{clip.Clip}"));
            return (found.Duration, Enumerable.Range(0, Frames).Select(frame =>
            {
                NodeTransform[] pose = [.. model.Nodes.Select(node => node.Rest)];
                found.Apply(found.Duration * frame / Frames, pose);
                var matrices = model.ComputeMatrices(pose);
                return skin.Joints.Select((joint, i) => skin.InverseBinds[i] * matrices[joint]).ToArray();
            }).ToArray());
        });
        // measures the body as it stands, because the model alone has another size than with its bones
        var stand = clips[Motion.Idle].Item2[0];
        var heights = vertices.Select(vertex =>
        {
            var joints = vertex.Joints.ToVector4();
            return (Vector3.Transform(vertex.Position, stand[(int)joints.X]).Y * vertex.Weights.X) + (Vector3.Transform(vertex.Position, stand[(int)joints.Y]).Y * vertex.Weights.Y)
                + (Vector3.Transform(vertex.Position, stand[(int)joints.Z]).Y * vertex.Weights.Z) + (Vector3.Transform(vertex.Position, stand[(int)joints.W]).Y * vertex.Weights.W);
        }).ToArray();
        var vertexBuffer = new VertexBuffer(device, typeof(PersonVertex), vertices.Count, BufferUsage.WriteOnly);
        var indexBuffer = new IndexBuffer(device, IndexElementSize.ThirtyTwoBits, indices.Count, BufferUsage.WriteOnly);
        vertexBuffer.SetData(vertices.ToArray());
        indexBuffer.SetData(indices.ToArray());
        return new Body(new Mesh(vertexBuffer, indexBuffer, default), clips, height / (heights.Max() - heights.Min()));
    }

    /// <summary>
    /// Finds which of the changing colors a material takes, or 0 for its own one.
    /// </summary>
    private static int FindDye(string material)
    {
        return material switch
        {
            "Shirt" or "Jacket" or "LightJacket" or "Dress" => 1,
            "Pants" => 2,
            "Hair" or "HairBase" or "Eyebrows" => 3,
            "Skin" => 4,
            _ => 0
        };
    }

    private sealed record Body(Mesh Mesh, Dictionary<Motion, (float Length, Matrix[][] Poses)> Clips, float Scale);

    private readonly record struct PersonVertex(Vector3 Position, Vector3 Normal, Color Color, Byte4 Joints, Vector4 Weights) : IVertexType
    {
        private static readonly VertexDeclaration s_declaration = new(
            new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
            new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0),
            new VertexElement(24, VertexElementFormat.Color, VertexElementUsage.Color, 0),
            new VertexElement(28, VertexElementFormat.Byte4, VertexElementUsage.BlendIndices, 0),
            new VertexElement(32, VertexElementFormat.Vector4, VertexElementUsage.BlendWeight, 0));

        VertexDeclaration IVertexType.VertexDeclaration => s_declaration;
    }
}
