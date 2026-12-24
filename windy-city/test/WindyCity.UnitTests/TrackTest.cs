using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class TrackTest
{
    private static readonly string s_assets = Path.Combine(AppContext.BaseDirectory, "Assets");
    private static readonly CityMap s_map = CityMap.Load(Path.Combine(s_assets, "City/chicago.json"));

    // finds the fast line of each car on each track once, because it takes a moment
    private static readonly Circuit[][] s_circuits =
    [
        .. Track.All.AsParallel().AsOrdered().Select(track => new Circuit(track.Bends, CarSpec.All[0])).Select(first => new[] { first, new Circuit(first, CarSpec.All[1]) })
    ];

    public static TheoryData<int> Tracks => [.. Enumerable.Range(0, Track.All.Count)];

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Track_IsFreeOfHousesAndWater(int number)
    {
        var circuit = s_circuits[number][0];
        var places = Enumerable.Range(0, circuit.Count)
            .SelectMany(i => new[] { -1, 0, 1 }.Select(side => circuit.GetCenter(i) + (circuit.GetRight(i) * side * (circuit.GetHalfWidth(i) + 0.5f)))).ToList();
        var houses = s_map.Buildings.Where(building => building.Base < 5).SelectMany(building => places
            .Where(place => Vector2.Distance(building.Outline[0], place) < 300 && Polygon.Contains(building.Outline, place)).Select(place => $"{building.Name} at {place}"));
        string.Join("; ", houses).Should().BeEmpty();

        var bridges = s_map.Streets.Where(street => street.IsBridge).SelectMany(street => Lines.Resample(street.Points, 2, false).Select(point => (Point: point, Half: street.Width / 2))).ToList();
        var wet = Enumerable.Range(0, circuit.Count).Select(circuit.GetCenter)
            .Where(place => s_map.Water.Count(ring => Polygon.Contains(ring, place)) % 2 == 1 && !bridges.Any(bridge => Vector2.Distance(bridge.Point, place) < bridge.Half + 3));
        wet.Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Track_IsFreeOfWhatTheCityBuilds(int number)
    {
        var circuit = s_circuits[number][0];
        var city = new CityBuilder(s_map, circuit, new Random(7), s_assets);
        // looks near the track only, because the whole city takes too long
        var near = Enumerable.Range(0, circuit.Count).Select(circuit.GetCenter).SelectMany(place => from x in new[] { -1, 0, 1 } from y in new[] { -1, 0, 1 } select GetCell(place) + new Point(x, y)).ToHashSet();
        var inside = city.Walls.Values.Append(city.Solids).SelectMany(shapes => new[] { 0.6f, 2.5f }.SelectMany(shapes.GetOutline))
            .SelectMany(line => new[] { line.From, (line.From + line.To) / 2, line.To }).Where(place => near.Contains(GetCell(place)) && circuit.GetExcess(place) < -0.1f).Distinct().ToList();
        inside.Should().BeEmpty("a car would drive through it in a race");

        static Point GetCell(Vector2 place)
        {
            return new Point((int)MathF.Floor(place.X / 15), (int)MathF.Floor(place.Y / 15));
        }
    }

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Drivers_FinishARace(int number)
    {
        var circuits = s_circuits[number];
        var race = new Race([.. Enumerable.Range(0, 4).Select(i => new Racer($"{i}", new Car(CarSpec.All[i % 2], default, 0), circuits[i % 2], 0.92f - (i * 0.015f)))], 1);
        var hardest = 0f;
        for (var time = 0f; time < 240 && race.Racers.Any(racer => racer.FinishTime is null); time += 1 / 60f)
        {
            var player = race.Player;
            race.Update(Driver.Drive(player.Car, player.Circuit, player.Progress, 0.92f), 1 / 60f);
            (hardest, player.Car.LastHit) = (MathF.Max(hardest, player.Car.LastHit), 0);
        }

        race.Racers.Should().OnlyContain(racer => racer.FinishTime != null);
        hardest.Should().BeLessThan(9);
    }

    [Theory]
    [MemberData(nameof(Tracks))]
    public void Line_StaysBetweenTheWalls(int number)
    {
        var circuit = s_circuits[number][1];
        Enumerable.Range(0, circuit.Count).Should().OnlyContain(i => MathF.Abs(circuit.GetSide(circuit.GetLine(i), i)) < circuit.GetHalfWidth(i) - 1);
    }

    [Theory]
    [InlineData("City Zigzag", 16)]
    [InlineData("Loop Labyrinth", 20)]
    public void Track_TurnsAsOftenAsItsHintSays(string name, int corners)
    {
        var bends = Track.All.Single(track => track.Name == name).Bends;
        var turns = bends.Select((bend, i) =>
        {
            var (before, after) = (bend.Place - bends[(i + bends.Count - 1) % bends.Count].Place, bends[(i + 1) % bends.Count].Place - bend.Place);
            return MathF.Abs(MathHelper.WrapAngle(Car.GetHeading(after) - Car.GetHeading(before)));
        });
        turns.Count(turn => turn > 1.2f).Should().Be(corners);
    }

    [Fact]
    public void Chicane_MakesTheDriversBrake()
    {
        var circuit = s_circuits.Select(circuits => circuits[0]).Last();
        var slowest = Enumerable.Range(0, circuit.Count).Where(i => circuit.GetCenter(i).X > 205 && circuit.GetCenter(i).Y is > -520 and < -400).Min(circuit.GetSpeed);
        (slowest * 3.6f).Should().BeInRange(60, 125);
    }

    [Fact]
    public void Tracks_HaveTheirOwnStart()
    {
        Track.All.Select(track => track.Name).Should().OnlyHaveUniqueItems();
        Track.All.SelectMany(one => Track.All.Where(two => two != one).Select(two => Vector2.Distance(one.Start, two.Start))).Should().OnlyContain(distance => distance > 100);
    }
}
