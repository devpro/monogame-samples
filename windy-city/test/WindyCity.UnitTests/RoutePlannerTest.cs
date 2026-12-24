using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class RoutePlannerTest
{
    // is a square block, whose north side goes to the east only
    private static readonly Street[] s_block =
    [
        new("North", 8, false, [new(0, 0), new(100, 0)], true),
        new("East", 8, false, [new(100, 0), new(100, 100)]),
        new("South", 8, false, [new(0, 100), new(100, 100)]),
        new("West", 8, false, [new(0, 0), new(0, 100)]),
        new("Far", 8, false, [new(900, 900), new(950, 900)])
    ];

    [Fact]
    public void Find_FollowsTheStreetsWithOneWay()
    {
        var planner = new RoutePlanner(s_block, _ => true);
        planner.Find(new(5, 0), -MathHelper.PiOver2, new(100, 20)).Length.Should().BeApproximately(115, 0.1f);
        // goes around the block, because the north side is against the cars
        var around = planner.Find(new(100, 20), 0, new(0, 20));
        around.Points.Should().Contain(new Vector2(100, 100)).And.Contain(new Vector2(0, 100));
    }

    [Fact]
    public void Find_GoesAgainstTheCars_WhenNothingElseLeadsThere()
    {
        var planner = new RoutePlanner([s_block[0]], _ => true);
        planner.Find(new(90, 0), MathHelper.PiOver2, new(10, 0)).Length.Should().BeApproximately(80, 0.1f);
    }

    [Fact]
    public void Find_AvoidsAClosedStreet()
    {
        var planner = new RoutePlanner(s_block, place => Vector2.Distance(place, new(100, 50)) > 6);
        planner.Find(new(50, 0), -MathHelper.PiOver2, new(90, 100)).Points.Should().Contain(new Vector2(0, 100));
    }

    [Fact]
    public void FindRoad_StaysInTheNetwork()
    {
        new RoutePlanner(s_block, _ => true).FindRoad(new(920, 910)).Should().Be(new Vector2(100, 100));
    }

    [Fact]
    public void FindTurn_NamesTheSideAndTheStreet()
    {
        var route = new RoutePlanner(s_block, _ => true).Find(new(5, 0), -MathHelper.PiOver2, new(100, 80));
        var turn = route.FindTurn(0);
        turn!.Value.Distance.Should().BeApproximately(95, 0.1f);
        turn.Value.Turn.Should().BeGreaterThan(1, "south is on the right of a car that goes east");
        turn.Value.Street.Should().Be("East");
        route.FindTurn(100).Should().BeNull();
    }

    [Fact]
    public void Guide_FindsANewWay_AndEndsAtTheTarget()
    {
        var guide = new Guide(new RoutePlanner(s_block, _ => true));
        guide.Set(new(100, 104), "Corner", new(5, 0), -MathHelper.PiOver2);
        guide.Target.Should().Be(new Vector2(100, 100));
        guide.Left.Should().BeApproximately(195, 0.1f);

        // takes the other way around the block
        guide.Update(new(0, 60), MathHelper.Pi, 2).Should().BeFalse();
        guide.Left.Should().BeApproximately(140, 0.1f);

        guide.Update(new(85, 100), -MathHelper.PiOver2, 0.1f).Should().BeTrue();
        guide.Target.Should().BeNull();
        guide.Update(new(85, 100), -MathHelper.PiOver2, 0.1f).Should().BeFalse("it says it once");
    }

    [Fact]
    public void Find_LeadsToEverySightAndStart_InTheRealCity()
    {
        var assets = Path.Combine(AppContext.BaseDirectory, "Assets");
        var map = CityMap.Load(Path.Combine(assets, "City/chicago.json"));
        var city = new CityBuilder(map, new Circuit(Track.All[0].Bends, CarSpec.All[0]), new Random(7), assets);
        var (low, high) = CityBuilder.Border;
        var planner = new RoutePlanner(
            map.Streets.Where(street => street.Points.All(place => place.X > low.X && place.X < high.X && place.Y > low.Y && place.Y < high.Y)), IsOpen);
        var start = Track.All[^1].Start;
        foreach (var (name, place, reach) in Tour.Chicago.Select(sight => (sight.Name, sight.Place, sight.Radius + 60)).Concat(Track.All.Select(track => (track.Name, track.Start, 12f))).Append(("The end of the pier", new(2330, -1431), 5)))
        {
            var route = planner.Find(start, 0, place);
            Vector2.Distance(route.Points[^1], place).Should().BeLessThan(reach, name);
            route.Length.Should().BeInRange((Vector2.Distance(start, route.Points[^1]) * 0.95f) - 1, (Vector2.Distance(start, route.Points[^1]) * 2.2f) + 500, name);
            // leaves room for a car on one lane at least, all the way
            Enumerable.Range(0, (int)(route.Length / 3)).Select(i => route.GetPlace(i * 3))
                .Where(spot => !Enumerable.Range(-3, 7).Any(x => IsOpen(spot + new Vector2(x, 0)) || IsOpen(spot + new Vector2(0, x)))).Should().BeEmpty(name);
        }

        bool IsOpen(Vector2 place)
        {
            return city.Obstacles.FindWayBack(place, 1.1f) is null;
        }
    }
}
