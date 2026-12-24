using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class CircuitTest
{
    private static readonly Circuit s_circuit = new(Track.All[0].Bends, CarSpec.All[0]);
    private static readonly CityMap s_map = CityMap.Load(Path.Combine(AppContext.BaseDirectory, "Assets/City/chicago.json"));

    [Fact]
    public void Loop_IsAsLongAsARealStreetCircuit()
    {
        s_circuit.Length.Should().BeInRange(4500, 6000);
    }

    [Fact]
    public void Loop_PassesTheStreetsInOrder()
    {
        var streets = Enumerable.Range(0, s_circuit.Count).Select(s_circuit.GetStreet).ToList();

        streets.Where((street, i) => i == 0 || streets[i - 1] != street).Should().Equal(
            "Michigan Avenue", "Wacker Drive", "Van Buren Street", "Michigan Avenue", "Congress Plaza", "Columbus Drive", "Monroe Street", "Michigan Avenue");
    }

    [Fact]
    public void Loop_CrossesNoBuilding()
    {
        var hits = from building in s_map.Buildings
                   where building.Base < 5
                   from i in Enumerable.Range(0, s_circuit.Count)
                   where Vector2.Distance(building.Outline[0], s_circuit.GetCenter(i)) < 300
                   from side in new[] { -1, 0, 1 }
                   // leaves room for the concrete of the walls
                   let place = s_circuit.GetCenter(i) + (s_circuit.GetRight(i) * side * (s_circuit.GetHalfWidth(i) + 0.5f))
                   where Polygon.Contains(building.Outline, place)
                   group i by building into hit
                   select $"{hit.Key.Name ?? "?"} at {hit.Key.Outline[0]}, {hit.Key.Height} m high";

        string.Join("; ", hits).Should().BeEmpty();
    }

    [Fact]
    public void Line_StaysBetweenTheWalls()
    {
        Enumerable.Range(0, s_circuit.Count).Should().OnlyContain(i => MathF.Abs(s_circuit.GetSide(s_circuit.GetLine(i), i)) < s_circuit.GetHalfWidth(i) - 1);
    }

    [Fact]
    public void FindWayBack_PushesTheCarBackToTheTrack()
    {
        var place = s_circuit.GetCenter(50) + (s_circuit.GetRight(50) * 12);

        var way = s_circuit.FindWayBack(place, 1, 50);

        Vector2.Dot(way!.Value, s_circuit.GetRight(50)).Should().BeApproximately(-4, 0.2f);
    }

    [Fact]
    public void Driver_FinishesALap_WithoutAHardHit()
    {
        var car = new Car(CarSpec.All[0], s_circuit.GetCenter(-10), Car.GetHeading(s_circuit.GetForward(-10)));
        var (progress, hardest) = (-10f, 0f);
        var clock = new LapClock(s_circuit.Count, progress);
        for (var time = 0f; time < 240 && clock.Last is null; time += 1 / 60f)
        {
            Contact.Move(car, Driver.Drive(car, s_circuit, progress), s_circuit, progress, 1 / 60f);
            progress = s_circuit.FindProgress(car.Position, progress);
            clock.Update(progress, 1 / 60f);
            (hardest, car.LastHit) = (MathF.Max(hardest, car.LastHit), 0);
        }

        clock.Last.Should().BeInRange(80, 200);
        hardest.Should().BeLessThan(6);
    }
}
