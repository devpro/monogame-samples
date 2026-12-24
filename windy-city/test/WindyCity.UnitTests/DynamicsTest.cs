using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public class DynamicsTest
{
    private static readonly Circuit s_first = new(Track.All[0].Bends, CarSpec.All[0]);

    public static IEnumerable<TheoryDataRow<int, Handling>> EveryCar =>
        from model in Enumerable.Range(0, CarSpec.All.Length) from handling in Enum.GetValues<Handling>() select new TheoryDataRow<int, Handling>(model, handling);

    [Fact]
    public void Tyre_SharesItsGrip_BetweenBrakingAndTurning()
    {
        var turning = Tyre.GetForce(20, -2.6f, 20, 1000);
        var both = Tyre.GetForce(20, -2.6f, 18, 1000);
        var locked = Tyre.GetForce(20, -2.6f, 0, 1000);

        turning.Right.Should().BeInRange(950, 1000);
        both.Right.Should().BeInRange(550, 850);
        both.Ahead.Should().BeLessThan(-500);
        locked.Right.Should().BeLessThan(200, "a wheel that does not turn does not steer");
        new Vector2(locked.Ahead, locked.Right).Length().Should().BeInRange(800, 900);
    }

    [Theory]
    [InlineData(Handling.Sport)]
    [InlineData(Handling.Real)]
    public void Brakes_LockTheWheels_OnlyWithoutHelp(Handling handling)
    {
        var car = CreateFastCar(0, handling, 28);
        var (start, least) = (car.Position, 1f);
        for (var time = 0f; car.Speed > 0 && time < 8; time += 1 / 60f)
        {
            car.Update(new Pedals(0, 1, 0), 1 / 60f);
            least = car.Speed > 8 ? MathF.Min(least, car.FrontSpin / car.Speed) : least;
        }

        Vector2.Distance(start, car.Position).Should().BeInRange(19, 38);
        if (handling == Handling.Sport)
        {
            least.Should().BeGreaterThan(0.7f);
        }
        else
        {
            least.Should().Be(0);
        }
    }

    [Theory]
    [MemberData(nameof(EveryCar))]
    public void Brakes_KeepTheCarStraight_WithAnUnsteadyThumb(int model, Handling handling)
    {
        // holds the stick a little aside, corrects for a moment, and moves from side to side
        foreach (var steer in new Func<float, float>[] { _ => 0.1f, time => time < 0.2f ? 0.6f : 0, time => MathF.Sin(time * 9) * 0.3f })
        {
            foreach (var speed in new[] { 25f, 45f })
            {
                var car = CreateFastCar(model, handling, speed);
                var widest = 0f;
                for (var time = 0f; car.Speed > 4 && time < 8; time += 1 / 60f)
                {
                    car.Update(new Pedals(0, 1, steer(time)), 1 / 60f);
                    widest = MathF.Max(widest, MathF.Abs(GetSlide(car)));
                }

                widest.Should().BeLessThan(0.12f, $"the brake alone starts no slide at {speed} m/s");
            }
        }
    }

    [Theory]
    [InlineData(1, 60)]
    [InlineData(-1, 60)]
    [InlineData(1, 144)]
    public void HandBrake_StartsASlide_ThatPowerHolds(int side, int rate)
    {
        var car = CreateFastCar(0, Handling.Sport, 20, rate);
        Drive(car, new Pedals(0, 0, side, true), 0.18f, rate);
        Drive(car, new Pedals(1, 0, side), 1.3f, rate);

        (GetSlide(car) * side).Should().BeInRange(0.35f, 0.9f);
        car.IsDrifting.Should().BeTrue();

        // lets the wheel go, and the car finds its way back
        Drive(car, new Pedals(0.6f, 0, 0), 1.5f, rate);
        MathF.Abs(GetSlide(car)).Should().BeLessThan(0.08f);
        car.IsDrifting.Should().BeFalse();
    }

    [Theory]
    [InlineData(0, Handling.Sport)]
    [InlineData(0, Handling.Real)]
    [InlineData(1, Handling.Sport)]
    [InlineData(1, Handling.Real)]
    public void Slide_IsCaught_WithTheWheelAgainstIt(int model, Handling handling)
    {
        var car = CreateFastCar(model, handling, 20);
        Drive(car, new Pedals(0, 0, 1, true), 0.2f);
        Drive(car, new Pedals(0.7f, 0, 1), 0.2f);
        var widest = 0f;
        for (var i = 0; i < 150; i++)
        {
            var slide = GetSlide(car);
            widest = MathF.Max(widest, slide);
            car.Update(new Pedals(0.6f, 0, MathHelper.Clamp(slide * -4, -1, 1)), 1 / 60f);
        }

        widest.Should().BeInRange(0.3f, 0.9f);
        MathF.Abs(GetSlide(car)).Should().BeLessThan(0.1f);
    }

    [Fact]
    public void Power_PushesTheBackOut_OnlyWithDrivenRearWheels()
    {
        var slides = new[] { 0, 1 }.Select(model =>
        {
            var car = CreateFastCar(model, Handling.Sport, 14);
            Drive(car, new Pedals(0.2f, 0, 0.8f), 0.5f);
            var widest = 0f;
            for (var i = 0; i < 120; i++)
            {
                car.Update(new Pedals(1, 0, 0.8f), 1 / 60f);
                widest = MathF.Max(widest, GetSlide(car));
            }

            return widest;
        }).ToArray();

        slides[0].Should().BeInRange(0.25f, 0.7f);
        slides[1].Should().BeLessThan(0.12f);
    }

    [Fact]
    public void Body_DivesUnderBraking_AndSwingsBack()
    {
        var car = CreateFastCar(0, Handling.Sport, 25);
        Drive(car, new Pedals(0, 1, 0), 0.5f);
        car.Lean.Y.Should().BeLessThan(-9);
        for (var i = 0; i < 240 && car.Speed > 0; i++)
        {
            car.Update(new Pedals(0, 1, 0), 1 / 60f);
        }

        var highest = 0f;
        for (var i = 0; i < 60; i++)
        {
            car.Update(default, 1 / 60f);
            highest = MathF.Max(highest, car.Lean.Y);
        }

        highest.Should().BeGreaterThan(0.5f);
        car.Speed.Should().BeApproximately(0, 0.001f);
    }

    [Theory]
    [MemberData(nameof(EveryCar))]
    public void Driver_FinishesALap_WithRealTyres(int model, Handling handling)
    {
        var circuit = new Circuit(s_first, CarSpec.All[model]);
        var car = new Car(CarSpec.All[model], circuit.GetCenter(-10), Car.GetHeading(circuit.GetForward(-10))) { Handling = handling };
        var (progress, hardest) = (-10f, 0f);
        var clock = new LapClock(circuit.Count, progress);
        for (var time = 0f; time < 200 && clock.Last is null; time += 1 / 60f)
        {
            Contact.Move(car, Driver.Drive(car, circuit, progress), circuit, progress, 1 / 60f);
            progress = circuit.FindProgress(car.Position, progress);
            clock.Update(progress, 1 / 60f);
            (hardest, car.LastHit) = (MathF.Max(hardest, car.LastHit), 0);
        }

        // gives the taxi and the small Lasley more time, because they are slow
        clock.Last.Should().BeInRange(80, CarSpec.All[model].IsFast ? 150 : 175);
        hardest.Should().BeLessThan(6);
    }

    [Fact]
    public void Traces_AreLeftByLockedWheelsOnly()
    {
        var (car, traces) = (CreateFastCar(0, Handling.Real, 25), new TyreTraces());
        for (var i = 0; i < 30; i++)
        {
            car.Update(new Pedals(0.2f, 0, 0), 1 / 60f);
            traces.Update(car, 1 / 60f);
        }

        traces.Marks.Should().BeEmpty();
        for (var i = 0; i < 60; i++)
        {
            car.Update(new Pedals(0, 1, 0), 1 / 60f);
            traces.Update(car, 1 / 60f);
        }

        traces.Marks.Count.Should().BeInRange(30, 250);
    }

    private static Car CreateFastCar(int model, Handling handling, float speed, int rate = 60)
    {
        var car = new Car(CarSpec.All[model], Vector2.Zero, 0) { Handling = handling };
        for (var i = 0; i < 20 * rate && car.Speed < speed; i++)
        {
            car.Update(new Pedals(1, 0, 0), 1f / rate);
        }

        Drive(car, new Pedals(0.3f, 0, 0), 0.1f, rate);
        return car;
    }

    private static void Drive(Car car, Pedals pedals, float time, int rate = 60)
    {
        for (var i = 0; i < MathF.Round(time * rate); i++)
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
