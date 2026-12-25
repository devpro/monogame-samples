using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace FallenKeep.UnitTests;

public class ScoreTest
{
    private readonly Score _score = new();

    [Fact]
    public void EachAreaHasOneMusic()
    {
        _score.Choose(Land.Start, null).Should().Be("march");
        _score.Choose(new Vector2(0, -30), null).Should().Be("keep");
        _score.Choose(Depths.Passages[0].Inside.Place, null).Should().Be("crypt");
        _score.Choose(Depths.Passages[1].Inside.Place, null).Should().Be("cave");
    }

    [Fact]
    public void MusicDoesNotChangeWithEachStepOverABorder()
    {
        _score.Choose(new Vector2(0, Land.BridgeStart + 10), null).Should().Be("march");
        _score.Choose(new Vector2(0, Land.BridgeStart - 1), null).Should().Be("march");
        _score.Choose(new Vector2(0, Land.BridgeStart - 6), null).Should().Be("keep");
        _score.Choose(new Vector2(0, Land.BridgeStart + 1), null).Should().Be("keep");
    }

    [Fact]
    public void OnlyABossChangesTheMusicOfAnArea()
    {
        var foes = Garrison.Create((_, _) => 0, false);

        _score.Choose(Land.Start, foes.Find(foe => foe.IsHollow)).Should().Be("march");
        _score.Choose(Land.Start, foes.Find(foe => foe.IsBlackKnight)).Should().Be("duel");
        _score.Choose(Land.Start, foes.Find(foe => foe.IsKeeper)).Should().Be("keeper");
        _score.Choose(Land.Start, foes.Find(foe => foe.IsGuardian)).Should().Be("guardian");
        _score.Choose(Land.Start, foes.Find(foe => foe.IsWerewolf)).Should().Be("beast");
    }
}
