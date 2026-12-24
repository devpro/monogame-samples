using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace StardustSalvage.UnitTests;

public sealed class ShardTest
{
    [Theory]
    [InlineData(60)]
    [InlineData(144)]
    public void Shard_LiesStillOnTheGround_BeforeItFades(int rate)
    {
        var zone = Chapters.Create(0);
        var shard = new Shard { Place = zone.Drop(0, 0, 1.5f), Speed = new(3, 4, 2), Spin = 9, Radius = 0.2f };

        for (var i = 0; i < 2.4f * rate; i++)
        {
            shard.Update(zone, 1f / rate);
        }

        shard.Alpha.Should().Be(1);
        shard.Speed.Length().Should().BeLessThan(0.6f);
        shard.Spin.Should().BeLessThan(0.1f);
        shard.Place.Y.Should().BeApproximately(zone.GetFloor(shard.Place, 1) + 0.2f, 0.05f);
    }

    [Fact]
    public void Shard_IsGone_AfterItFaded()
    {
        var zone = Chapters.Create(0);
        var shard = new Shard { Place = zone.Drop(0, 0, 1.5f), Radius = 0.2f };

        for (var i = 0; i < 180; i++)
        {
            shard.Update(zone, 1 / 60f);
        }

        shard.Alpha.Should().BeInRange(0.1f, 0.9f);
        shard.IsGone.Should().BeFalse();
        for (var i = 0; i < 30; i++)
        {
            shard.Update(zone, 1 / 60f);
        }

        shard.IsGone.Should().BeTrue();
    }

    [Fact]
    public void Ship_LeavesTheHeroFree_InEveryWorld()
    {
        for (var chapter = 0; chapter < Chapters.Count; chapter++)
        {
            var zone = Chapters.Create(chapter);

            zone.IsInside(zone.Ship + new Vector3(0, 2, 0)).Should().BeTrue();
            zone.Goals.Should().NotContain(goal => zone.IsInside(goal.Start + new Vector3(0, 0.8f, 0)));
        }
    }
}
