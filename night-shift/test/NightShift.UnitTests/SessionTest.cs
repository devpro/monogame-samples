using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace NightShift.UnitTests;

public class SessionTest(ITestOutputHelper output)
{
    private const float Elapsed = 1 / 60f;

    public static TheoryData<string> Ids => [.. Challenge.All.Select(challenge => challenge.Id)];

    [Theory]
    [MemberData(nameof(Ids))]
    public void Challenge_CanBeWon_ByAGoodDriver(string id)
    {
        var challenge = Challenge.All.First(item => item.Id == id);
        foreach (var skill in new[] { 0.97f, 0.8f, 0.62f })
        {
            var session = new Session(challenge, GetOwnSetup(challenge), Color.Red, true);
            var (hits, hardest) = TestDriver.Play(session, skill);

            var ranking = string.Join(", ", session.GetRanking().Select(racer => $"{racer.Name} {racer.FinishTime:0.0}"));
            output.WriteLine($"{id} {challenge.Route.Length:0} m, skill {skill}: {session.State} {session.Failure} in {session.Player.FinishTime:0.0} s, "
                + $"rank {session.Rank}, {session.Medal}, {session.Reward} credits, {hits} hits up to {hardest:0.0}, {ranking}");
            session.State.Should().Be(SessionState.Finished);
            if (skill > 0.7f)
            {
                session.Rank.Should().Be(1);
                (challenge.Times.Length == 0 || session.Medal >= (skill > 0.9f ? Medal.Gold : Medal.Silver)).Should().BeTrue();
            }
        }
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void Challenge_CanBeWon_WithKeys_AndFinishedWithoutAids(string id)
    {
        var challenge = Challenge.All.First(item => item.Id == id);
        foreach (var hasAids in new[] { true, false })
        {
            var session = new Session(challenge, GetOwnSetup(challenge), Color.Red, hasAids);
            var (hits, hardest) = TestDriver.Play(session, hasAids ? 0.8f : 0.7f, hasAids);

            output.WriteLine($"{id} {(hasAids ? "keys" : "pad")}, aids {hasAids}: {session.State} in {session.Player.FinishTime:0.0} s, "
                + $"rank {session.Rank}, {session.Medal}, {hits} hits up to {hardest:0.0}");
            session.State.Should().Be(SessionState.Finished);
            if (hasAids)
            {
                (challenge.Times.Length > 0 ? session.Medal >= Medal.Silver : session.Rank <= 2).Should().BeTrue();
            }
        }
    }

    [Fact]
    public void Pip_WinsTheSecondRace_WithParts()
    {
        var setup = new CarSetup(CarSpec.Pip, new Tuning { Engine = 3, Tyres = 2, Brakes = 1, Weight = 1 });
        var session = new Session(Challenge.All.Single(challenge => challenge.Id == "race-park"), setup, Color.Red, true);
        TestDriver.Play(session, 0.85f);

        session.Rank.Should().Be(1, "nobody must buy a car to go on");
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void Route_StaysOnTheRoads(string id)
    {
        var route = Challenge.All.First(item => item.Id == id).Route;

        Enumerable.Range(0, route.Count).Select(i => Streets.GetExcess(route.GetLine(i))).Max().Should().BeLessThan(2.5f, "the fast line is on the asphalt");
    }

    [Fact]
    public void Walls_HoldACarThatNeverTurns()
    {
        var random = new Random(3);
        for (var i = 0; i < 40; i++)
        {
            var road = Streets.All[random.Next(Streets.All.Count)];
            var car = new Car(new CarSetup(CarSpec.Tundra, new Tuning()), road.Points[random.Next(road.Points.Count)], random.NextSingle() * 6);
            for (var j = 0; j < 600; j++)
            {
                Contact.Move(car, new Pedals(1, 0, 0.1f), Elapsed);
                Streets.GetExcess(car.Position).Should().BeLessThan(Streets.Pavement, "the car stays in the streets");
            }
        }
    }

    [Fact]
    public void Licence_FailsAfterTheBox()
    {
        var session = new Session(Challenge.All[0], new CarSetup(CarSpec.Pip, new Tuning()), Color.Red, true);
        for (var i = 0; i < 3000 && session.State != SessionState.Failed; i++)
        {
            session.Update(new Pedals(1, 0, 0), Elapsed);
        }

        session.State.Should().Be(SessionState.Failed);
        session.Reward.Should().Be(0);
    }

    [Fact]
    public void Countdown_HoldsEverybody()
    {
        var session = new Session(Challenge.All[3], new CarSetup(CarSpec.Pip, new Tuning()), Color.Red, true);
        var places = session.Racers.Select(racer => racer.Car.Position).ToList();
        for (var i = 0; i < 170; i++)
        {
            session.Update(new Pedals(1, 0, 0), Elapsed);
        }

        session.State.Should().Be(SessionState.Countdown);
        session.Racers.Select(racer => racer.Car.Position).Should().Equal(places);
        session.Rank.Should().Be(4);
    }

    /// <summary>
    /// Gets the car that a player has when the event makes sense.
    /// </summary>
    private static CarSetup GetOwnSetup(Challenge challenge)
    {
        return challenge.Id switch
        {
            "race-park" => new CarSetup(CarSpec.Marlow, new Tuning()),
            "race-ring" or "time-ring" => new CarSetup(CarSpec.Marlow, new Tuning { Engine = 2, Tyres = 2, Brakes = 1 }),
            "time-old-town" => new CarSetup(CarSpec.Marlow, new Tuning()),
            _ => new CarSetup(CarSpec.Pip, new Tuning())
        };
    }
}
