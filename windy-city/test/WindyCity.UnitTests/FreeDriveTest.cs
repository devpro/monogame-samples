using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public class FreeDriveTest
{
    [Fact]
    public void Move_StopsAFastCar_AtAThinWall()
    {
        var obstacles = new Obstacles();
        obstacles.AddWall(new(-50, -30), new(50, -30));
        var car = new Car(CarSpec.All[0], Vector2.Zero, 0) { Velocity = new(0, -80) };
        for (var i = 0; i < 60; i++)
        {
            Contact.Move(car, new Pedals(1, 0, 0), obstacles, 1 / 30f);
        }

        car.Position.Y.Should().BeGreaterThan(-29);
    }

    [Fact]
    public void FindWayBack_LeavesAPost()
    {
        var obstacles = new Obstacles();
        obstacles.AddPost(new(10, 10), 0.5f);
        obstacles.FindWayBack(new(11, 10), 1)!.Value.X.Should().BeApproximately(0.5f, 0.01f);
        obstacles.FindWayBack(new(12, 10), 1).Should().BeNull();
        // is pushed somewhere even from the very middle
        obstacles.FindWayBack(new(10, 10), 1)!.Value.Length().Should().BeApproximately(1.5f, 0.01f);
    }

    [Fact]
    public void FindFreeShare_EndsAtTheWall()
    {
        var obstacles = new Obstacles();
        obstacles.AddWall(new(-5, 4), new(5, 4));
        obstacles.FindFreeShare(Vector2.Zero, new(0, 8)).Should().BeApproximately(0.5f, 0.01f);
        obstacles.FindFreeShare(Vector2.Zero, new(8, 0)).Should().Be(1);
    }

    [Fact]
    public void Tour_CountsEachSightOnce()
    {
        var tour = new Tour([new("near", "", new(10, 0), 20), new("far", "", new(500, 0), 20)]);
        tour.FindNext(Vector2.Zero)!.Name.Should().Be("near");
        tour.Visit(Vector2.Zero)!.Name.Should().Be("near");
        tour.Visit(Vector2.Zero).Should().BeNull();
        tour.FindNext(Vector2.Zero)!.Name.Should().Be("far");
        tour.Count.Should().Be(1);
    }

    [Fact]
    public void EverythingSolid_StopsACar()
    {
        var assets = Path.Combine(AppContext.BaseDirectory, "Assets");
        var city = new CityBuilder(CityMap.Load(Path.Combine(assets, "City/chicago.json")), new Circuit(Track.All[0].Bends, CarSpec.All[0]), new Random(7), assets);
        var (low, high) = (CityBuilder.Border.Low + Vector2.One, CityBuilder.Border.High - Vector2.One);
        // looks at the height of the hood
        var open = city.Walls.Values.Append(city.Solids).SelectMany(shapes => shapes.GetOutline(0.8f))
            .SelectMany(line => Enumerable.Range(0, (int)Vector2.Distance(line.From, line.To) + 1).Select(i => Vector2.Lerp(line.From, line.To, i / MathF.Max(1, Vector2.Distance(line.From, line.To)))))
            .Where(place => place.X > low.X && place.Y > low.Y && place.X < high.X && place.Y < high.Y && city.Obstacles.FindWayBack(place, 0.6f) is null)
            // leaves out the two feet of the Bean, which stand inside its closed ring
            .Where(place => Vector2.Distance(place, Tour.Chicago.First(sight => sight.Name == "The Bean").Place) > 12).ToList();

        open.Should().BeEmpty();
        // finds the road of Michigan Avenue, and the paved place of the Bean
        city.Pavement.GetHeight(new(219, -330)).Should().Be(0);
        city.Pavement.GetHeight(Tour.Chicago.First(sight => sight.Name == "The Bean").Place).Should().Be(Pavement.Height);
    }

    [Fact]
    public void Kerb_LiftsTheCar_AndEndsAtARoad()
    {
        var pavement = new Pavement();
        pavement.AddRoad(new(-50, 0), new(50, 0), 4, 4);
        pavement.AddRoad(new(0, 0), new(0, 50), 3, 3);
        // follows the south side of the first road, which the second one cuts
        var kerbs = pavement.FindKerbs(new(40, 4), new(-40, 4)).ToArray();
        kerbs.Should().BeEmpty("the pavement is on the left of this way");
        kerbs = [.. pavement.FindKerbs(new(-40, 4), new(40, 4))];
        kerbs.Should().HaveCount(2);
        kerbs[0].To.X.Should().BeApproximately(-3, 0.05f);
        kerbs[1].From.X.Should().BeApproximately(3, 0.05f);

        var car = new Car(CarSpec.All[0], new(-20, 0), 0) { Handling = Handling.Sport, Velocity = new(0, -10) };
        var bumps = 0;
        for (var i = 0; i < 60; i++)
        {
            Contact.Move(car, new Pedals(0.3f, 0, 0), new Obstacles(), 1 / 60f, pavement);
            bumps += car.LastBump > 0.3f ? 1 : 0;
            car.LastBump = 0;
        }

        bumps.Should().Be(2, "each axle meets the kerb once");
        car.WheelHeights.Should().OnlyContain(height => height == Pavement.Height);
        car.Speed.Should().BeGreaterThan(8);
    }

    /// <summary>
    /// Spreads from the start over the whole city, as a car could, and looks if it comes near every sight and stays out of the water.
    /// </summary>
    [Fact]
    public void EverySight_IsReachedFromTheStart()
    {
        const float cell = 1.5f;
        var assets = Path.Combine(AppContext.BaseDirectory, "Assets");
        var circuit = new Circuit(Track.All[0].Bends, CarSpec.All[0]);
        var city = new CityBuilder(CityMap.Load(Path.Combine(assets, "City/chicago.json")), circuit, new Random(7), assets);
        var (low, high) = CityBuilder.Border;
        var (width, height) = ((int)((high.X - low.X) / cell) + 40, (int)((high.Y - low.Y) / cell) + 40);
        var seen = new bool[width, height];
        var left = new Queue<Point>();
        Visit(GetCell(circuit.GetCenter(-22)));
        while (left.TryDequeue(out var here))
        {
            foreach (var step in new Point[] { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) })
            {
                Visit(here + step);
            }
        }

        var missed = Tour.Chicago.Where(sight => !Around(sight.Place, sight.Radius * 0.9f).Any(point => seen[point.X, point.Y])).Select(sight => sight.Name);
        string.Join(", ", missed).Should().BeEmpty();
        // looks at the middle of the river and at the lake, and past the border
        foreach (var water in new Vector2[] { new(0, -960), new(-930, 0), new(1100, 300) })
        {
            var spot = GetCell(water);
            seen[spot.X, spot.Y].Should().BeFalse($"{water} is water");
        }

        seen[2, 2].Should().BeFalse();

        void Visit(Point point)
        {
            if (point.X < 0 || point.Y < 0 || point.X >= width || point.Y >= height || seen[point.X, point.Y] || city.Obstacles.FindWayBack(GetPlace(point), 1.1f) is not null)
            {
                return;
            }

            seen[point.X, point.Y] = true;
            left.Enqueue(point);
        }

        Point GetCell(Vector2 place)
        {
            return new Point((int)((place.X - low.X) / cell) + 20, (int)((place.Y - low.Y) / cell) + 20);
        }

        Vector2 GetPlace(Point point)
        {
            return low + (new Vector2(point.X - 20, point.Y - 20) * cell);
        }

        IEnumerable<Point> Around(Vector2 place, float radius)
        {
            var (first, last) = (GetCell(place - new Vector2(radius)), GetCell(place + new Vector2(radius)));
            return from x in Enumerable.Range(first.X, last.X - first.X)
                   from y in Enumerable.Range(first.Y, last.Y - first.Y)
                   where Vector2.Distance(GetPlace(new(x, y)), place) < radius
                   select new Point(x, y);
        }
    }
}
