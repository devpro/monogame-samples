using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace StardustSalvage.UnitTests;

public sealed class ShipTest
{
    public static TheoryData<int> Worlds => [.. Enumerable.Range(0, Chapters.Count)];

    [Theory]
    [MemberData(nameof(Worlds))]
    public void Ship_CanBeTaken_FromASideOfEachWorld(int chapter)
    {
        var mission = CreateMission(chapter, isFinished: true);
        mission.Foes.Clear();
        var zone = mission.Zone;

        // walks around the ship, and looks for the places where the hero can stand
        var places = Enumerable.Range(0, 24).Select(i => zone.Ship + Vector3.Transform(new Vector3(0, 0, 4.6f), Matrix.CreateRotationY(i * MathHelper.TwoPi / 24)))
            .Select(place => place with { Y = zone.GetFloor(place + Vector3.Up) })
            .Where(place => MathF.Abs(place.Y - zone.Ship.Y) < 1.2f && !zone.IsInside(place + new Vector3(0, 0.8f, 0))).ToList();

        places.Count(place => IsOpen(mission, place)).Should().BeGreaterThan(5);
        IsOpen(mission, zone.Ship + new Vector3(12, 0, 0)).Should().BeFalse();
    }

    [Fact]
    public void Ship_WaitsUntilTheTaleHasASecondWorld()
    {
        var mission = CreateMission(0, isFinished: false);
        mission.Foes.Clear();

        IsOpen(mission, mission.Zone.Ship + new Vector3(0, 0, 4)).Should().BeFalse();
    }

    [Fact]
    public void Travel_BringsTheHeroBack_ToTheFirstWorldAndToTheTale()
    {
        var profile = new Profile { Chapter = 1, TaleChapter = 1, Step = 2 };

        profile.CanVisit(0).Should().BeTrue();
        profile.Travel(0);
        (profile.Chapter, profile.Step).Should().Be((0, 0));
        new Mission(0, profile, new Random(1)).Zone.Name.Should().Be(Chapters.GetName(0));

        profile.Travel(1);
        (profile.Chapter, profile.Step).Should().Be((1, 2));
    }

    private static bool IsOpen(Mission mission, Vector3 place)
    {
        mission.Hero.Place(place, 0);
        return mission.IsShipOpen;
    }

    private static Mission CreateMission(int chapter, bool isFinished)
    {
        return new Mission(chapter, new Profile { Chapter = chapter, IsFinished = isFinished }, new Random(1)) { Talk = null };
    }
}
