using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace CarRace.UnitTests;

public class CarTest
{
    private const float Elapsed = 1 / 60f;

    private readonly Car _car = new(Color.Red, Vector2.Zero, 0);

    [Fact]
    public void Update_WithThrottle_ReachesTheRoadSpeed()
    {
        Drive(new Controls(1, 0), true, 10);

        _car.Speed.Should().BeApproximately(Car.RoadSpeed, 0.5f);
        _car.Position.Y.Should().BeNegative("a heading of zero looks at -Z");
    }

    [Fact]
    public void Update_OnGrass_SlowsTheCar()
    {
        Drive(new Controls(1, 0), true, 10);
        Drive(new Controls(1, 0), false, 5);

        _car.Speed.Should().BeLessThan(Car.GrassSpeed + 1);
    }

    [Fact]
    public void Update_SteeringRight_GoesRight()
    {
        Drive(new Controls(1, 1), true, 1);

        _car.Position.X.Should().BePositive();
    }

    [Fact]
    public void Update_WithoutSpeed_DoesNotTurn()
    {
        Drive(new Controls(0, 1), true, 1);

        _car.Heading.Should().Be(0);
    }

    private void Drive(Controls controls, bool isOnRoad, float seconds)
    {
        for (var time = 0f; time < seconds; time += Elapsed)
        {
            _car.Update(controls, isOnRoad, Elapsed);
        }
    }
}
