using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace NightShift.UnitTests;

public class TrafficTest(ITestOutputHelper output)
{
    private const float Elapsed = 1 / 60f;

    [Fact]
    public void Crossings_JoinAllTheStreets()
    {
        output.WriteLine($"{Crossing.All.Count} crossings, {Crossing.All.Count(crossing => crossing.HasLights)} with lights");

        Crossing.All.SelectMany(crossing => new[] { crossing.First.Road, crossing.Second.Road }).Distinct().Should().HaveCount(Streets.All.Count);
    }

    [Fact]
    public void Lights_NeverLetBothRoadsGo()
    {
        foreach (var crossing in Crossing.All.Where(crossing => crossing.HasLights))
        {
            for (var time = 0f; time < 40; time += 0.1f)
            {
                new[] { crossing.First, crossing.Second }.Count(arm => crossing.GetSignal(arm.Road, time) != Signal.Stop).Should().BeLessThan(2);
            }
        }
    }

    [Theory]
    [InlineData(1, 0, 0)]
    [InlineData(2, -240, 60)]
    [InlineData(3, 0, -300)]
    [InlineData(4, 430, 40)]
    public void Traffic_Flows_WithoutAnyHit(int seed, float x, float y)
    {
        // parks the player on the pavement, where nobody drives
        var player = new Car(new CarSetup(CarSpec.Pip, new Tuning()), new Vector2(x, y) + new Vector2(10, 10), 0);
        var traffic = new Traffic(new Random(seed), player.Position);
        var (hits, moving, longest, excess) = (0, 0, 0f, float.NegativeInfinity);
        const int steps = 120 * 60;
        for (var i = 0; i < steps; i++)
        {
            traffic.Update(player, Elapsed);
            foreach (var car in traffic.Cars)
            {
                hits += car.Car.LastHit > 0.5f ? 1 : 0;
                moving += car.Car.Speed > 1 ? 1 : 0;
                longest = MathF.Max(longest, car.StillTime);
                excess = i % 10 == 0 ? MathF.Max(excess, Streets.GetExcess(car.Car.Position)) : excess;
            }
        }

        var share = moving / (float)(steps * Traffic.Count);
        output.WriteLine($"seed {seed}: {hits} hits, {share:P0} moving, longest stop {longest:0} s, excess {excess:0.0} m");
        hits.Should().Be(0);
        share.Should().BeGreaterThan(0.5f);
        longest.Should().BeLessThan(30);
        excess.Should().BeLessThan(-0.6f, "the cars stay on the asphalt");
    }

    [Fact]
    public void Traffic_WaitsBehindThePlayer()
    {
        var player = new Car(new CarSetup(CarSpec.Pip, new Tuning()), new Vector2(-3.5f, 0), MathHelper.Pi);
        var traffic = new Traffic(new Random(5), player.Position);
        var hits = 0;
        for (var i = 0; i < 120 * 60; i++)
        {
            traffic.Update(player, Elapsed);
            hits += player.LastHit > 0.3f ? 1 : 0;
        }

        hits.Should().Be(0);
        traffic.Cars.Min(car => Vector2.Distance(car.Car.Position, player.Position)).Should().BeInRange(4.5f, 40);
    }
}
