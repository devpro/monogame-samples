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

    [Theory]
    [InlineData(30)]
    [InlineData(144)]
    [InlineData(240)]
    public void Update_DrivesTheSame_AtAnyFrameRate(int frameRate)
    {
        var other = new Car(Color.Red, Vector2.Zero, 0);
        for (var second = 0; second < 6; second++)
        {
            var controls = new Controls(second == 4 ? -1 : 1, second % 2);
            Run(_car, controls, 60);
            Run(other, controls, frameRate);
        }

        other.Speed.Should().BeApproximately(_car.Speed, 0.5f);
        MathHelper.WrapAngle(other.Heading - _car.Heading).Should().BeApproximately(0, 0.05f);
        Vector2.Distance(other.Position, _car.Position).Should().BeLessThan(3, "the car drives more than 100 m");

        static void Run(Car car, Controls controls, int frameRate)
        {
            for (var i = 0; i < frameRate; i++)
            {
                car.Update(controls, true, 1f / frameRate);
            }
        }
    }

    private void Drive(Controls controls, bool isOnRoad, float seconds)
    {
        for (var time = 0f; time < seconds; time += Elapsed)
        {
            _car.Update(controls, isOnRoad, Elapsed);
        }
    }
}
