using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace LanternSky.UnitTests;

public class ShipFilesTest
{
    private static readonly string s_folder = Path.Combine(AppContext.BaseDirectory, "Assets", "Ship");

    [Fact]
    public void Parse_ReadsTheWholeShip()
    {
        var mesh = FbxMesh.Parse(File.ReadAllText(Path.Combine(s_folder, "ship.fbx")));

        mesh.Parts.Should().HaveCount(3);
        // is what 32458 corners in 8170 polygons give
        mesh.Parts.Sum(part => part.Length / 3).Should().Be(32458 - (2 * 8170));
        mesh.Parts.SelectMany(part => part).Should().OnlyContain(corner => MathF.Abs(corner.Normal.Length() - 1) < 0.01f);
        mesh.Parts[0].Max(corner => corner.Position.X).Should().BeApproximately(926.98f, 0.01f);
    }

    [Fact]
    public void Parse_CutsAPolygonIntoTriangles()
    {
        const string text = """
            Vertices: *12 { a: 0,0,0,1,0,0,1,1,0,0,1,0 }
            PolygonVertexIndex: *4 { a: 0,1,2,-4 }
            Normals: *12 { a: 0,0,1,0,0,1,0,0,1,0,0,1 }
            UV: *4 { a: 0,0,1,0.25 }
            UVIndex: *4 { a: 0,1,1,0 }
            Materials: *1 { a: 0 }
            """;

        var part = FbxMesh.Parse(text).Parts.Should().ContainSingle().Subject;

        part.Select(corner => corner.Position).Should().Equal(Vector3.Zero, new(1, 0, 0), new(1, 1, 0), Vector3.Zero, new(1, 1, 0), new(0, 1, 0));
        part[1].TextureCoordinate.Should().Be(new Vector2(1, 0.75f));
    }

    [Fact]
    public void Parse_NamesTheMissingList()
    {
        var read = () => FbxMesh.Parse("Vertices: *3 { a: 0,0,0 }");

        read.Should().Throw<InvalidDataException>().WithMessage("*Normals*");
    }

    [Theory]
    [InlineData("ship_tex.tga")]
    [InlineData("wedge_p1_diff_v2.tga")]
    [InlineData("wedge_p1_diff_v3.tga")]
    public void Parse_ReadsTheColorsOfTheShip(string name)
    {
        var image = TgaImage.Parse(File.ReadAllBytes(Path.Combine(s_folder, name)));

        (image.Width, image.Height).Should().Be((256, 256));
        image.Pixels.Distinct().Count().Should().BeGreaterThan(500);
    }

    [Fact]
    public void Parse_UnpacksARow_AndTurnsTheImageOver()
    {
        // holds two rows from the bottom: two equal blue pixels, then a red and a green one
        byte[] data = [0, 0, 10, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 0, 2, 0, 24, 0, 129, 255, 0, 0, 1, 0, 0, 255, 0, 255, 0];

        var image = TgaImage.Parse(data);

        image.Pixels.Should().Equal(new Color(255, 0, 0), new Color(0, 255, 0), new Color(0, 0, 255), new Color(0, 0, 255));
        image.Halve().Pixels.Should().ContainSingle().Which.B.Should().BeInRange(126, 129);
    }
}
