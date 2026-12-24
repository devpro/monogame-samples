using AwesomeAssertions;
using SampleKit.Models;
using Xunit;

namespace StardustSalvage.UnitTests;

public class AssetsTest
{
    private static readonly string s_folder = Path.Combine(AppContext.BaseDirectory, "Assets");

    [Fact]
    public void Models_AreAllReadable()
    {
        var paths = Directory.GetFiles(s_folder, "*.glb", SearchOption.AllDirectories);

        paths.Should().NotBeEmpty();
        paths.AsParallel().Select(path => GltfModel.Load(path).Parts.Count).Should().OnlyContain(count => count > 0);
    }

    [Theory]
    [InlineData("robot/RobotExpressive.glb", "Idle Walking Running Jump Punch Standing Sitting Death Dance Wave Yes")]
    [InlineData("gdquest/gobot.glb", "Idle VictorySign")]
    [InlineData("gdquest/gdbot.glb", "Idle run ground_impact")]
    [InlineData("gdquest/beetle_bot.glb", "idle walk headbutt Bob poweroff")]
    [InlineData("gdquest/bee_bot.glb", "Idle spit_attack power_off")]
    [InlineData("godot/red_robot.glb", "Idle-cycle Walk-cycle Damage_take1 Damage_heavy")]
    [InlineData("babylon/shark.glb", "swimming bite")]
    [InlineData("babylon/ufo.glb", "hover")]
    public void Model_HasTheAnimations(string path, string names)
    {
        var model = GltfModel.Load(Path.Combine(s_folder, path));

        foreach (var name in names.Split(' '))
        {
            var play = () => new Animator(model, name);
            play.Should().NotThrow(name);
        }
    }

    [Fact]
    public void EveryFolder_HasItsLicense()
    {
        Directory.GetDirectories(s_folder).Should().OnlyContain(folder => Directory.GetFiles(folder, "LICENSE*").Length > 0);
    }
}
