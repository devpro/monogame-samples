using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace CometKarts.UnitTests;

public class KartRaceTest(ITestOutputHelper output)
{
    private readonly KartRace _race = CreateStartedRace();

    public static TheoryData<int, int> Races { get; } = new MatrixTheoryData<int, int>(Enumerable.Range(0, World.All.Count), [30, 60, 144]);

    [Theory]
    [MemberData(nameof(Races))]
    public void Race_EndsInEveryWorld_AtAnyFrameRate(int world, int frameRate)
    {
        var race = new KartRace(new Random(1), World.All[world]);
        var pilot = new Pilot(race);
        var (hits, lost, air, off) = (0, 0f, 0f, 0f);
        for (var i = 0; i < 300 * frameRate && race.Racers.Any(racer => racer.FinishTime is null); i++)
        {
            race.Update(pilot.Play(1f / frameRate), 1f / frameRate);
            hits += race.TakeEvents().Count(item => item.Kind == RaceEventKind.Hit);
            foreach (var racer in race.Racers.Where(racer => racer.FinishTime is null))
            {
                air += racer.Kart.IsAirborne ? 1f / frameRate : 0;
                off += race.Track.GetDistance(racer.Kart.Position) > Track.HalfWidth + 0.5f ? 1f / frameRate : 0;
                lost += race.Track.GetDistance(racer.Kart.Position) > 20 ? 1f / frameRate : 0;
            }
        }

        output.WriteLine($"{World.All[world].Name} {frameRate}: {string.Join(", ", race.Rank().Select(racer => $"{racer.Kart.Driver.Name} {racer.FinishTime:0.0}"))}; "
            + $"best lap {race.Racers.Min(racer => racer.BestLap):0.0}, hits {hits}, air {air:0.0}, off {off:0.0}, lost {lost:0.0}");
        race.Racers.Should().OnlyContain(racer => racer.FinishTime < 200);
        race.Rank().Last().FinishTime.Should().BeLessThan(race.Rank().First().FinishTime!.Value * 1.25f, "the race stays open");
        lost.Should().BeLessThan(5, "a kart that leaves the road comes back soon");
        hits.Should().BeGreaterThan(0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Drift_IsWorthIt_InEveryWorld(int world)
    {
        var (careful, _) = PlayRaces(world, false);
        var (drifting, rank) = PlayRaces(world, true);

        output.WriteLine($"{World.All[world].Name}: {careful:0.0} without a drift, {drifting:0.0} with, position {rank:0.0}");
        drifting.Should().BeLessThan(careful);
        rank.Should().BeInRange(1.1, 3.5, "a good player wins often, but not always");
    }

    [Fact]
    public void Roads_NeverComeTooCloseToThemselves()
    {
        foreach (var track in World.All.Select(world => new Track(world)))
        {
            for (var i = 0; i < track.Count; i++)
            {
                for (var j = i + 24; j < Math.Min(track.Count, i + track.Count - 24); j++)
                {
                    Vector2.Distance(track[i], track[j]).Should().BeGreaterThan((Track.HalfWidth * 2) + 6, $"{track.World.Name} {track[i]} and {track[j]}");
                }
            }
        }
    }

    [Fact]
    public void Border_KeepsAKartNearTheRoad()
    {
        var farthest = 0f;
        for (var i = 0; i < 600; i++)
        {
            _race.Player.Kart.Boost(1);
            _race.Update(new Orders(1, 0), 1 / 60f);
            farthest = MathF.Max(farthest, _race.Track.GetDistance(_race.Player.Kart.Position));
        }

        farthest.Should().BeInRange(KartRace.Border - 0.5f, KartRace.Border + 0.5f);
    }

    [Fact]
    public void Corners_AreWideEnoughForTheRoad()
    {
        foreach (var track in World.All.Select(world => new Track(world)))
        {
            for (var i = 0; i < track.Count; i++)
            {
                // holds as long as the inner edge never goes backwards
                var (from, to) = (track[i], track[i + 1]);
                foreach (var side in (float[])[-Landscape.RoadEdge, Landscape.RoadEdge])
                {
                    var step = to + (track.GetRight(i + 1) * side) - from - (track.GetRight(i) * side);
                    Vector2.Dot(step, track.GetDirection(i)).Should().BeGreaterThan(0, $"{track.World.Name} {i} {track[i]}");
                }
            }
        }
    }

    [Fact]
    public void Roads_AreSmooth()
    {
        foreach (var track in World.All.Select(world => new Track(world)))
        {
            for (var i = 0; i < track.Count; i++)
            {
                var step = (track[i + 1] - track[i]) / 8;
                var slopes = Enumerable.Range(0, 8).Select(part => track.GetHeight(track[i] + (step * (part + 1))) - track.GetHeight(track[i] + (step * part)))
                    .Select(climb => climb / step.Length()).ToList();
                (slopes.Max() - slopes.Min()).Should().BeLessThan(0.03f, $"{track.World.Name} {i}");
            }
        }
    }

    [Fact]
    public void Box_GivesAnItem_ThenComesBack()
    {
        // is in the last row, where the others are not yet
        var box = _race.Boxes[^1];
        _race.Player.Kart.Position = box.Position;

        Play(default, 0.02f);

        _race.Player.Item.Should().NotBeNull();
        box.IsReady.Should().BeFalse();
        _race.Player.Kart.Position = _race.Track[0];
        Play(default, 4.1f);
        box.IsReady.Should().BeTrue();
    }

    [Fact]
    public void Comet_HitsTheKartAhead()
    {
        // leaves the grid first, where the karts are side by side
        Play(new Orders(1, 0), 1.5f);
        _race.Player.Item = Item.Comet;

        var kinds = Play(new Orders(1, 0, IsItemPressed: true), 4);

        kinds.Should().Contain([RaceEventKind.Launch, RaceEventKind.Hit]);
        _race.Player.Item.Should().BeNull();
    }

    [Fact]
    public void Jelly_MakesTheOthersSpin_ButNotItsOwner()
    {
        _race.Player.Item = Item.Jelly;
        Play(new Orders(1, 0, IsItemPressed: true), 0.1f);
        var jelly = _race.Jellies.Should().ContainSingle().Which;
        _race.Player.Kart.SpinTime.Should().Be(0);

        _race.Racers[3].Kart.Position = jelly.Position;
        _race.Racers[3].Kart.Place(_race.Track);
        Play(new Orders(1, 0), 0.02f).Should().Contain(RaceEventKind.Hit);

        _race.Jellies.Should().BeEmpty();
    }

    [Fact]
    public void Hourglass_SlowsTheOthers()
    {
        _race.Player.Item = Item.Hourglass;

        Play(new Orders(1, 0, IsItemPressed: true), 0.05f);

        _race.Racers.Skip(1).Should().OnlyContain(racer => racer.Kart.SlowTime > 2);
        _race.Player.Kart.SlowTime.Should().Be(0);
    }

    [Fact]
    public void Items_HelpTheLast_AndProtectTheFirst()
    {
        var random = new Random(1);

        var first = Enumerable.Range(0, 500).Select(_ => KartRace.PickItem(1, 6, random)).ToList();
        var last = Enumerable.Range(0, 500).Select(_ => KartRace.PickItem(6, 6, random)).ToList();

        first.Should().NotContain([Item.Comet, Item.Hourglass]);
        last.Count(item => item is Item.Turbo or Item.Comet or Item.Hourglass).Should().BeGreaterThan(350);
    }

    [Fact]
    public void Player_StartsLast()
    {
        var race = new KartRace(new Random(1), World.All[0]);
        while (race.Countdown > 0)
        {
            race.Update(default, 1 / 60f);
        }

        race.Update(default, 1 / 60f);

        race.GetRank(race.Player).Should().Be(6);
    }

    [Theory]
    [InlineData(0.5f, true)]
    [InlineData(2.5f, false)]
    [InlineData(0, false)]
    public void Start_RewardsAGoodTiming(float time, bool isBoosted)
    {
        var race = new KartRace(new Random(1), World.All[0]);
        while (race.Countdown > 0)
        {
            race.Update(new Orders(race.Countdown < time ? 1 : 0, 0), 1 / 60f);
        }

        (race.Player.Kart.BoostTime > 0).Should().Be(isBoosted);
    }

    private static (double Time, double Rank) PlayRaces(int world, bool canDrift)
    {
        var races = Enumerable.Range(1, 12).AsParallel().Select(seed =>
        {
            var race = new KartRace(new Random(seed), World.All[world]);
            var pilot = new Pilot(race, canDrift);
            while (!race.IsFinished && race.Time < 200)
            {
                race.Update(pilot.Play(1 / 60f), 1 / 60f);
            }

            return (Time: race.Player.FinishTime ?? 200, Rank: race.GetRank(race.Player));
        }).ToList();
        return (races.Average(race => race.Time), races.Average(race => race.Rank));
    }

    private static KartRace CreateStartedRace()
    {
        var race = new KartRace(new Random(1), World.All[0]);
        while (race.Countdown > 0)
        {
            race.Update(default, 1 / 60f);
        }

        return race;
    }

    private List<RaceEventKind> Play(Orders orders, float time)
    {
        for (var i = 0; i < time * 60; i++)
        {
            _race.Update(orders with { IsItemPressed = orders.IsItemPressed && i == 0 }, 1 / 60f);
        }

        return [.. _race.TakeEvents().Select(item => item.Kind)];
    }
}
