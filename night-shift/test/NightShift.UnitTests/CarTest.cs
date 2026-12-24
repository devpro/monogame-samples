using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace NightShift.UnitTests;

/// <summary>
/// Measures the cars as a magazine does.
/// </summary>
public class CarTest(ITestOutputHelper output)
{
    private const float Elapsed = 1 / 60f;

    public static TheoryData<string> Names => [.. CarSpec.All.Select(spec => spec.Name)];

    [Theory]
    [MemberData(nameof(Names))]
    public void Car_HasTheNumbersOfARealOne(string name)
    {
        foreach (var level in new[] { 0, 3 })
        {
            var car = Create(name, new Tuning { Engine = level, Tyres = level, Brakes = level, Weight = level });
            var toHundred = Run(car, new Pedals(1, 0, 0), () => car.Speed >= 100 / 3.6f);
            Run(car, new Pedals(1, 0, 0), () => false, 60);
            var top = car.Speed * 3.6f;
            while (car.Speed > 100 / 3.6f)
            {
                car.Update(new Pedals(0, 1, 0), Elapsed);
            }

            var start = car.Position;
            Run(car, new Pedals(0, 1, 0), () => car.Speed <= 0.01f);
            var stop = Vector2.Distance(start, car.Position);
            var side = MeasureSideGrip(name, level);
            output.WriteLine($"{name} level {level}: rating {car.Setup.Rating}, 0-100 in {toHundred:0.0} s, top {top:0} km/h, 100-0 in {stop:0} m, side {side:0.00} g");

            toHundred.Should().BeInRange(2.6f, 11);
            top.Should().BeInRange(170, 330);
            stop.Should().BeInRange(24, 45);
            side.Should().BeInRange(0.85f, 1.35f);
        }
    }

    [Theory]
    [InlineData(30)]
    [InlineData(144)]
    public void Car_DrivesTheSame_AtEachFrameRate(int rate)
    {
        var (car, other) = (Create("Marlow GT"), Create("Marlow GT"));
        Drive(car, 60);
        Drive(other, rate);

        Vector2.Distance(car.Position, other.Position).Should().BeLessThan(1.5f);

        static void Drive(Car car, int rate)
        {
            for (var i = 0; i < 8 * rate; i++)
            {
                var time = i / (float)rate;
                car.Update(new Pedals(time < 5 ? 1 : 0, time > 6 ? 0.6f : 0, time is > 3 and < 6 ? 0.4f : 0), 1f / rate);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Aids_KeepTheCarStraight_WhenTheDriverDoesTooMuch(string name)
    {
        for (var speed = 40; speed <= 160; speed += 40)
        {
            var car = Create(name);
            car.Velocity = car.Forward * speed / 3.6f;
            var angle = 0f;
            for (var i = 0; i < 240; i++)
            {
                // turns fully one way with all the power, then the other way with the brakes
                car.Update(i < 120 ? new Pedals(1, 0, 1) : new Pedals(0, 1, -1), Elapsed);
                angle = MathF.Max(angle, GetBodyAngle(car));
            }

            angle.Should().BeLessThan(25, $"the car stays in hand from {speed} km/h");
        }
    }

    [Fact]
    public void Power_TurnsTheRearCarAround_WithoutAids_AndNotTheFrontOne()
    {
        GetWorstAngle("Marlow GT").Should().BeGreaterThan(40);
        GetWorstAngle("Pip 1.4").Should().BeLessThan(20);

        static float GetWorstAngle(string name)
        {
            var car = Create(name, new Tuning { Engine = 3 });
            car.HasAids = false;
            car.Velocity = car.Forward * 11;
            var angle = 0f;
            for (var i = 0; i < 150; i++)
            {
                car.Update(new Pedals(1, 0, 0.9f), Elapsed);
                angle = MathF.Max(angle, GetBodyAngle(car));
            }

            return angle;
        }
    }

    [Fact]
    public void HandBrake_BringsTheBackAround()
    {
        var car = Create("Pip 1.4");
        car.HasAids = false;
        car.Velocity = car.Forward * 14;

        Run(car, new Pedals(0, 0, 1, true), () => false, 1.2f);

        GetBodyAngle(car).Should().BeGreaterThan(18);
    }

    [Fact]
    public void Brake_StopsTheCar_ThenDrivesBack()
    {
        var car = Create("Pip 1.4");
        car.Velocity = car.Forward * 10;
        Run(car, new Pedals(0, 1, 0), () => false, 4);

        car.Speed.Should().BeInRange(-9.5f, -5);
    }

    [Fact]
    public void Steering_TurnsToItsOwnSide()
    {
        var car = Create("Pip 1.4");
        Run(car, new Pedals(0.6f, 0, 0.5f), () => false, 2);

        car.Heading.Should().BeNegative("the right is a negative angle");
        car.Position.X.Should().BePositive();
    }

    [Fact]
    public void Gearing_GivesAFasterStart_OrAHigherSpeed()
    {
        var (short_, long_) = (Create("Marlow GT", new Tuning { Gearing = -2 }), Create("Marlow GT", new Tuning { Gearing = 2 }));
        var (quick, slow) = (Run(short_, new Pedals(1, 0, 0), () => short_.Speed > 25), Run(long_, new Pedals(1, 0, 0), () => long_.Speed > 25));
        Run(short_, new Pedals(1, 0, 0), () => false, 60);
        Run(long_, new Pedals(1, 0, 0), () => false, 60);
        output.WriteLine($"Short {quick:0.00} s {short_.Speed * 3.6f:0}, long {slow:0.00} s {long_.Speed * 3.6f:0}");

        quick.Should().BeLessThan(slow);
        long_.Speed.Should().BeGreaterThan(short_.Speed);
    }

    private static Car Create(string name, Tuning? tuning = null)
    {
        return new Car(new CarSetup(CarSpec.Find(name), tuning ?? new Tuning()), Vector2.Zero, 0);
    }

    private static float Run(Car car, Pedals pedals, Func<bool> isDone, float limit = 40)
    {
        var time = 0f;
        for (; time < limit && !isDone(); time += Elapsed)
        {
            car.Update(pedals, Elapsed);
        }

        return time;
    }

    private static float GetBodyAngle(Car car)
    {
        return car.Velocity.Length() < 2 ? 0
            : MathHelper.ToDegrees(MathF.Abs(MathF.Acos(MathHelper.Clamp(Vector2.Dot(Vector2.Normalize(car.Velocity), car.Forward), -1, 1))));
    }

    private static float MeasureSideGrip(string name, int level)
    {
        var car = Create(name, new Tuning { Tyres = level });
        car.Velocity = car.Forward * 18;
        var sum = 0f;
        for (var i = 0; i < 300; i++)
        {
            car.Update(new Pedals(car.Speed < 18 ? 0.6f : 0, 0, 1), Elapsed);
            sum += i >= 150 ? MathF.Abs(car.TurnRate * car.Speed) / 150 : 0;
        }

        return sum / CarSetup.Gravity;
    }
}
