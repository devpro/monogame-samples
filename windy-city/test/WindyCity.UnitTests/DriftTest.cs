using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public class DriftTest
{
    [Theory]
    [InlineData(1, 60)]
    [InlineData(-1, 60)]
    [InlineData(1, 144)]
    public void HandBrake_StartsADrift_ThatLastsWhileTheWheelIsTurned(int side, int rate)
    {
        var car = CreateFastCar(rate);
        var heading = car.Heading;
        // taps the brake, then only steers with the throttle down
        Drive(car, new Pedals(1, 0, side, true), 0.25f, rate);
        Drive(car, new Pedals(1, 0, side, false), 1.25f, rate);

        // points the nose into the corner, well inside the way the car goes
        (GetSlide(car) * side).Should().BeInRange(0.35f, 0.8f);
        (MathHelper.WrapAngle(heading - car.Heading) * side).Should().BeGreaterThan(0.9f);
        car.Velocity.Length().Should().BeGreaterThan(14);
        car.IsDrifting.Should().BeTrue();
    }

    [Fact]
    public void Drift_Ends_WhenTheWheelIsStraight()
    {
        var car = CreateFastCar(60);
        Drive(car, new Pedals(1, 0, 1, true), 0.5f, 60);
        Drive(car, new Pedals(1, 0, 0, false), 0.9f, 60);

        car.IsDrifting.Should().BeFalse();
        MathF.Abs(GetSlide(car)).Should().BeLessThan(0.08f);
    }

    [Fact]
    public void HandBrake_WithoutSteering_KeepsTheCarStraight()
    {
        var car = CreateFastCar(60);
        var heading = car.Heading;
        Drive(car, new Pedals(0, 0, 0, true), 1, 60);

        car.IsDrifting.Should().BeFalse();
        car.Heading.Should().BeApproximately(heading, 0.01f);
    }

    private static Car CreateFastCar(int rate)
    {
        var car = new Car(CarSpec.All[0], Vector2.Zero, 0);
        Drive(car, new Pedals(1, 0, 0, false), 4, rate);
        return car;
    }

    private static void Drive(Car car, Pedals pedals, float time, int rate)
    {
        for (var i = 0; i < time * rate; i++)
        {
            car.Update(pedals, 1f / rate);
        }
    }

    /// <summary>
    /// Gets the angle between the nose and the way of the car, positive when the nose points to the right of it.
    /// </summary>
    private static float GetSlide(Car car)
    {
        return MathHelper.WrapAngle(Car.GetHeading(car.Velocity) - car.Heading);
    }
}
