using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace CarRace.UnitTests;

public class RaceTest
{
    private const float Elapsed = 1 / 60f;

    [Fact]
    public void LapCounter_CountsAFullLap()
    {
        var counter = new LapCounter();

        for (var i = 0; i <= 100; i++)
        {
            counter.Update(i % 100 / 100f);
        }

        counter.Laps.Should().Be(1);
    }

    [Fact]
    public void LapCounter_IgnoresAUTurnOnTheLine()
    {
        var counter = new LapCounter();

        counter.Update(0.02f);
        counter.Update(0.98f);
        counter.Progress.Should().BeNegative();
        counter.Update(0.02f);

        counter.Laps.Should().Be(0);
    }

    [Fact]
    public void Update_DuringTheCountdown_KeepsTheCarsStill()
    {
        var race = new Race(new Random(1));
        var start = race.Player.Car.Position;

        race.Update(new Controls(1, 0), Elapsed);

        race.Player.Car.Position.Should().Be(start);
    }

    [Fact]
    public void AutomaticCars_AreFast_WhenThePlayerIsClose()
    {
        var race = new Race(new Random(1));

        // lets the first rival lead the player by a small part of a lap only
        for (var time = 0f; time < 120 && race.Racers[1].FinishTime is null; time += Elapsed)
        {
            race.Update(default, Elapsed);
            race.Player.Car.Position = race.Racers[1].Car.Position + (Vector2.One * 5);
        }

        race.Racers[1].BestLap.Should().BeLessThan(26);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AutomaticCars_FinishTheRaceOnTheRoad(int seed)
    {
        var race = new Race(new Random(seed));
        var updates = 0;
        var updatesOnGrass = 0;

        for (var time = 0f; time < 180; time += Elapsed)
        {
            race.Update(default, Elapsed);
            foreach (var racer in race.Racers.Skip(1))
            {
                updates++;
                updatesOnGrass += race.Track.GetDistance(racer.Car.Position) > Track.HalfWidth ? 1 : 0;
            }
        }

        race.Racers.Skip(1).Should().OnlyContain(racer => racer.FinishTime != null);
        race.PlayerRank.Should().Be(4);
        (updatesOnGrass / (float)updates).Should().BeLessThan(0.05f);
    }
}
