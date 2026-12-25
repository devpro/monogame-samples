using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace FallenKeep.UnitTests;

public sealed class JourneyTest : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"fallen-keep-{Guid.NewGuid():N}.json");

    public void Dispose()
    {
        File.Delete(_path);
    }

    [Fact]
    public void TreasureIsFoundOnce_AndTheDepthsAreRemembered()
    {
        var journey = new Journey(7) { IsCaveOpen = true, IsKeeperBeaten = true };

        journey.OpenChest(1).Should().BeTrue();
        journey.OpenChest(1).Should().BeFalse();

        var same = new Journey(7, journey.ToData());
        same.IsEmpty(1).Should().BeTrue();
        same.IsEmpty(0).Should().BeFalse();
        same.IsCaveOpen.Should().BeTrue();
        same.IsKeeperBeaten.Should().BeTrue();
    }

    [Fact]
    public void StrengthIsWrittenWithOneDigitAtMost()
    {
        for (var step = 0; step < 70; step++)
        {
            var journey = new Journey(1, new JourneyData(0, [], false, false, Health: step / 7, Stamina: step / 7, Strength: step / 7, Blade: step % 7));

            foreach (var trait in Enum.GetValues<Trait>())
            {
                journey.Describe(trait).Should().MatchRegex(@"^\d+(\.\d)?( to \d+(\.\d)?)?$");
            }
        }
    }

    [Fact]
    public void JourneyComesBackFromTheDisk()
    {
        var journey = new Journey(4) { IsGateOpen = true };
        journey.Light(0);
        journey.Light(2);
        journey.RestAt(0);
        journey.RestAt(3);

        new SaveFile<JourneyData>(_path).Save(journey.ToData()).Should().BeTrue();
        var copy = new Journey(4, new SaveFile<JourneyData>(_path).Load());

        copy.Rest.Should().Be(0, "the knight cannot rest at a cold fire");
        copy.LitFires.Should().Equal(0, 2);
        copy.IsGateOpen.Should().BeTrue();
        copy.IsGuardianBeaten.Should().BeFalse();
    }

    [Fact]
    public void FileFromBeforeTheGraveyardStillWorks()
    {
        File.WriteAllText(_path, """{"Rest":1,"LitFires":[0,1],"IsGateOpen":true,"IsGuardianBeaten":true}""");

        var journey = new Journey(5, new SaveFile<JourneyData>(_path).Load());

        journey.Rest.Should().Be(1);
        journey.IsGuardianBeaten.Should().BeTrue();
        journey.IsBlackKnightBeaten.Should().BeFalse();
        journey.Souls.Should().Be(0);
        journey.Build.Should().Be(Build.Hero);
    }

    [Fact]
    public void SoulsMakeTheKnightStronger_AndThePriceRises()
    {
        var journey = new Journey(5);
        journey.Grow(Trait.Health).Should().BeFalse("the knight has no souls");
        journey.Gain(250);

        journey.Grow(Trait.Health).Should().BeTrue();
        journey.Grow(Trait.Strength).Should().BeTrue();
        journey.Grow(Trait.Stamina).Should().BeFalse("the price has risen");

        journey.Souls.Should().Be(250 - 100 - 138);
        journey.Build.Health.Should().BeGreaterThan(Build.Hero.Health);
        journey.Build.Damage.Should().BeGreaterThan(Build.Hero.Damage);
        journey.Build.Stamina.Should().Be(Build.Hero.Stamina);
    }

    [Fact]
    public void FallLeavesTheSouls_AndTheSecondFallLosesThem()
    {
        var journey = new Journey(5);
        journey.Gain(300);
        journey.Lose(new Vector2(4, 90));
        journey.Souls.Should().Be(0);

        journey.TakeBack(new Vector2(4, 95)).Should().Be(0, "they lie too far away");
        journey.TakeBack(new Vector2(4, 91)).Should().Be(300);
        journey.Souls.Should().Be(300);
        journey.TakeBack(new Vector2(4, 91)).Should().Be(0);

        journey.Lose(new Vector2(4, 90));
        journey.Lose(new Vector2(0, 60));
        journey.Lost.Should().BeNull();
    }

    [Fact]
    public void SoulsAndStrengthComeBackFromTheDisk()
    {
        var journey = new Journey(5);
        journey.Gain(500);
        journey.Grow(Trait.Stamina);
        journey.Lose(new Vector2(4, 90));
        journey.Gain(60);

        new SaveFile<JourneyData>(_path).Save(journey.ToData());
        var copy = new Journey(5, new SaveFile<JourneyData>(_path).Load());

        copy.Souls.Should().Be(60);
        copy.Lost.Should().Be(new LostSouls(4, 90, 400));
        copy.Build.Should().Be(journey.Build);
        copy.Price.Should().Be(journey.Price);
    }

    [Fact]
    public void DamagedFileGivesANewJourney()
    {
        File.WriteAllText(_path, "{ half a file");

        new Journey(4, new SaveFile<JourneyData>(_path).Load()).Rest.Should().Be(-1);
    }
}
