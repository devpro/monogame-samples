using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace NightShift.UnitTests;

public sealed class ProfileTest : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"night-shift-{Guid.NewGuid():N}");

    [Fact]
    public void Upgrade_CostsCredits_AndStopsAtTheLastLevel()
    {
        var profile = new Profile { Credits = 100_000 };
        var rating = profile.Setup.Rating;
        foreach (var part in Enum.GetValues<Part>())
        {
            var paid = profile.Credits;
            for (var level = 0; level < Tuning.MaxLevel; level++)
            {
                profile.Upgrade(part).Should().BeTrue();
            }

            profile.Upgrade(part).Should().BeFalse();
            profile.Credits.Should().BeLessThan(paid);
            profile.Setup.Rating.Should().BeGreaterThan(rating, $"{part} makes the car better");
            rating = profile.Setup.Rating;
        }
    }

    [Fact]
    public void Shop_RefusesWithoutCredits()
    {
        var profile = new Profile { Credits = 100 };

        profile.Buy(CarSpec.Marlow).Should().BeFalse();
        profile.Upgrade(Part.Engine).Should().BeFalse();

        profile.Credits.Should().Be(100);
        profile.Cars.Should().ContainSingle();
    }

    [Fact]
    public void Buy_GivesTheCarOnce()
    {
        var profile = new Profile { Credits = 50_000 };

        profile.Buy(CarSpec.Tundra).Should().BeTrue();
        profile.Buy(CarSpec.Tundra).Should().BeFalse();

        profile.Car.Name.Should().Be("Tundra R");
        profile.Credits.Should().Be(50_000 - CarSpec.Tundra.Price);
    }

    [Fact]
    public void Settle_PaysOnlyTheStepToABetterMedal()
    {
        var profile = new Profile { Credits = 0 };
        var licence = Challenge.All[0];

        // brakes too early the first time, and well the second time
        profile.Settle(Finish(licence, 0.55f)).Should().BePositive().And.BeLessThan(licence.Prize);
        profile.Settle(Finish(licence, 0.9f));
        profile.Settle(Finish(licence, 0.9f)).Should().Be(0);

        profile.Credits.Should().Be(licence.Prize);
        profile.Medals[licence.Id].Should().Be(Medal.Gold);
        profile.Ghosts[licence.Id].Should().NotBeEmpty();
        profile.Next!.Id.Should().Be("licence-corner");
    }

    [Fact]
    public void Ring_OpensAfterTheLicences()
    {
        var ring = Challenge.All.Single(challenge => challenge.NeedsLicences);
        var profile = new Profile();
        profile.IsOpen(ring).Should().BeFalse();

        foreach (var licence in Challenge.All.Where(challenge => challenge.Kind == ChallengeKind.Licence))
        {
            profile.Medals[licence.Id] = Medal.Bronze;
        }

        profile.IsOpen(ring).Should().BeTrue();
    }

    [Fact]
    public void File_KeepsTheGame()
    {
        var file = new ProfileFile(Path.Combine(_folder, "game.json"));
        var profile = new Profile { Credits = 9000 };
        profile.Buy(CarSpec.Marlow);
        profile.Upgrade(Part.Brakes);
        profile.Jobs[JobKind.Taxi] = 1200;
        profile.Ghosts["licence-stop"] = [new GhostPoint(1, 2, 3)];

        file.Save(profile).Should().BeTrue();

        file.Load().Should().BeEquivalentTo(profile);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ \"Cars\": [] }")]
    [InlineData("{ \"Cars\": [ null ] }")]
    [InlineData("{ \"Cars\": [ { \"Name\": \"Pip 1.4\", \"Tuning\": { \"Engine\": 90 } } ] }")]
    [InlineData("{ \"Medals\": null }")]
    public void File_IgnoresADamagedGame(string text)
    {
        Directory.CreateDirectory(_folder);
        var path = Path.Combine(_folder, "game.json");
        File.WriteAllText(path, text);

        new ProfileFile(path).Load().Should().BeNull();
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    private static Session Finish(Challenge challenge, float skill)
    {
        var session = new Session(challenge, new CarSetup(CarSpec.Pip, new Tuning()), Color.Red, true);
        TestDriver.Play(session, skill);
        return session;
    }
}
