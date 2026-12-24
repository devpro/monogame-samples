using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace NightShift.UnitTests;

public class CityTest(ITestOutputHelper output)
{
    [Fact]
    public void Scenery_StaysOutOfTheStreets()
    {
        var scenery = new Scenery();
        output.WriteLine($"{scenery.Houses.Count} houses, {scenery.Lamps.Count} lamps, {scenery.Trees.Count} trees");

        scenery.Houses.Should().HaveCountGreaterThan(150);
        scenery.Houses.Select(house => Streets.GetExcess(house.Position)).Min().Should().BeGreaterThan(Streets.Pavement + Scenery.HouseScale - 1);
        scenery.Trees.Select(tree => Streets.GetExcess(tree.Position)).Min().Should().BeGreaterThan(Streets.Pavement);
        scenery.Lamps.Select(lamp => Streets.GetExcess(lamp.Position)).Min().Should().BeGreaterThan(Streets.Pavement);
    }

    [Fact]
    public void Navigator_LeadsFromEverywhereToEachGate()
    {
        foreach (var gate in Gate.All)
        {
            var navigator = new Navigator(gate.Position);
            foreach (var road in Streets.All)
            {
                var way = navigator.GetWay(road.Points[^1]).ToList();
                Vector2.Distance(way[^1], gate.Position).Should().BeLessThan(5, $"{road.Name} leads to {gate.Challenges[0].Title}");
                way.Zip(way.Skip(1), Vector2.Distance).DefaultIfEmpty(0).Max().Should().BeLessThan(5);
            }
        }
    }

    [Fact]
    public void Gates_AreApart_AndOnTheRoad()
    {
        var places = Gate.All.Select(gate => gate.Position).Append(Gate.Garage).Concat(Gate.Stands.Select(stand => stand.Position)).ToList();

        places.Select(Streets.GetExcess).Max().Should().BeNegative();
        places.SelectMany((place, i) => places.Skip(i + 1).Select(other => Vector2.Distance(place, other))).Min().Should().BeGreaterThan(Gate.Reach * 2);
    }

    [Fact]
    public void Texts_FitInTheirPanel()
    {
        Challenge.All.Select(challenge => challenge.Hint).Concat(CarSpec.All.Select(spec => spec.Story)).Max(text => text.Length).Should().BeLessThanOrEqualTo(42);
    }
}
