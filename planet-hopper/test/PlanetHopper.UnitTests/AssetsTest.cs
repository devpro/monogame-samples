using AwesomeAssertions;
using SampleKit.Models;
using Xunit;

namespace PlanetHopper.UnitTests;

public class AssetsTest
{
    private static readonly string s_folder = Path.Combine(AppContext.BaseDirectory, "Assets");

    [Fact]
    public void Models_AreAllReadable()
    {
        var paths = Directory.GetFiles(s_folder, "*.gl*", SearchOption.AllDirectories);

        paths.Should().NotBeEmpty();
        paths.Should().OnlyContain(path => GltfModel.Load(path).Parts.Count > 0);
    }

    [Theory]
    [InlineData("Idle")]
    [InlineData("Walking_A")]
    [InlineData("Running_A")]
    [InlineData("Jump_Idle")]
    [InlineData("Jump_Land")]
    [InlineData("2H_Melee_Attack_Spinning")]
    [InlineData("Cheer")]
    public void Hero_HasTheAnimation(string name)
    {
        var animator = new Animator(GltfModel.Load(Path.Combine(s_folder, "hero", "Rogue_Hooded.glb")), "Idle");
        var play = () => animator.Play(name, true);

        play.Should().NotThrow();
    }
}
