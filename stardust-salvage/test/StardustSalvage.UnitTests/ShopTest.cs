using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace StardustSalvage.UnitTests;

public sealed class ShopTest
{
    private const float Elapsed = 1 / 60f;

    [Fact]
    public void Move_GoesThroughTheGrid_AndComesBack()
    {
        var shop = new Shop(new Profile());
        shop.Chosen.Should().Be(Shop.Ammo);

        shop.Move(1, 0);
        shop.Chosen.Should().Be(Shop.Armor);
        shop.Move(0, -1);
        shop.Chosen.Should().Be(Shop.Count - 1);
        shop.Move(0, 1);
        shop.Move(1, 0);
        shop.Chosen.Should().Be(Shop.Ammo);
    }

    [Fact]
    public void Press_BuysAWeapon_ThenItsUpgrades()
    {
        var profile = new Profile { Chapter = 1, TaleChapter = 1, Cogs = 400, Glass = Profile.GlassPrice };
        var shop = new Shop(profile);
        shop.Weapon.Should().BeNull();
        shop.GetOffer().IsPossible.Should().BeTrue();

        shop.Press().Should().BeTrue();
        shop.Press().Should().BeFalse();
        shop.IsUpgrading.Should().BeTrue();
        shop.Move(0, 1);
        shop.Press().Should().BeTrue();

        shop.Weapon!.Tiers[(int)Upgrade.Pockets].Should().Be(1);
        profile.Glass.Should().Be(0);
        shop.GetOffer().IsPossible.Should().BeFalse();
        shop.Leave().Should().BeTrue();
        shop.Leave().Should().BeFalse();
    }

    [Fact]
    public void Offer_IsPossible_OnlyWhenThePressDoesSomething()
    {
        foreach (var cogs in new[] { 0, 10, 5000 })
        {
            for (var i = 0; i < Shop.Count; i++)
            {
                var profile = new Profile { Chapter = 2, TaleChapter = 2, Cogs = cogs };
                profile.Give(WeaponKind.Sparker).Ammo = 3;
                var shop = new Shop(profile);
                while (shop.Chosen != i)
                {
                    shop.Move(shop.Chosen % Shop.Columns == i % Shop.Columns ? 0 : 1, shop.Chosen / Shop.Columns == i / Shop.Columns ? 0 : 1);
                }

                var isPossible = shop.GetOffer().IsPossible;
                (shop.Press() || shop.IsUpgrading).Should().Be(isPossible, $"{i} with {cogs} cogs");
            }
        }
    }

    [Theory]
    [InlineData(5, false)]
    [InlineData(20, true)]
    public void Stall_IsClosed_OnlyWhileAnEnemyIsClose(float distance, bool isOpen)
    {
        var mission = new Mission(1, new Profile { Chapter = 1 }, new Random(1)) { Talk = null };
        var place = mission.Zone.Stalls[0] + new Vector3(0, 0, 2);
        mission.Hero.Place(place, 0);
        mission.IsStallOpen.Should().BeTrue();
        mission.Foes.Clear();
        var foe = new Foe(new Spawn(FoeKind.Grunt, place + new Vector3(distance, 0, 0), ""), 1, new Random(1));
        // wakes it, because a hit does so at any distance
        foe.Hurt(1);
        mission.Foes.Add(foe);

        mission.IsStallOpen.Should().Be(isOpen);
    }

    [Fact]
    public void Stall_StopsTheHero()
    {
        for (var chapter = 0; chapter < Chapters.Count; chapter++)
        {
            foreach (var stall in Chapters.Create(chapter).Stalls)
            {
                var mission = new Mission(chapter, new Profile { Chapter = chapter }, new Random(1)) { Talk = null };
                if (stall.Y < mission.Zone.WaterLevel)
                {
                    // waits for the valley to be dry
                    continue;
                }

                mission.Foes.Clear();
                mission.Hero.Place(stall + new Vector3(0, 0.1f, 2), 0);
                for (var i = 0; i < 60; i++)
                {
                    mission.Update(new Orders(new Vector2(0, -1)), Elapsed);
                }

                mission.Hero.Position.Z.Should().BeGreaterThan(stall.Z + 0.6f, $"nobody walks through the stall {stall} of the world {chapter}");
                mission.IsNearStall.Should().BeTrue($"the hero is at {mission.Hero.Position}, by the stall {stall} of the world {chapter}");
            }
        }
    }

    [Fact]
    public void Hint_GoesAway_AndNeverComesBackOnceLearned()
    {
        var hints = new Hints();
        hints.IsShown("Jump").Should().BeTrue();

        hints.Update("Jump", Hints.ShowTime + 1);
        hints.IsShown("Jump").Should().BeFalse();
        hints.Update("Jump", Hints.Pause);
        hints.IsShown("Jump").Should().BeTrue();

        hints.Learn("Jump");
        hints.IsShown("Jump").Should().BeFalse();
    }
}
