using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace StardustSalvage.UnitTests;

public sealed class SceneryTest
{
    public static TheoryData<int> Worlds => [.. Enumerable.Range(0, Chapters.Count)];

    private static string Folder => Path.Combine(AppContext.BaseDirectory, "Assets");

    [Theory]
    [MemberData(nameof(Worlds))]
    public void World_IsNotEmpty(int chapter)
    {
        var zone = Chapters.Create(chapter);

        zone.Props.Count.Should().BeGreaterThan(80);
        foreach (var name in zone.Props.Select(prop => prop.Model).Distinct())
        {
            PropModel.Load(Folder, name).Faces.Should().NotBeEmpty(name);
        }
    }

    [Theory]
    [MemberData(nameof(Worlds))]
    public void World_IsTheSame_EachTime(int chapter)
    {
        Chapters.Create(chapter).Props.Should().Equal(Chapters.Create(chapter).Props);
    }

    [Theory]
    [MemberData(nameof(Worlds))]
    public void LargeThings_LeaveTheWayFree(int chapter)
    {
        var zone = Chapters.Create(chapter);
        var solids = zone.Blocks.Where(block => block.Stuff == Stuff.Hidden).Select(block => block.Box).ToList();

        // keeps room for the hero on both sides of the line
        foreach (var solid in solids)
        {
            var foot = new Vector3((solid.Min.X + solid.Max.X) / 2, solid.Min.Y, (solid.Min.Z + solid.Max.Z) / 2);
            Scenery.GetWayDistance(zone, foot).Should().BeGreaterThan(3);
        }

        foreach (var goal in zone.Goals)
        {
            solids.Should().NotContain(solid => solid.Contains(goal.Start + new Vector3(0, 0.5f, 0)) != ContainmentType.Disjoint);
        }
    }

    [Theory]
    [MemberData(nameof(Worlds))]
    public void Animals_StayOnTheGround(int chapter)
    {
        var zone = Chapters.Create(chapter);
        var wildlife = new Wildlife(zone, chapter);

        for (var i = 0; i < 900; i++)
        {
            // walks through the world, so that the animals run away
            wildlife.Update(new Vector3(0, 0, 20 - (i * 0.1f)), 1 / 30f);
        }

        wildlife.Beasts.Should().OnlyContain(beast => !float.IsInfinity(beast.Place.Y) && beast.Place.Y > zone.WaterLevel);
    }
}
