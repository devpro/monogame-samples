using AwesomeAssertions;
using Microsoft.Xna.Framework;
using SampleKit.Models;
using Xunit;

namespace DungeonShooter.UnitTests;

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
    [InlineData(MonsterKind.Minion)]
    [InlineData(MonsterKind.Rogue)]
    [InlineData(MonsterKind.Mage)]
    [InlineData(MonsterKind.Warrior)]
    [InlineData(MonsterKind.King)]
    public void Monster_HasAnAnimation_ForEachState(MonsterKind kind)
    {
        var monster = new Monster(kind, Vector2.Zero);
        var view = new MonsterView(monster, path => GltfModel.Load(Path.Combine(s_folder, path)));
        foreach (var state in Enum.GetValues<MonsterState>())
        {
            monster.State = state;
            var update = () => view.Update(1 / 60f);
            update.Should().NotThrow();
        }
    }
}
