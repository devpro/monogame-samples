using AwesomeAssertions;
using SampleKit.Models;
using Xunit;

namespace CarRace.UnitTests;

public class AssetsTest
{
    [Theory]
    [InlineData("red")]
    [InlineData("purple")]
    [InlineData("yellow")]
    [InlineData("green")]
    public void Truck_HasTheNodesThatMove(string color)
    {
        var model = GltfModel.Load(Path.Combine(AppContext.BaseDirectory, "Assets", $"vehicle-truck-{color}.glb"));

        model.Nodes.Select(node => node.Name).Should().Contain(
            ["body", "wheel-front-left", "wheel-front-right", "wheel-back-left", "wheel-back-right"]);
    }

    [Fact]
    public void Load_ReadsAttributesThatShareAView()
    {
        var model = GltfModel.Load(Path.Combine(AppContext.BaseDirectory, "Assets", "decoration-forest.glb"));

        var vertices = model.Parts.Should().ContainSingle().Which.Vertices;
        vertices.Should().OnlyContain(vertex => Math.Abs(vertex.Position.X) < 5.01f && Math.Abs(vertex.Position.Z) < 5.01f);
        vertices.Should().OnlyContain(vertex => Math.Abs(vertex.Normal.Length() - 1) < 0.01f);
    }
}
