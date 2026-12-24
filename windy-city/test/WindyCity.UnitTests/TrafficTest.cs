using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class TrafficTest
{
    private const float Step = 1 / 60f;

    private static readonly CityMap s_map = CityMap.Load(Path.Combine(AppContext.BaseDirectory, "Assets/City/chicago.json"));
    private static readonly Circuit s_circuit = new(Track.All[0].Bends, CarSpec.All[0]);
    private static readonly CityBuilder s_city = new(s_map, s_circuit, new Random(7));
    private static readonly StreetGraph s_open = new(s_map.Streets, place => s_city.Obstacles.FindWayBack(place, 1.1f) is null);
    private static readonly StreetGraph s_behindWalls = new(s_map.Streets, place => s_city.Obstacles.FindWayBack(place, 1.1f) is null && s_circuit.GetExcess(place) > 3);

    [Fact]
    public void Graph_KeepsMostStreetsOfTheCity()
    {
        var all = new StreetGraph(s_map.Streets, _ => true);
        var (open, total) = (s_open.Ways.Sum(way => way.Length), all.Ways.Sum(way => way.Length));
        open.Should().BeGreaterThan(total * 0.85f);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(200, -500)]
    [InlineData(-400, 300)]
    public void Traffic_DrivesWithoutTouchingAnything(float x, float y)
    {
        var center = new Vector2(x, y);
        var traffic = new Traffic(s_open, new Random(4));
        traffic.Start(center);
        var (walls, touches, moving, samples) = (0, 0, 0, 0);
        for (var i = 0; i < 60 * 90; i++)
        {
            traffic.Update(center, null, Step);
            if (i % 30 != 0)
            {
                continue;
            }

            foreach (var vehicle in traffic.Vehicles)
            {
                samples++;
                moving += vehicle.Speed > 1 ? 1 : 0;
                walls += s_city.Obstacles.FindWayBack(vehicle.Position, 0.8f) is null ? 0 : 1;
                touches += traffic.Vehicles.Count(other => other != vehicle && Vector2.Distance(other.Position, vehicle.Position) < 2) > 0 ? 1 : 0;
            }
        }

        traffic.Vehicles.Count.Should().BeGreaterThan(35);
        (moving / (float)samples).Should().BeGreaterThan(0.35f, "the streets must not fill with cars that wait for ever");
        (walls / (float)samples).Should().BeLessThan(0.005f);
        (touches / (float)samples).Should().BeLessThan(0.01f);
    }

    [Fact]
    public void Traffic_StopsAtARedLight()
    {
        var traffic = new Traffic(s_open, new Random(4));
        traffic.Start(Vector2.Zero);
        var (passed, wrong) = (0, 0);
        var before = new Dictionary<Vehicle, Vector2>();
        var ways = s_open.Ways.Where(way => s_open.FindJunction(way) is not null && way.Length > 30).ToArray();
        for (var i = 0; i < 60 * 60; i++)
        {
            traffic.Update(Vector2.Zero, null, Step);
            foreach (var vehicle in traffic.Vehicles)
            {
                if (before.TryGetValue(vehicle, out var last))
                {
                    foreach (var way in ways.Where(way => Vector2.DistanceSquared(way.Points[^1], vehicle.Position) < 400 && Vector2.Dot(way.EndDirection, vehicle.Body.Forward) > 0.95f))
                    {
                        // counts the cars that go over the start of the crossing
                        var junction = s_open.FindJunction(way)!;
                        var line = way.Points[^1] + (way.EndDirection * MathF.Min(0, Vector2.Dot(junction.Center - way.Points[^1], way.EndDirection) - junction.Radius));
                        var side = MathF.Abs(Vector2.Dot(vehicle.Position - line, new Vector2(-way.EndDirection.Y, way.EndDirection.X)));
                        if (side < way.Street.Width / 2 && Vector2.Dot(last - line, way.EndDirection) < 0 && Vector2.Dot(vehicle.Position - line, way.EndDirection) >= 0)
                        {
                            passed++;
                            // leaves out the cars that pass the line while the light changes
                            wrong += TrafficLights.Get(junction, way.EndDirection, traffic.Time) == LightColor.Red && TrafficLights.Get(junction, way.EndDirection, traffic.Time - 3) == LightColor.Red ? 1 : 0;
                        }
                    }
                }

                before[vehicle] = vehicle.Position;
            }
        }

        passed.Should().BeGreaterThan(40);
        wrong.Should().BeLessThan(passed / 20 + 1);
    }

    [Fact]
    public void Lights_NeverLetBothStreetsGo()
    {
        foreach (var junction in s_open.Junctions)
        {
            for (var time = 0f; time < TrafficLights.Cycle; time += 0.25f)
            {
                var (one, two) = (TrafficLights.Get(junction, Vector2.UnitX, time), TrafficLights.Get(junction, Vector2.UnitY, time));
                (one == LightColor.Red || two == LightColor.Red).Should().BeTrue();
            }
        }
    }

    [Fact]
    public void Traffic_StopsBehindThePlayer()
    {
        var way = s_open.Ways.Where(way => way.Length > 90 && way.Lanes == 1).MinBy(way => way.Points[0].LengthSquared())!;
        var player = new Car(CarSpec.All[0], way.GetPlace(60, way.GetOffset(0)), Car.GetHeading(way.GetPlace(61, 0) - way.GetPlace(60, 0)));
        var vehicle = new Vehicle(s_open, way, 0, 5, VehicleKind.Taxi, 0, 0, new Random(1));
        var horns = new List<float>();
        for (var i = 0; i < 60 * 40; i++)
        {
            vehicle.Update([vehicle], player, 0, Step, s_city.Obstacles, s_city.Pavement);
            if (vehicle.IsHonking)
            {
                horns.Add(i * Step);
            }
        }

        horns.Should().HaveCountGreaterThan(1);
        horns.Zip(horns.Skip(1), (one, two) => two - one).Should().OnlyContain(rest => rest > 6, "a horn must not tire the ears");

        vehicle.Speed.Should().Be(0);
        Vector2.Distance(vehicle.Position, player.Position).Should().BeInRange(5, 12);
    }

    [Theory]
    [InlineData(6)]
    [InlineData(30)]
    public void Vehicle_IsPushedByAHit_AndDrivesOnOrStays(float speed)
    {
        var traffic = new Traffic(s_open, new Random(4));
        traffic.Start(Vector2.Zero);
        var vehicle = traffic.Vehicles.Where(one => one.Kind != VehicleKind.Bus).MinBy(one => one.Position.LengthSquared())!;
        var player = new Car(CarSpec.All[0], vehicle.Position - (vehicle.Body.Forward * 5.5f), vehicle.Body.Heading) { Velocity = vehicle.Body.Forward * (vehicle.Speed + speed) };
        var isStruck = false;
        for (var i = 0; i < 60 * 12; i++)
        {
            Contact.Move(player, new Pedals(0, 1, 0), s_city.Obstacles, Step, s_city.Pavement);
            traffic.Update(Vector2.Zero, player, Step, s_city.Obstacles, s_city.Pavement);
            isStruck |= vehicle.IsStruck;
            float.IsFinite(vehicle.Position.X).Should().BeTrue();
        }

        isStruck.Should().BeTrue();
        (!vehicle.IsStruck || vehicle.IsBroken).Should().BeTrue();
    }

    [Fact]
    public void Traffic_StaysBehindTheWallsInARace()
    {
        var traffic = new Traffic(s_behindWalls, new Random(4));
        var center = s_circuit.GetCenter(100);
        traffic.Start(center);
        for (var i = 0; i < 60 * 40; i++)
        {
            traffic.Update(center, null, Step);
            if (i % 20 == 0)
            {
                traffic.Vehicles.Should().OnlyContain(vehicle => s_circuit.GetExcess(vehicle.Position) > 1.2f);
            }
        }

        traffic.Vehicles.Count.Should().BeGreaterThan(20);
    }
}
