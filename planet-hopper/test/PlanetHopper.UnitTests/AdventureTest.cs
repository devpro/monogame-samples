using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace PlanetHopper.UnitTests;

public class AdventureTest(ITestOutputHelper output)
{
    public static TheoryData<PlanetKind, int> Flights { get; } =
        new MatrixTheoryData<PlanetKind, int>(Enum.GetValues<PlanetKind>(), [30, 60, 144]);

    [Theory]
    [MemberData(nameof(Flights))]
    public void Course_CanBeFinished_AtAnyFrameRate(PlanetKind planet, int frameRate)
    {
        var (adventure, pilot, falls) = Fly(planet, frameRate, true);

        output.WriteLine($"{planet} {frameRate}: {adventure.Time:0.0}s, place {pilot.Reached}, {falls} falls, "
            + $"coins {adventure.CoinCount}, boss {adventure.Boss?.Health}, health {adventure.Health}, at {adventure.Hero.Position}");
        adventure.IsWon.Should().BeTrue();
        adventure.Backpack.GetRecord(planet)!.Coins.Should().Be(adventure.CoinCount);
        falls.Should().BeLessThan(3);
    }

    [Fact]
    public void LastIsland_NeedsTheGlide()
    {
        var (adventure, pilot, falls) = Fly(PlanetKind.Rust, 60, false);

        adventure.IsWon.Should().BeFalse();
        pilot.Reached.Should().Be(13, "only the long gap stops a hero that does not glide");
        falls.Should().BePositive();
    }

    [Fact]
    public void Spin_BreaksACrate_AndItsCoinsComeToTheHero()
    {
        var adventure = new Adventure(new Random(1));
        var crate = adventure.Crates[0];
        adventure.Hero.Place(crate - new Vector3(1.2f, 0, 0));
        adventure.Update(new Orders(default, false, false, true), 1 / 60f);
        adventure.Crates.Should().NotContain(crate);

        for (var i = 0; i < 180; i++)
        {
            adventure.Update(default, 1 / 60f);
        }

        adventure.CoinCount.Should().BeGreaterThanOrEqualTo(5);
        adventure.Coins.Should().OnlyContain(coin => !coin.IsLoose);
    }

    [Fact]
    public void Ground_HasNoHole_BetweenTwoTiles()
    {
        var adventure = new Adventure(new Random(1));

        adventure.FindGround(new Vector3(0, 0, 11)).Should().Be(0);
        adventure.FindGround(new Vector3(0, 0, 6)).Should().Be(0);
        adventure.FindGround(new Vector3(0, 5, -60)).Should().BeNull("there is only the void there");
    }

    [Fact]
    public void Fall_BringsTheHeroBack_ToTheLastIsland()
    {
        var adventure = new Adventure(new Random(1));
        // stands on the corner of four tiles, in the middle of the way
        adventure.Hero.Place(new Vector3(0, 2, -22));
        adventure.Update(default, 1 / 60f);
        adventure.Hero.Place(new Vector3(0, -13, -60));
        var falls = 0;
        for (var i = 0; i < 60 && falls == 0; i++)
        {
            adventure.Update(default, 1 / 60f);
            falls = adventure.TakeEvents().Count(item => item.Kind == AdventureEventKind.Fall);
        }

        falls.Should().Be(1);
        adventure.Hero.Position.Z.Should().BeApproximately(-22, 0.1f);
    }

    [Fact]
    public void Coins_AreAllCounted()
    {
        var adventure = new Adventure(new Random(1));

        adventure.TotalCoins.Should().Be(adventure.Coins.Count + (adventure.Crates.Count * 5) + (adventure.Wildlife.Creatures.Count * 4) + 20);
    }

    private static (Adventure Adventure, Pilot Pilot, int Falls) Fly(PlanetKind planet, int frameRate, bool canGlide)
    {
        var adventure = new Adventure(new Random(1), null, planet);
        var pilot = new Pilot(adventure, canGlide);
        var falls = 0;
        for (var i = 0; i < 300 * frameRate && !adventure.IsWon; i++)
        {
            adventure.Update(pilot.Play(), 1f / frameRate);
            falls += adventure.TakeEvents().Count(item => item.Kind == AdventureEventKind.Fall);
        }

        return (adventure, pilot, falls);
    }
}
