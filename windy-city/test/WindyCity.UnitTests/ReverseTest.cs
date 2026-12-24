using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public class ReverseTest
{
    [Theory]
    [InlineData(0, Handling.Sport, 1, 0, 60)]
    [InlineData(0, Handling.Real, 1, 0, 60)]
    [InlineData(0, Handling.Easy, 1, 0, 60)]
    [InlineData(1, Handling.Sport, 1, 0, 60)]
    [InlineData(1, Handling.Real, 1, 0, 144)]
    [InlineData(0, Handling.Sport, 1, 0, 144)]
    [InlineData(0, Handling.Sport, 0.4f, 0, 60)]
    [InlineData(0, Handling.Sport, 1, 0.03f, 60)]
    [InlineData(1, Handling.Easy, 1, 0.03f, 60)]
    public void Brake_DrivesBack_OnceTheCarStands(int model, Handling handling, float brake, float rest, int rate)
    {
        var car = new Car(CarSpec.All[model], Vector2.Zero, 0) { Handling = handling };
        for (var i = 0; i < 3 * rate; i++)
        {
            car.Update(new Pedals(1, 0, 0), 1f / rate);
        }

        // keeps the brake down, first to stop and then to drive back
        for (var i = 0; i < 9 * rate; i++)
        {
            car.Update(new Pedals(rest, brake, 0), 1f / rate);
        }

        car.Speed.Should().BeLessThan(-3);
        for (var i = 0; i < 2 * rate; i++)
        {
            car.Update(new Pedals(1, 0, 0), 1f / rate);
        }

        car.Speed.Should().BeGreaterThan(3, "the throttle drives ahead again");
    }

    [Theory]
    [InlineData(0, Handling.Sport)]
    [InlineData(0, Handling.Real)]
    [InlineData(0, Handling.Easy)]
    [InlineData(1, Handling.Sport)]
    [InlineData(1, Handling.Real)]
    [InlineData(1, Handling.Easy)]
    [InlineData(2, Handling.Sport)]
    [InlineData(3, Handling.Sport)]
    public void Brake_DrivesBackQuickly_FromTheStart(int model, Handling handling)
    {
        var car = new Car(CarSpec.All[model], Vector2.Zero, 0) { Handling = handling };
        for (var i = 0; i < 60; i++)
        {
            car.Update(new Pedals(0, 1, 0), 1 / 60f);
        }

        // lets the heavy taxi start more slowly, because its tyres hold less
        (car.Speed * 3.6f).Should().BeInRange(-25, CarSpec.All[model].IsFast ? -13 : -10, "a car that stands before a wall must get away");
        for (var i = 0; i < 240; i++)
        {
            car.Update(new Pedals(0, 1, 0.5f), 1 / 60f);
        }

        (car.Speed * 3.6f).Should().BeInRange(-55, -35);
        // follows its wheels, and does not spin around
        MathF.Abs(car.TurnRate).Should().BeInRange(0.05f, 1.6f);
    }
}
