using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace NightShift.UnitTests;

public class JobTest(ITestOutputHelper output)
{
    private const float Elapsed = 1 / 60f;

    [Theory]
    [InlineData(JobKind.Taxi, 0.3f)]
    [InlineData(JobKind.Taxi, 0.9f)]
    [InlineData(JobKind.Delivery, 0.3f)]
    [InlineData(JobKind.Delivery, 0.75f)]
    public void Job_PaysTheRightWayToDrive(JobKind kind, float skill)
    {
        var pays = new List<int>();
        for (var seed = 1; seed <= 3; seed++)
        {
            var (job, time, hits) = Work(kind, skill, seed);
            output.WriteLine($"{kind}, skill {skill}, seed {seed}: {job.Done}/{job.Stops.Count} stops in {time:0} s, {job.Pay} credits, {hits} hits");
            pays.Add(job.Pay);
            job.IsOver.Should().BeTrue();
            if (kind == JobKind.Taxi || skill > 0.7f)
            {
                job.Done.Should().Be(job.Stops.Count);
            }
        }

        var isRight = kind == JobKind.Taxi ? skill < 0.5f : skill > 0.5f;
        (isRight ? pays.Average() > 1100 : pays.Average() < 1500).Should().BeTrue();
    }

    /// <summary>
    /// Drives a whole job through the traffic, with stops at each address.
    /// </summary>
    private static (Job Job, float Time, int Hits) Work(JobKind kind, float skill, int seed)
    {
        var random = new Random(seed);
        var start = new Vector2(60, 60);
        var job = new Job(kind, random, start);
        var car = new Car(new CarSetup(kind == JobKind.Taxi ? CarSpec.Cab : CarSpec.Pip, new Tuning()), start, MathHelper.PiOver2);
        var traffic = new Traffic(random, start);
        var (time, hits, stop) = (0f, 0, (JobStop?)null);
        var (route, driver, progress) = ((Route?)null, (Driver?)null, 0f);
        for (; time < 900 && !job.IsOver; time += Elapsed)
        {
            if (stop != job.Next)
            {
                stop = job.Next!;
                route = new Route(new Navigator(stop.Position).GetWay(car.Position), false);
                driver = new Driver(route, car.Setup, skill);
                progress = 0;
            }

            progress = route!.FindProgress(car.Position, progress);
            var left = ((route.Count - 1 - progress) * Route.Spacing) - 2;
            var pedals = driver!.Drive(car, progress, traffic.Cars.Select(other => other.Car), Elapsed);
            pedals = pedals with { Throttle = pedals.Throttle * MathF.Min(1, 0.4f + skill) };
            pedals = left < car.Speed * car.Speed / (2 * 9.5f * skill) || left < 1 ? new Pedals(0, car.Speed > 0.1f ? MathF.Min(1, skill * 1.1f) : 0, pedals.Steering) : pedals;
            Contact.Move(car, pedals, Elapsed);
            traffic.Update(car, Elapsed);
            hits += car.LastHit > 1 ? 1 : 0;
            job.Update(car, car.LastHit, Elapsed);
            car.LastHit = 0;
        }

        return (job, time, hits);
    }
}
