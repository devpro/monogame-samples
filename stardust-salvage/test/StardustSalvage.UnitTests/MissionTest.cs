using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace StardustSalvage.UnitTests;

public class MissionTest
{
    [Theory]
    [InlineData(2, 2)]
    [InlineData(2, 6)]
    [InlineData(3, 3)]
    public void Marker_ShowsTheStartOfTheRail_ThenItsEnd(int chapter, int step)
    {
        var mission = new Mission(chapter, new Profile { Chapter = chapter, Step = step }, new Random(1));
        var rail = mission.Zone.Rails.MinBy(rail => Vector3.Distance(rail.Points[^1], mission.Goal.Place))!;

        // shows a place that the hero can walk to, and not the other side of a gap
        mission.Marker.Should().Be(rail.Points[0]);

        mission.Hero.Place(mission.Goal.Place + new Vector3(0, 1, 6), 0);
        mission.Marker.Should().Be(mission.Goal.Place);
    }

    [Theory]
    [InlineData(1, 3)]
    [InlineData(2, 7)]
    [InlineData(3, 6)]
    public void Boss_HurtsAHero_WhoStaysAtTheEntrance(int chapter, int step)
    {
        var profile = new Profile { Chapter = chapter, Step = step };
        var mission = new Mission(chapter, profile, new Random(1));
        var isHurt = false;

        for (var i = 0; i < 25 * 60; i++)
        {
            mission.Talk = null;
            mission.Update(new Orders(Vector2.Zero, false, false, false, false, false, false, Vector3.Forward), 1 / 60f);
            isHurt |= mission.Health < profile.MaxHealth;
        }

        isHurt.Should().BeTrue();
    }
}
