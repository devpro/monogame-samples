using System.Collections.Concurrent;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;

namespace StardustSalvage;

/// <summary>
/// Breaks a robot into pieces of its own body, which fly, bounce on the ground, lie there for a moment and fade.
/// </summary>
public sealed class Wreck(GraphicsDevice device, Func<byte[]?, Texture2D> getTexture) : IDisposable
{
    private const int Most = 9;

    private readonly BasicEffect _effect = new(device) { LightingEnabled = true, TextureEnabled = true, FogEnabled = true };
    private readonly ConcurrentDictionary<GltfModel, int[][]> _cuts = [];
    private readonly List<Piece> _pieces = [];
    private readonly Random _random = new(5);

    public void Dispose()
    {
        Clear();
        _effect.Dispose();
    }

    public void Clear()
    {
        _pieces.ForEach(piece => piece.Dispose());
        _pieces.Clear();
    }

    /// <summary>
    /// Cuts the models before they are needed, because a cut takes longer than a frame.
    /// </summary>
    public void Prepare(IReadOnlyList<GltfModel> models)
    {
        models.AsParallel().ForAll(model => _cuts.GetOrAdd(model, Cut));

        // breaks a model once out of sight, because the first time takes longer
        Break(models[0], models[0].RestMatrices, Matrix.Identity, null, Vector3.Zero, 1);
        Clear();
    }

    /// <summary>
    /// Replaces a body by its pieces, in the pose that it has now.
    /// </summary>
    public void Break(GltfModel model, Matrix[] nodes, Matrix world, Func<ModelPart, Vector3>? paint, Vector3 push, float speed, IReadOnlySet<string>? hidden = null, Texture2D? cover = null)
    {
        var cuts = _cuts.GetOrAdd(model, Cut);
        var batches = new List<(int Piece, ModelPart Part, List<VertexPositionNormalTexture> Vertices)>();
        for (var i = 0; i < model.Parts.Count; i++)
        {
            var part = model.Parts[i];
            if (hidden is not null && (hidden.Contains(part.Name) || hidden.Contains(part.Material)))
            {
                continue;
            }

            var vertices = Place(part, nodes, world);
            var lists = new List<VertexPositionNormalTexture>?[Most];
            for (var j = 0; j + 2 < part.Indices.Length; j += 3)
            {
                var (a, b, c) = (vertices[part.Indices[j]], vertices[part.Indices[j + 1]], vertices[part.Indices[j + 2]]);
                if (Vector3.DistanceSquared(a.Position, b.Position) + Vector3.DistanceSquared(a.Position, c.Position) < 1e-8f)
                {
                    // leaves out what an animation hides by a size of zero
                    continue;
                }

                (lists[cuts[i][j / 3]] ??= []).AddRange([a, b, c]);
            }

            batches.AddRange(lists.Select((list, piece) => (piece, part, list!)).Where(batch => batch.Item3 is not null));
        }

        var middle = batches.SelectMany(batch => batch.Vertices).Aggregate(Vector3.Zero, (sum, vertex) => sum + vertex.Position) / batches.Sum(batch => batch.Vertices.Count);
        foreach (var group in batches.GroupBy(batch => batch.Piece))
        {
            _pieces.Add(CreatePiece([.. group.Select(batch => (batch.Part, batch.Vertices.ToArray()))], paint, middle, push, speed, cover));
        }
    }

    public void Update(Zone zone, float elapsed)
    {
        foreach (var piece in _pieces)
        {
            piece.Update(zone, elapsed);
        }

        _pieces.FindAll(piece => piece.IsGone).ForEach(piece => piece.Dispose());
        _pieces.RemoveAll(piece => piece.IsGone);
    }

    public void Draw(Matrix view, Matrix projection, Look look)
    {
        if (_pieces.Count == 0)
        {
            return;
        }

        (_effect.View, _effect.Projection) = (view, projection);
        (_effect.FogColor, _effect.FogStart, _effect.FogEnd) = (look.Horizon.ToVector3(), look.FogStart, look.FogEnd);
        _effect.AmbientLightColor = look.Ambient * 0.95f;
        _effect.DirectionalLight0.Enabled = true;
        _effect.DirectionalLight0.DiffuseColor = look.Sun * 1.35f;
        _effect.DirectionalLight0.Direction = Vector3.Normalize(look.SunWay);
        _effect.SpecularColor = Vector3.Zero;
        device.BlendState = BlendState.AlphaBlend;
        device.DepthStencilState = DepthStencilState.Default;
        device.RasterizerState = RasterizerState.CullNone;
        device.SamplerStates[0] = SamplerState.LinearWrap;
        foreach (var piece in _pieces)
        {
            _effect.World = Matrix.CreateFromQuaternion(piece.Turn) * Matrix.CreateTranslation(piece.Place);
            _effect.Alpha = piece.Alpha;
            foreach (var (buffer, texture, color) in piece.Skins)
            {
                (_effect.Texture, _effect.DiffuseColor) = (texture, color);
                device.SetVertexBuffer(buffer);
                foreach (var pass in _effect.CurrentTechnique.Passes)
                {
                    pass.Apply();
                    device.DrawPrimitives(PrimitiveType.TriangleList, 0, buffer.VertexCount / 3);
                }
            }
        }

        device.BlendState = BlendState.Opaque;
    }

    private static VertexPositionNormalTexture[] Place(ModelPart part, Matrix[] nodes, Matrix world)
    {
        var bones = part.Skin is { } skin ? [.. skin.Joints.Select((joint, i) => skin.InverseBinds[i] * nodes[joint] * world)] : new[] { nodes[part.Node] * world };
        return [.. part.Vertices.Select(vertex =>
        {
            var bone = bones[0];
            if (part.Skin is not null)
            {
                // divides by the sum, because the weights of some models do not add up to one
                var (joints, weights) = (vertex.Joints.ToVector4(), vertex.Weights / Vector4.Dot(vertex.Weights, Vector4.One));
                bone = (bones[(int)joints.X] * weights.X) + (bones[(int)joints.Y] * weights.Y) + (bones[(int)joints.Z] * weights.Z) + (bones[(int)joints.W] * weights.W);
            }

            return new VertexPositionNormalTexture(Vector3.Transform(vertex.Position, bone), Vector3.Normalize(Vector3.TransformNormal(vertex.Normal, bone)),
                vertex.TextureCoordinate);
        })];
    }

    /// <summary>
    /// Shares the triangles of a model between a few pieces. Follows the bones when there are enough of them, so that an arm stays an arm.
    /// </summary>
    private static int[][] Cut(GltfModel model)
    {
        var (centers, keys) = (new List<Vector3>(), new List<(int Part, int Triangle, int Bone)>());
        var rest = model.RestMatrices;
        for (var i = 0; i < model.Parts.Count; i++)
        {
            var part = model.Parts[i];
            var places = Place(part, rest, Matrix.Identity);
            for (var j = 0; j + 2 < part.Indices.Length; j += 3)
            {
                centers.Add((places[part.Indices[j]].Position + places[part.Indices[j + 1]].Position + places[part.Indices[j + 2]].Position) / 3);
                keys.Add((i, j / 3, part.Skin is { } skin ? skin.Joints[GetMainJoint(part.Vertices[part.Indices[j]])] : part.Node));
            }
        }

        var bones = keys.Select((key, i) => (key.Bone, Center: centers[i])).GroupBy(entry => entry.Bone)
            .ToDictionary(group => group.Key, group => group.Aggregate(Vector3.Zero, (sum, entry) => sum + entry.Center) / group.Count());
        // cuts by place when one bone holds most of the body
        var isByBone = bones.Count >= 6 && keys.GroupBy(key => key.Bone).Max(group => group.Count()) < keys.Count * 0.55f;
        var points = isByBone ? [.. bones.Values] : centers;
        var groups = Share(points);
        var ofBone = bones.Keys.Select((bone, i) => (bone, i)).ToDictionary(entry => entry.bone, entry => entry.i);
        var cuts = model.Parts.Select(part => new int[part.Indices.Length / 3]).ToArray();
        for (var i = 0; i < keys.Count; i++)
        {
            cuts[keys[i].Part][keys[i].Triangle] = groups[isByBone ? ofBone[keys[i].Bone] : i];
        }

        return cuts;
    }

    private static int GetMainJoint(ModelVertex vertex)
    {
        var (joints, weights) = (vertex.Joints.ToVector4(), vertex.Weights);
        var most = MathF.Max(MathF.Max(weights.X, weights.Y), MathF.Max(weights.Z, weights.W));
        return (int)(most == weights.X ? joints.X : most == weights.Y ? joints.Y : most == weights.Z ? joints.Z : joints.W);
    }

    /// <summary>
    /// Finds groups of points that are near each other.
    /// </summary>
    private static int[] Share(List<Vector3> points)
    {
        // starts with points that are far from each other, which gives pieces of a similar size
        var seeds = new List<Vector3> { points.MaxBy(point => point.Y) };
        while (seeds.Count < Math.Min(Most, points.Count))
        {
            seeds.Add(points.MaxBy(point => seeds.Min(seed => Vector3.DistanceSquared(seed, point))));
        }

        var groups = new int[points.Count];
        for (var round = 0; round < 6; round++)
        {
            for (var i = 0; i < points.Count; i++)
            {
                groups[i] = Enumerable.Range(0, seeds.Count).MinBy(seed => Vector3.DistanceSquared(seeds[seed], points[i]));
            }

            for (var seed = 0; seed < seeds.Count; seed++)
            {
                var members = points.Where((_, i) => groups[i] == seed).ToList();
                seeds[seed] = members.Count > 0 ? members.Aggregate(Vector3.Zero, (sum, point) => sum + point) / members.Count : seeds[seed];
            }
        }

        return groups;
    }

    private Piece CreatePiece(List<(ModelPart Part, VertexPositionNormalTexture[] Vertices)> skins, Func<ModelPart, Vector3>? paint, Vector3 middle, Vector3 push, float speed, Texture2D? cover)
    {
        var (min, max) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
        foreach (var vertex in skins.SelectMany(skin => skin.Vertices))
        {
            (min, max) = (Vector3.Min(min, vertex.Position), Vector3.Max(max, vertex.Position));
        }

        var (center, size) = ((min + max) / 2, max - min);
        var buffers = skins.Select(skin =>
        {
            var buffer = new VertexBuffer(device, VertexPositionNormalTexture.VertexDeclaration, skin.Vertices.Length, BufferUsage.WriteOnly);
            buffer.SetData(skin.Vertices.Select(vertex => vertex with { Position = vertex.Position - center }).ToArray());
            // turns the lights of the body off
            var color = skin.Part.Emissive == Vector3.Zero ? paint?.Invoke(skin.Part) ?? skin.Part.Color : skin.Part.Emissive * 0.25f;
            return (buffer, cover ?? getTexture(skin.Part.Image), color);
        }).ToList();
        var away = center - middle;
        away = away.LengthSquared() < 0.0001f ? Vector3.Up : Vector3.Normalize(away);
        var random = new Vector3(_random.NextSingle() - 0.5f, _random.NextSingle() - 0.5f, _random.NextSingle() - 0.5f);
        return new Piece(buffers)
        {
            Place = center,
            Radius = MathF.Max(0.04f, MathF.Min(size.X, MathF.Min(size.Y, size.Z)) * 0.42f),
            Speed = ((away with { Y = MathF.Abs(away.Y) * 0.6f }) * speed) + (push * speed * 0.8f) + (random * speed * 0.6f)
                + new Vector3(0, speed * (0.7f + (0.5f * _random.NextSingle())), 0),
            Axis = Vector3.Normalize(random + new Vector3(0.01f, 0.6f, 0)),
            Spin = 4 + (8 * _random.NextSingle())
        };
    }

    private sealed class Piece(List<(VertexBuffer Buffer, Texture2D Texture, Vector3 Color)> skins) : Shard, IDisposable
    {
        public List<(VertexBuffer Buffer, Texture2D Texture, Vector3 Color)> Skins { get; } = skins;

        public void Dispose()
        {
            Skins.ForEach(skin => skin.Buffer.Dispose());
        }
    }
}
