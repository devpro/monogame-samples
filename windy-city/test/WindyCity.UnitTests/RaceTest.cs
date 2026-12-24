using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public class RaceTest
{
    private const float Step = 1 / 60f;

    // are the cars that the game gives to the rivals
    private static readonly CarSpec[] s_fast = [.. CarSpec.All.Where(spec => spec.IsFast)];

    private static readonly Circuit[] s_circuits = CreateCircuits();

    [Fact]
    public void Update_HoldsTheCars_UntilTheCountdownEnds()
    {
        var race = CreateRace(0.9f);
        var place = race.Player.Car.Position;
        Run(race, new Pedals(1, 0, 0), Race.CountdownTime - 0.1f);
        race.Player.Car.Position.Should().Be(place);
        race.GetPlace(race.Player).Should().Be(4);

        Run(race, new Pedals(1, 0, 0), 2);
        race.Player.Car.Speed.Should().BeGreaterThan(5);
        race.Racers.Should().OnlyContain(racer => racer.Car.Speed > 5);
    }

    [Theory]
    [InlineData(0.84f, 0)]
    [InlineData(0.92f, 0)]
    [InlineData(0.98f, 0)]
    [InlineData(0.92f, 2)]
    [InlineData(0.98f, 3)]
    public void Rivals_FinishTheRace_WithoutStanding(float pace, int first)
    {
        var race = CreateRace(pace, first);
        var player = race.Player;
        var slowest = float.MaxValue;
        for (var time = 0f; time < 300 && race.Racers.Any(racer => racer.FinishTime is null); time += Step)
        {
            race.Update(Driver.Drive(player.Car, player.Circuit, player.Progress, 0.9f), Step);
            if (race.Time > 6)
            {
                slowest = MathF.Min(slowest, race.Racers.Skip(1).Where(racer => racer.FinishTime is null).Select(racer => racer.Car.Speed).DefaultIfEmpty(99).Min());
            }
        }

        race.Racers.Should().OnlyContain(racer => racer.FinishTime > 80 && racer.FinishTime < 220);
        slowest.Should().BeGreaterThan(3);
        race.Order.Select(racer => racer.FinishTime).Should().BeInAscendingOrder();
    }

    [Fact]
    public void Rivals_AreFaster_OnAHigherLevel()
    {
        var times = new[] { 0.84f, 0.92f, 0.98f }.AsParallel().AsOrdered().Select(pace =>
        {
            var race = CreateRace(pace);
            // leaves the player on the grid, so that nobody waits
            for (var time = 0f; time < 300 && race.Racers.Skip(1).Any(racer => racer.FinishTime is null); time += Step)
            {
                race.Update(default, Step);
            }

            return race.Order[0].FinishTime;
        }).ToList();
        times.Should().BeInDescendingOrder().And.NotContainNulls();
    }

    [Fact]
    public void Rivals_PassACarThatStands()
    {
        var race = CreateRace(0.92f);
        var (car, circuit) = (race.Player.Car, race.Player.Circuit);
        car.Place(circuit.GetLine(60), Car.GetHeading(circuit.GetForward(60)));
        race.Player.Progress = 60;
        Run(race, default, Race.CountdownTime + 25);

        race.Racers.Skip(1).Should().OnlyContain(racer => racer.Progress > 80);
        Vector2.Distance(car.Position, circuit.GetLine(60)).Should().BeLessThan(1);
    }

    [Fact]
    public void Collide_PushesTheCarsApart_AndKeepsTheMomentum()
    {
        var (one, two) = (new Car(CarSpec.All[0], new(0, 4), 0), new Car(CarSpec.All[1], new(0.3f, 0), 0));
        one.Velocity = new Vector2(0, -20);
        two.Velocity = new Vector2(0, -10);
        var before = (one.Velocity * one.Setup.Mass) + (two.Velocity * two.Setup.Mass);

        Contact.Collide(one, two);

        var after = (one.Velocity * one.Setup.Mass) + (two.Velocity * two.Setup.Mass);
        Vector2.Distance(before, after).Should().BeLessThan(20);
        one.Speed.Should().BeLessThan(two.Speed);
        one.LastHit.Should().BeGreaterThan(5);
    }

    private static Circuit[] CreateCircuits()
    {
        var first = new Circuit(Track.All[0].Bends, s_fast[0]);
        return [first, .. s_fast.Skip(1).Select(spec => new Circuit(first, spec))];
    }

    /// <param name="first">The car of the player, when the cars differ. The rivals take the next ones.</param>
    private static Race CreateRace(float pace, int first = 0)
    {
        return new Race(
            [
                .. Enumerable.Range(0, 4).Select(i =>
                {
                    var model = first == 0 ? i % 2 : (first + i) % s_fast.Length;
                    return new Racer($"{i}", new Car(s_fast[model], default, 0), s_circuits[model], i == 0 ? 0 : pace - ((i - 1) * 0.015f));
                })
            ],
            1);
    }

    private static void Run(Race race, Pedals pedals, float time)
    {
        for (var i = 0; i < time / Step; i++)
        {
            race.Update(pedals, Step);
        }
    }
}
