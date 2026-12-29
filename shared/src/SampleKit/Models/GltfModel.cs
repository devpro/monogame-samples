using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace SampleKit.Models;

public sealed record ModelNode(string Name, int Parent, NodeTransform Rest);

public sealed record ModelSkin(int[] Joints, Matrix[] InverseBinds);

/// <summary>
/// The triangles of one mesh that share a material. A part without a skin follows its node.
/// </summary>
public sealed record ModelPart(
    string Name, int Node, ModelSkin? Skin, ModelVertex[] Vertices, ushort[] Indices, byte[]? Image, Vector3 Color, Vector3 Emissive,
    string Material = "")
{
    /// <summary>
    /// Gets how much the surface is a metal, from 0 to 1. Only a renderer with reflections uses it, and the three next values.
    /// </summary>
    public float Metallic { get; init; } = 1;

    public float Roughness { get; init; } = 1;

    /// <summary>
    /// Gets the image of the two values above, or null: green multiplies the roughness, and blue the metal.
    /// </summary>
    public byte[]? Shine { get; init; }

    /// <summary>
    /// Gets the image of the small relief of the surface, or null.
    /// </summary>
    public byte[]? Relief { get; init; }

    /// <summary>
    /// Gets how much varnish covers the surface, as on the paint of a car.
    /// </summary>
    public float Coat { get; init; }

    /// <summary>
    /// Gets how much light goes through the surface, as through a window.
    /// </summary>
    public float Transmission { get; init; }
}

/// <summary>
/// Reads a glTF 2.0 file, without a graphics device.
/// Covers what the models of the samples use: float attributes, parts up to 65536 vertices and linear animations.
/// </summary>
public sealed class GltfModel
{
    private const uint BinaryMagic = 0x46546C67;
    private const int UnsignedByte = 5121;
    private const int UnsignedShort = 5123;
    private const int UnsignedInt = 5125;
    private const string OldMaterial = "KHR_materials_pbrSpecularGlossiness";

    private static readonly JsonElement s_empty = JsonDocument.Parse("{}").RootElement;

    private readonly JsonElement _root;
    private readonly byte[][] _buffers;
    private readonly string _folder;
    private readonly int[] _parentFirst;
    private readonly Dictionary<string, ModelClip> _clips = [];
    private readonly Dictionary<int, byte[]> _images = [];

    private GltfModel(JsonElement root, byte[]? binary, string folder)
    {
        _root = root;
        _folder = folder;
        _buffers =
        [
            .. root.GetProperty("buffers").EnumerateArray().Select(buffer =>
                buffer.TryGetProperty("uri", out var uri) ? File.ReadAllBytes(Path.Combine(folder, uri.GetString()!)) : binary!)
        ];
        Nodes = ReadNodes();
        _parentFirst = [.. Enumerable.Range(0, Nodes.Count).OrderBy(CountParents)];
        RestMatrices = ComputeMatrices([.. Nodes.Select(node => node.Rest)]);
        Parts = [.. ReadParts()];
    }

    public IReadOnlyList<ModelNode> Nodes { get; }

    public IReadOnlyList<ModelPart> Parts { get; }

    public Matrix[] RestMatrices { get; }

    public static GltfModel Load(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var folder = Path.GetDirectoryName(path)!;
        if (BitConverter.ToUInt32(bytes) != BinaryMagic)
        {
            return new GltfModel(JsonDocument.Parse(bytes).RootElement, null, folder);
        }

        // reads the two chunks of a .glb file: the JSON, then the binary buffer
        var length = BitConverter.ToInt32(bytes, 12);
        var json = JsonDocument.Parse(Encoding.UTF8.GetString(bytes, 20, length)).RootElement;
        return new GltfModel(json, bytes[(28 + length)..], folder);
    }

    public int FindNode(string name)
    {
        for (var i = 0; i < Nodes.Count; i++)
        {
            if (Nodes[i].Name == name)
            {
                return i;
            }
        }

        throw new ArgumentException($"The model has no node {name}");
    }

    /// <summary>
    /// Gets an animation. It is read on the first call, because a character has many and a game uses few.
    /// </summary>
    public ModelClip GetClip(string name)
    {
        if (!_clips.TryGetValue(name, out var clip))
        {
            clip = ReadClip(name);
            _clips[name] = clip;
        }

        return clip;
    }

    /// <summary>
    /// Finds the full name of an animation from its end, because some files put the name of the skeleton before it.
    /// </summary>
    public string FindClip(string name)
    {
        return _root.GetProperty("animations").EnumerateArray().Select(animation => animation.GetProperty("name").GetString()!)
            .First(full => full == name || full.EndsWith($"|{name}", StringComparison.Ordinal));
    }

    /// <summary>
    /// Places every node in the space of the model.
    /// </summary>
    public Matrix[] ComputeMatrices(NodeTransform[] pose)
    {
        var matrices = new Matrix[pose.Length];
        foreach (var node in _parentFirst)
        {
            var parent = Nodes[node].Parent;
            matrices[node] = parent < 0 ? pose[node].ToMatrix() : pose[node].ToMatrix() * matrices[parent];
        }

        return matrices;
    }

    private static Vector3 ReadColor(JsonElement material, string name, Vector3 fallback)
    {
        return material.TryGetProperty(name, out var value)
            ? new Vector3(value[0].GetSingle(), value[1].GetSingle(), value[2].GetSingle())
            : fallback;
    }

    private static float[] ReadNumbers(JsonElement element, string name, float[] fallback)
    {
        return element.TryGetProperty(name, out var value) ? [.. value.EnumerateArray().Select(number => number.GetSingle())] : fallback;
    }

    private static float ReadNumber(JsonElement element, string name, float fallback)
    {
        return element.TryGetProperty(name, out var value) ? value.GetSingle() : fallback;
    }

    private static float ReadLayer(JsonElement material, string extension, string name)
    {
        return material.TryGetProperty("extensions", out var extensions) && extensions.TryGetProperty(extension, out var layer) ? ReadNumber(layer, name, 0) : 0;
    }

    /// <summary>
    /// Applies the KHR_texture_transform extension, which places the coordinates in the image.
    /// </summary>
    private static void MoveTexture(ModelVertex[] vertices, JsonElement texture)
    {
        if (!texture.TryGetProperty("extensions", out var extensions) || !extensions.TryGetProperty("KHR_texture_transform", out var transform))
        {
            return;
        }

        if (transform.TryGetProperty("rotation", out var rotation) && rotation.GetSingle() != 0)
        {
            throw new NotSupportedException("A texture must not be turned");
        }

        var offset = ReadNumbers(transform, "offset", [0, 0]);
        var scale = ReadNumbers(transform, "scale", [1, 1]);
        for (var i = 0; i < vertices.Length; i++)
        {
            var coordinate = vertices[i].TextureCoordinate;
            vertices[i] = vertices[i] with
            {
                TextureCoordinate = new Vector2((coordinate.X * scale[0]) + offset[0], (coordinate.Y * scale[1]) + offset[1])
            };
        }
    }

    /// <summary>
    /// Gives each vertex the direction of its triangle, as glTF asks for a file without normals.
    /// </summary>
    private static Vector3[] ComputeNormals(Vector3[] positions, ushort[] indices)
    {
        var normals = new Vector3[positions.Length];
        for (var i = 0; i + 2 < indices.Length; i += 3)
        {
            var (a, b, c) = (positions[indices[i]], positions[indices[i + 1]], positions[indices[i + 2]]);
            var normal = Vector3.Cross(b - a, c - a);
            normals[indices[i]] = normals[indices[i + 1]] = normals[indices[i + 2]] = normal == Vector3.Zero ? Vector3.Up : Vector3.Normalize(normal);
        }

        return normals;
    }

    private static bool IsMove(JsonElement channel)
    {
        return channel.GetProperty("target").GetProperty("path").GetString() != "weights";
    }

    private int CountParents(int node)
    {
        var count = 0;
        for (var parent = Nodes[node].Parent; parent >= 0; parent = Nodes[parent].Parent)
        {
            count++;
        }

        return count;
    }

    private List<ModelNode> ReadNodes()
    {
        var elements = _root.GetProperty("nodes").EnumerateArray().ToList();
        var parents = Enumerable.Repeat(-1, elements.Count).ToArray();
        for (var i = 0; i < elements.Count; i++)
        {
            if (elements[i].TryGetProperty("children", out var children))
            {
                foreach (var child in children.EnumerateArray())
                {
                    parents[child.GetInt32()] = i;
                }
            }
        }

        return
        [
            .. elements.Select((element, i) =>
            {
                var nodeName = element.TryGetProperty("name", out var name) ? name.GetString()! : "";
                // replaces the three other values, as glTF allows
                if (element.TryGetProperty("matrix", out _))
                {
                    var m = ReadNumbers(element, "matrix", []);
                    var matrix = new Matrix(m[0], m[1], m[2], m[3], m[4], m[5], m[6], m[7], m[8], m[9], m[10], m[11], m[12], m[13], m[14], m[15]);
                    var isMirrored = matrix.Determinant() < 0;
                    if (isMirrored)
                    {
                        // turns the mirror back first, because a rotation cannot hold it
                        (matrix.M11, matrix.M12, matrix.M13) = (-matrix.M11, -matrix.M12, -matrix.M13);
                    }

                    var size = new Vector3(matrix.Right.Length(), matrix.Up.Length(), matrix.Backward.Length());
                    var place = matrix.Translation;
                    var turn = Quaternion.CreateFromRotationMatrix(new Matrix(
                        new Vector4(matrix.Right / size.X, 0), new Vector4(matrix.Up / size.Y, 0), new Vector4(matrix.Backward / size.Z, 0), Vector4.UnitW));
                    return new ModelNode(nodeName, parents[i], new NodeTransform(place, turn, isMirrored ? size * new Vector3(-1, 1, 1) : size));
                }

                var translation = ReadNumbers(element, "translation", [0, 0, 0]);
                var rotation = ReadNumbers(element, "rotation", [0, 0, 0, 1]);
                var scale = ReadNumbers(element, "scale", [1, 1, 1]);
                return new ModelNode(nodeName, parents[i], new NodeTransform(
                    new Vector3(translation[0], translation[1], translation[2]),
                    new Quaternion(rotation[0], rotation[1], rotation[2], rotation[3]),
                    new Vector3(scale[0], scale[1], scale[2])));
            })
        ];
    }

    private IEnumerable<ModelPart> ReadParts()
    {
        var elements = _root.GetProperty("nodes").EnumerateArray().ToList();
        for (var i = 0; i < elements.Count; i++)
        {
            if (!elements[i].TryGetProperty("mesh", out var mesh))
            {
                continue;
            }

            var skin = elements[i].TryGetProperty("skin", out var skinIndex) ? ReadSkin(skinIndex.GetInt32()) : null;
            foreach (var primitive in _root.GetProperty("meshes")[mesh.GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                yield return ReadPart(i, skin, primitive);
            }
        }
    }

    private ModelPart ReadPart(int node, ModelSkin? skin, JsonElement primitive)
    {
        var attributes = primitive.GetProperty("attributes");
        var positions = Read<Vector3>(attributes.GetProperty("POSITION").GetInt32());
        var indices = primitive.TryGetProperty("indices", out var accessor)
            ? ReadIndices(accessor.GetInt32())
            : [.. Enumerable.Range(0, positions.Length).Select(index => (ushort)index)];
        var normals = attributes.TryGetProperty("NORMAL", out var normal) ? Read<Vector3>(normal.GetInt32()) : ComputeNormals(positions, indices);
        var coordinates = attributes.TryGetProperty("TEXCOORD_0", out var coordinate)
            ? Read<Vector2>(coordinate.GetInt32())
            : new Vector2[positions.Length];
        var joints = skin is null ? null : ReadJoints(attributes.GetProperty("JOINTS_0").GetInt32());
        var weights = skin is null ? null : Read<Vector4>(attributes.GetProperty("WEIGHTS_0").GetInt32());

        var vertices = new ModelVertex[positions.Length];
        for (var i = 0; i < vertices.Length; i++)
        {
            // attaches a rigid part to the first joint only, so that the same effect draws both kinds
            vertices[i] = new ModelVertex(positions[i], normals[i], coordinates[i], joints?[i] ?? default, weights?[i] ?? Vector4.UnitX);
        }

        if (!primitive.TryGetProperty("material", out var materialIndex))
        {
            return new ModelPart(Nodes[node].Name, node, skin, vertices, indices, null, Vector3.One, Vector3.Zero);
        }

        var material = _root.GetProperty("materials")[materialIndex.GetInt32()];
        // reads the older kind of material too, whose color has other names
        var isOld = material.TryGetProperty("extensions", out var extensions) && extensions.TryGetProperty(OldMaterial, out _);
        var surface = isOld ? extensions.GetProperty(OldMaterial) : material.TryGetProperty("pbrMetallicRoughness", out var plain) ? plain : s_empty;
        byte[]? image = null;
        if (surface.TryGetProperty(isOld ? "diffuseTexture" : "baseColorTexture", out var texture))
        {
            image = ReadImage(texture.GetProperty("index").GetInt32());
            MoveTexture(vertices, texture);
        }
        else if (material.TryGetProperty("emissiveTexture", out var glow))
        {
            // shows a face that is only drawn with light, as on a screen
            image = ReadImage(glow.GetProperty("index").GetInt32());
            MoveTexture(vertices, glow);
        }

        return new ModelPart(
            Nodes[node].Name, node, skin, vertices, indices, image,
            ReadColor(surface, isOld ? "diffuseFactor" : "baseColorFactor", Vector3.One), ReadColor(material, "emissiveFactor", Vector3.Zero),
            material.TryGetProperty("name", out var name) ? name.GetString()! : "")
        {
            Metallic = ReadNumber(surface, "metallicFactor", isOld ? 0 : 1),
            Roughness = ReadNumber(surface, "roughnessFactor", 1),
            Shine = surface.TryGetProperty("metallicRoughnessTexture", out var shine) ? ReadImage(shine.GetProperty("index").GetInt32()) : null,
            Relief = material.TryGetProperty("normalTexture", out var relief) ? ReadImage(relief.GetProperty("index").GetInt32()) : null,
            Coat = ReadLayer(material, "KHR_materials_clearcoat", "clearcoatFactor"),
            Transmission = ReadLayer(material, "KHR_materials_transmission", "transmissionFactor")
        };
    }

    private ModelSkin ReadSkin(int index)
    {
        var skin = _root.GetProperty("skins")[index];
        // needs no transposition: glTF stores columns for column vectors, which are the rows of MonoGame
        return new ModelSkin(
            [.. skin.GetProperty("joints").EnumerateArray().Select(joint => joint.GetInt32())],
            Read<Matrix>(skin.GetProperty("inverseBindMatrices").GetInt32()));
    }

    private Byte4[] ReadJoints(int accessor)
    {
        return GetComponentType(accessor) == UnsignedByte
            ? Read<Byte4>(accessor)
            : [.. Read<Short4>(accessor).Select(joint => new Byte4(joint.ToVector4()))];
    }

    private byte[] ReadImage(int texture)
    {
        var source = _root.GetProperty("textures")[texture].GetProperty("source").GetInt32();
        // keeps one copy for all the parts, because a large model has many parts with the same image
        if (!_images.TryGetValue(source, out var bytes))
        {
            var image = _root.GetProperty("images")[source];
            bytes = image.TryGetProperty("uri", out var uri)
                ? File.ReadAllBytes(Path.Combine(_folder, uri.GetString()!))
                : GetView(image.GetProperty("bufferView").GetInt32()).ToArray();
            _images[source] = bytes;
        }

        return bytes;
    }

    private ModelClip ReadClip(string name)
    {
        foreach (var animation in _root.GetProperty("animations").EnumerateArray())
        {
            if (animation.GetProperty("name").GetString() != name)
            {
                continue;
            }

            var samplers = animation.GetProperty("samplers");
            return new ModelClip(name,
            [
                // leaves out the shapes of a face, which are not drawn
                .. animation.GetProperty("channels").EnumerateArray().Where(IsMove).Select(channel =>
                {
                    var sampler = samplers[channel.GetProperty("sampler").GetInt32()];
                    var target = channel.GetProperty("target");
                    var kind = Enum.Parse<ChannelTarget>(target.GetProperty("path").GetString()!, ignoreCase: true);
                    var output = sampler.GetProperty("output").GetInt32();
                    return new ModelChannel(
                        target.GetProperty("node").GetInt32(), kind, Read<float>(sampler.GetProperty("input").GetInt32()),
                        kind == ChannelTarget.Rotation
                            ? Read<Vector4>(output)
                            : [.. Read<Vector3>(output).Select(value => new Vector4(value, 0))]);
                })
            ]);
        }

        throw new ArgumentException($"The model has no animation {name}");
    }

    private ushort[] ReadIndices(int accessor)
    {
        return GetComponentType(accessor) switch
        {
            UnsignedByte => [.. Read<byte>(accessor).Select(index => (ushort)index)],
            UnsignedShort => Read<ushort>(accessor),
            UnsignedInt => [.. Read<uint>(accessor).Select(index => checked((ushort)index))],
            _ => throw new NotSupportedException("Indices must be whole numbers")
        };
    }

    private int GetComponentType(int accessor)
    {
        return _root.GetProperty("accessors")[accessor].GetProperty("componentType").GetInt32();
    }

    private T[] Read<T>(int index)
        where T : unmanaged
    {
        var accessor = _root.GetProperty("accessors")[index];
        var offset = accessor.TryGetProperty("byteOffset", out var value) ? value.GetInt32() : 0;
        var view = accessor.GetProperty("bufferView").GetInt32();
        var bytes = GetView(view)[offset..];
        // reads the values one by one, because a file may mix the attributes of a vertex in one view
        var stride = _root.GetProperty("bufferViews")[view].TryGetProperty("byteStride", out var step) ? step.GetInt32() : Unsafe.SizeOf<T>();
        var values = new T[accessor.GetProperty("count").GetInt32()];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = MemoryMarshal.Read<T>(bytes[(i * stride)..]);
        }

        return values;
    }

    private ReadOnlySpan<byte> GetView(int index)
    {
        var view = _root.GetProperty("bufferViews")[index];
        var offset = view.TryGetProperty("byteOffset", out var value) ? value.GetInt32() : 0;
        return _buffers[view.GetProperty("buffer").GetInt32()].AsSpan(offset, view.GetProperty("byteLength").GetInt32());
    }
}
