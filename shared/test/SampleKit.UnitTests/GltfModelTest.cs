using System.Text.Json;
using AwesomeAssertions;
using Microsoft.Xna.Framework;
using SampleKit.Models;
using Xunit;

namespace SampleKit.UnitTests;

public sealed class GltfModelTest : IDisposable
{
    private const int Byte = 5121;
    private const int Short = 5123;
    private const int Int = 5125;
    private const int Float = 5126;

    private readonly string _folder = Directory.CreateTempSubdirectory("gltf-model-test").FullName;
    private readonly MemoryStream _binary = new();
    private readonly List<object> _views = [];
    private readonly List<object> _accessors = [];

    public void Dispose()
    {
        Directory.Delete(_folder, true);
    }

    [Fact]
    public void Load_NumbersTheVertices_WithoutIndices()
    {
        var part = Load(new { POSITION = AddTriangle(), NORMAL = AddTriangle() }).Parts.Single();

        part.Indices.Should().Equal(0, 1, 2);
    }

    [Fact]
    public void Load_ComputesFlatNormals_WhenTheFileHasNone()
    {
        var part = Load(new { POSITION = AddTriangle() }).Parts.Single();

        part.Vertices.Should().OnlyContain(vertex => vertex.Normal == Vector3.UnitZ);
    }

    [Fact]
    public void Load_ReadsLongIndices_WhenTheyFitInShortOnes()
    {
        var indices = Add(Int, "SCALAR", 3, writer => WriteAll(writer, 2u, 1u, 0u));

        var part = Load(new { POSITION = AddTriangle(), NORMAL = AddTriangle() }, indices).Parts.Single();

        part.Indices.Should().Equal(2, 1, 0);
    }

    [Theory]
    [InlineData(Byte)]
    [InlineData(Short)]
    public void Load_ReadsTheJoints_OfBothSizes(int type)
    {
        var joints = Add(type, "VEC4", 3, writer =>
        {
            for (var i = 0; i < 12; i++)
            {
                if (type == Byte)
                {
                    writer.Write((byte)i);
                }
                else
                {
                    writer.Write((ushort)i);
                }
            }
        });
        var weights = Add(Float, "VEC4", 3, writer => WriteAll(writer, 1f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 1f, 0f, 0f, 0f));
        var binds = Add(Float, "MAT4", 1, writer => WriteAll(writer, 1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f));

        var part = Load(
            new { POSITION = AddTriangle(), NORMAL = AddTriangle(), JOINTS_0 = joints, WEIGHTS_0 = weights },
            skin: new { joints = new[] { 0 }, inverseBindMatrices = binds }).Parts.Single();

        part.Vertices[1].Joints.ToVector4().Should().Be(new Vector4(4, 5, 6, 7));
    }

    [Fact]
    public void Load_ReadsTheImage_OfTheOldMaterials()
    {
        File.WriteAllBytes(Path.Combine(_folder, "paint.png"), [1, 2, 3]);

        var part = Load(new { POSITION = AddTriangle(), NORMAL = AddTriangle() }, material: new
        {
            extensions = new { KHR_materials_pbrSpecularGlossiness = new { diffuseTexture = new { index = 0 }, diffuseFactor = new[] { 0.5f, 0.25f, 1, 1 } } }
        }).Parts.Single();

        part.Image.Should().Equal(1, 2, 3);
        part.Color.Should().Be(new Vector3(0.5f, 0.25f, 1));
    }

    [Fact]
    public void Load_ReadsTheGlowingImage_OfAPartWithoutAnother()
    {
        File.WriteAllBytes(Path.Combine(_folder, "paint.png"), [1, 2, 3]);

        var part = Load(new { POSITION = AddTriangle(), NORMAL = AddTriangle() }, material: new
        {
            name = "face",
            pbrMetallicRoughness = new { },
            emissiveTexture = new { index = 0 },
            emissiveFactor = new[] { 1, 1, 1 }
        }).Parts.Single();

        part.Image.Should().Equal(1, 2, 3);
        part.Emissive.Should().Be(Vector3.One);
        part.Material.Should().Be("face");
    }

    [Fact]
    public void Load_AcceptsAPart_WithoutAMaterial()
    {
        var part = Load(new { POSITION = AddTriangle(), NORMAL = AddTriangle() }, hasMaterial: false).Parts.Single();

        part.Color.Should().Be(Vector3.One);
        part.Image.Should().BeNull();
    }

    [Fact]
    public void Load_PlacesANode_WithAMatrix()
    {
        // turns a quarter around Y, then moves
        float[] matrix = [0, 0, -1, 0, 0, 1, 0, 0, 1, 0, 0, 0, 5, 6, 7, 1];

        var model = Load(new { POSITION = AddTriangle(), NORMAL = AddTriangle() }, matrix: matrix);

        var moved = Vector3.Transform(Vector3.UnitX, model.RestMatrices[0]);
        Vector3.Distance(moved, new Vector3(5, 6, 6)).Should().BeLessThan(0.0001f);
    }

    [Fact]
    public void Load_KeepsTheMirror_OfAMatrix()
    {
        // is the left side of a car, made from the right one
        float[] matrix = [-2, 0, 0, 0, 0, 2, 0, 0, 0, 0, 2, 0, 5, 6, 7, 1];

        var model = Load(new { POSITION = AddTriangle(), NORMAL = AddTriangle() }, matrix: matrix);

        var moved = Vector3.Transform(new Vector3(1, 2, 3), model.RestMatrices[0]);
        Vector3.Distance(moved, new Vector3(3, 10, 13)).Should().BeLessThan(0.0001f);
    }

    [Fact]
    public void Load_ReadsTheImage_OfTheShine()
    {
        File.WriteAllBytes(Path.Combine(_folder, "paint.png"), [1, 2, 3]);

        var part = Load(new { POSITION = AddTriangle(), NORMAL = AddTriangle() }, material: new
        {
            pbrMetallicRoughness = new { metallicRoughnessTexture = new { index = 0 } }
        }).Parts.Single();

        part.Image.Should().BeNull();
        part.Shine.Should().Equal(1, 2, 3);
    }

    [Fact]
    public void Load_AcceptsANode_WithoutAName()
    {
        Load(new { POSITION = AddTriangle(), NORMAL = AddTriangle() }, hasName: false).Nodes.Single().Name.Should().BeEmpty();
    }

    [Fact]
    public void Load_ReadsHowASurfaceShines()
    {
        var part = Load(new { POSITION = AddTriangle(), NORMAL = AddTriangle() }, material: new
        {
            pbrMetallicRoughness = new { metallicFactor = 0.25f, roughnessFactor = 0.5f },
            extensions = new { KHR_materials_clearcoat = new { clearcoatFactor = 0.75f }, KHR_materials_transmission = new { transmissionFactor = 1 } }
        }).Parts.Single();

        (part.Metallic, part.Roughness, part.Coat, part.Transmission).Should().Be((0.25f, 0.5f, 0.75f, 1f));
    }

    [Fact]
    public void GetClip_IgnoresTheShapes_WhichAreNotDrawn()
    {
        var times = Add(Float, "SCALAR", 2, writer => WriteAll(writer, 0f, 1f));
        var places = Add(Float, "VEC3", 2, writer => WriteAll(writer, 0f, 0f, 0f, 1f, 2f, 3f));

        var clip = Load(new { POSITION = AddTriangle(), NORMAL = AddTriangle() }, animations: new object[]
        {
            new
            {
                name = "smile",
                samplers = new[] { new { input = times, output = times }, new { input = times, output = places } },
                channels = new[]
                {
                    new { sampler = 0, target = new { node = 0, path = "weights" } },
                    new { sampler = 1, target = new { node = 0, path = "translation" } }
                }
            }
        }).GetClip("smile");

        clip.Channels.Single().Target.Should().Be(ChannelTarget.Translation);
    }

    private static void WriteAll(BinaryWriter writer, params float[] values)
    {
        foreach (var value in values)
        {
            writer.Write(value);
        }
    }

    private static void WriteAll(BinaryWriter writer, params uint[] values)
    {
        foreach (var value in values)
        {
            writer.Write(value);
        }
    }

    private int AddTriangle()
    {
        return Add(Float, "VEC3", 3, writer => WriteAll(writer, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 1f, 0f));
    }

    private int Add(int componentType, string type, int count, Action<BinaryWriter> write)
    {
        var start = _binary.Length;
        using (var writer = new BinaryWriter(_binary, System.Text.Encoding.UTF8, true))
        {
            write(writer);
        }

        _views.Add(new { buffer = 0, byteOffset = start, byteLength = _binary.Length - start });
        _accessors.Add(new { bufferView = _views.Count - 1, componentType, count, type });
        return _accessors.Count - 1;
    }

    private GltfModel Load(object attributes, int? indices = null, object? skin = null, object? material = null, object[]? animations = null, bool hasMaterial = true,
        float[]? matrix = null, bool hasName = true)
    {
        var primitive = new Dictionary<string, object> { ["attributes"] = attributes, ["material"] = 0 };
        if (!hasMaterial)
        {
            primitive.Remove("material");
        }

        if (indices is { } accessor)
        {
            primitive["indices"] = accessor;
        }

        var node = new Dictionary<string, object> { ["name"] = "triangle", ["mesh"] = 0 };
        if (skin is not null)
        {
            node["skin"] = 0;
        }

        if (matrix is not null)
        {
            node["matrix"] = matrix;
        }

        if (!hasName)
        {
            node.Remove("name");
        }

        File.WriteAllBytes(Path.Combine(_folder, "model.bin"), _binary.ToArray());
        var path = Path.Combine(_folder, "model.gltf");
        File.WriteAllText(path, JsonSerializer.Serialize(new
        {
            buffers = new[] { new { uri = "model.bin" } },
            bufferViews = _views,
            accessors = _accessors,
            nodes = new[] { node },
            meshes = new[] { new { primitives = new[] { primitive } } },
            skins = skin is null ? [] : new[] { skin },
            images = new[] { new { uri = "paint.png" } },
            textures = new[] { new { source = 0 } },
            materials = new[] { material ?? new { pbrMetallicRoughness = new { } } },
            animations = animations ?? []
        }));
        return GltfModel.Load(path);
    }
}
