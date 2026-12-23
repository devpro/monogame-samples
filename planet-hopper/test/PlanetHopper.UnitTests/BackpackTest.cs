using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace PlanetHopper.UnitTests;

public class BackpackTest
{
    private const float Elapsed = 1 / 60f;

    private static readonly BoundingBox[] s_ground = [new(new Vector3(-20, -1, -20), new Vector3(20, 0, 20))];

    [Fact]
    public void Buy_TakesThePrice_OnlyOnce()
    {
        var backpack = new Backpack { Purse = 14 };
        backpack.Buy(OfferKind.Magnet).Should().BeFalse("it costs 15 coins");

        backpack.Purse = 40;
        backpack.Buy(OfferKind.Magnet).Should().BeTrue();
        backpack.Buy(OfferKind.Magnet).Should().BeFalse("it is sold");
        backpack.Purse.Should().Be(25);
        backpack.Magnet.Level.Should().Be(1);
    }

    [Fact]
    public void Heart_IsFull_WhenItIsBought()
    {
        var adventure = new Adventure(new Random(1), new Backpack { Purse = 20 });
        adventure.Buy(OfferKind.Heart).Should().BeFalse("the stall is far");

        adventure.Hero.Place(adventure.Course.Stall + new Vector3(0, 0, 1.4f));
        adventure.Buy(OfferKind.Heart).Should().BeTrue();
        adventure.Health.Should().Be(Backpack.StartHealth + 1);
    }

    [Fact]
    public void Stall_CanBeReached_AndTheWayBeforeItPaysForTheMagnetAndTheDrone()
    {
        var adventure = new Adventure(new Random(1));
        var customer = adventure.Course.Stall + new Vector3(0, 0, 1.4f);
        adventure.FindGround(customer).Should().Be(customer.Y);
        adventure.Solids.Should().NotContain(solid => solid.Contains(customer + Vector3.Up) != ContainmentType.Disjoint);

        // counts the first two islands, with the creatures and the crates that are easy to reach
        var coins = adventure.Coins.Count(coin => coin.Position.Z > -28) + (adventure.Crates.Count(crate => crate.Z > -28) * 5)
            + (adventure.Wildlife.Creatures.Count(creature => creature.Home.Z >= -28) * 4);
        coins.Should().BeGreaterThan(Backpack.GetPrice(OfferKind.Magnet) + Backpack.GetPrice(OfferKind.Drone));
    }

    [Fact]
    public void Gadget_Grows_WhenItIsUsed()
    {
        var gadget = new Gadget(0, 2, 5);
        gadget.Use().Should().BeFalse("the hero does not have it");

        gadget.Unlock();
        var grown = Enumerable.Range(1, 8).Where(_ => gadget.Use()).ToList();
        grown.Should().Equal(2, 5);
        gadget.Level.Should().Be(Gadget.MaxLevel);
        gadget.Progress.Should().Be(1);
    }

    [Fact]
    public void Magnet_PullsTheCoinsFromFarther()
    {
        Collect(new Backpack()).Should().Be(0);

        var backpack = new Backpack { Purse = 15 };
        backpack.Buy(OfferKind.Magnet);
        Collect(backpack).Should().BePositive();

        static int Collect(Backpack backpack)
        {
            // stands at about 5 m from the nearest coins of the start
            var adventure = new Adventure(new Random(1), backpack);
            for (var i = 0; i < 120; i++)
            {
                adventure.Update(default, Elapsed);
            }

            return adventure.CoinCount;
        }
    }

    [Theory]
    [InlineData(CreatureKind.Grumble)]
    [InlineData(CreatureKind.Puffcap)]
    public void Drone_KeepsTheCreaturesBusy(CreatureKind kind)
    {
        CountHurts(kind, false).Should().BePositive();
        CountHurts(kind, true).Should().Be(0);
    }

    [Fact]
    public void Drone_LeavesAgain_AfterARest()
    {
        var wildlife = new Wildlife([], (_, _) => { }, CreateBackpack());
        var hero = new Hero(Vector3.Zero);
        var isPresent = Enumerable.Range(0, 12 * 60).Select(_ =>
        {
            wildlife.Update(hero, false, s_ground, Elapsed, true);
            return wildlife.Drone is not null;
        }).ToList();

        isPresent[60].Should().BeTrue();
        isPresent[8 * 60].Should().BeFalse("it stays 5 seconds and rests 6");
        isPresent[^1].Should().BeTrue();
    }

    [Fact]
    public void Drone_TrapsTheCreaturesNearIt_AtTheLastLevel()
    {
        var backpack = CreateBackpack();
        for (var i = 0; i < 5; i++)
        {
            backpack.Drone.Use();
        }

        var wildlife = new Wildlife([new Creature(CreatureKind.Grumble, new Vector3(0, 0, -7))], (_, _) => { }, backpack);
        var hero = new Hero(Vector3.Zero);
        for (var i = 0; i < 8.2f * 60; i++)
        {
            wildlife.Update(hero, false, s_ground, Elapsed, i == 0);
        }

        wildlife.Drone.Should().BeNull();
        wildlife.Creatures.Should().ContainSingle().Which.State.Should().Be(CreatureState.Bubbled);
    }

    [Fact]
    public void Bubbles_AreThree_AtTheLastLevel()
    {
        var backpack = new Backpack();
        for (var i = 0; i < 7; i++)
        {
            backpack.Bubble.Use();
        }

        var wildlife = new Wildlife([], (_, _) => { }, backpack);
        wildlife.Update(new Hero(Vector3.Zero), true, s_ground, Elapsed);

        wildlife.Bubbles.Should().HaveCount(3);
    }

    private static Backpack CreateBackpack()
    {
        var backpack = new Backpack { Purse = 25 };
        backpack.Buy(OfferKind.Drone);
        return backpack;
    }

    private static int CountHurts(CreatureKind kind, bool hasDrone)
    {
        var wildlife = new Wildlife([new Creature(kind, new Vector3(0, 0, -7))], (_, _) => { }, CreateBackpack());
        var hero = new Hero(Vector3.Zero);
        // stays shorter than the drone
        return Enumerable.Range(0, (int)(4.8f * 60)).Count(_ => wildlife.Update(hero, false, s_ground, Elapsed, hasDrone) is not null);
    }
}
