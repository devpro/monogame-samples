using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public class WeatherTest
{
    [Theory]
    [InlineData(Handling.Easy)]
    [InlineData(Handling.Sport)]
    [InlineData(Handling.Real)]
    public void Road_IsLongerToStop_InRainAndMoreInSnow(Handling handling)
    {
        var (dry, rain, snow) = (Stop(Sky.Sun), Stop(Sky.Rain), Stop(Sky.Snow));

        dry.Should().BeInRange(19, 34);
        rain.Should().BeInRange(dry * 1.15f, dry * 1.6f);
        snow.Should().BeInRange(rain * 1.2f, dry * 2.4f);

        float Stop(Sky sky)
        {
            var car = new Car(CarSpec.All[0], Vector2.Zero, 0) { Handling = handling };
            for (var i = 0; i < 1200 && car.Speed < 100 / 3.6f; i++)
            {
                car.Update(new Pedals(1, 0, 0), 1 / 60f);
            }

            car.RoadGrip = new Weather(sky, false).Grip;
            var start = car.Position;
            for (var i = 0; i < 900 && car.Speed > 0.1f; i++)
            {
                car.Update(new Pedals(0, 1, 0), 1 / 60f);
            }

            return Vector2.Distance(start, car.Position);
        }
    }

    [Theory]
    [InlineData(0, Handling.Easy, Sky.Rain)]
    [InlineData(1, Handling.Easy, Sky.Rain)]
    [InlineData(0, Handling.Easy, Sky.Snow)]
    [InlineData(1, Handling.Easy, Sky.Snow)]
    [InlineData(0, Handling.Sport, Sky.Rain)]
    [InlineData(0, Handling.Sport, Sky.Snow)]
    [InlineData(1, Handling.Sport, Sky.Snow)]
    public void Driver_FinishesALap_InBadWeather(int model, Handling handling, Sky sky)
    {
        var grip = new Weather(sky, false).Grip;
        var circuit = new Circuit(Track.All[0].Bends, CarSpec.All[model]) { RoadGrip = grip };
        var car = new Car(CarSpec.All[model], circuit.GetCenter(-10), Car.GetHeading(circuit.GetForward(-10))) { Handling = handling, RoadGrip = grip };
        var (progress, hardest) = (-10f, 0f);
        var clock = new LapClock(circuit.Count, progress);
        for (var time = 0f; time < 260 && clock.Last is null; time += 1 / 60f)
        {
            Contact.Move(car, Driver.Drive(car, circuit, progress), circuit, progress, 1 / 60f);
            progress = circuit.FindProgress(car.Position, progress);
            clock.Update(progress, 1 / 60f);
            (hardest, car.LastHit) = (MathF.Max(hardest, car.LastHit), 0);
        }

        clock.Last.Should().BeInRange(120, 220);
        hardest.Should().BeLessThan(7);
    }

    [Theory]
    [InlineData(Sky.Rain)]
    [InlineData(Sky.Snow)]
    public void Drops_StayAroundTheEye_AndInTheWorld(Sky sky)
    {
        var fall = new Precipitation(200, new Random(1));
        var eye = new Vector3(520, 2, -340);
        var first = fall.GetDrops(sky, eye, Vector3.Zero, 100).ToArray();
        first.Should().OnlyContain(drop => MathF.Abs(drop.Place.X - 520) <= 13.01f && MathF.Abs(drop.Place.Y - 2) <= 6.51f && MathF.Abs(drop.Place.Z + 340) <= 13.01f);

        // moves the eye alone, and most drops stay where they are
        var second = fall.GetDrops(sky, eye + new Vector3(1, 0, 0), Vector3.Zero, 100).ToArray();
        first.Zip(second).Count(pair => Vector3.Distance(pair.First.Place, pair.Second.Place) < 0.01f).Should().BeGreaterThan(180);
    }
}
