using AwesomeAssertions;
using SampleKit.Models;
using Xunit;

namespace CometKarts.UnitTests;

public class AssetsTest
{
    [Fact]
    public void Drivers_CanSitInTheirKart()
    {
        foreach (var driver in Driver.All)
        {
            var model = GltfModel.Load(Path.Combine(AppContext.BaseDirectory, "Assets", $"{driver.Model}.glb"));

            var act = () => model.GetClip("Sit_Chair_Idle");

            act.Should().NotThrow(driver.Name);
        }
    }
}
