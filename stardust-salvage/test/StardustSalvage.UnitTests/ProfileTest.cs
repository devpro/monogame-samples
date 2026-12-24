using AwesomeAssertions;
using Xunit;

namespace StardustSalvage.UnitTests;

public class ProfileTest
{
    [Fact]
    public void Weapon_IsBoughtOnce_AndOnlyWithEnoughCogs()
    {
        var spec = WeaponSpec.All.First(spec => spec.Price > 0);
        var profile = new Profile { Chapter = Chapters.Order[spec.Rank], Cogs = spec.Price - 1 };

        profile.BuyWeapon(spec.Kind).Should().BeFalse();
        profile.Cogs += 1;
        profile.BuyWeapon(spec.Kind).Should().BeTrue();
        profile.Cogs.Should().Be(0);
        profile.Cogs = 9999;
        profile.BuyWeapon(spec.Kind).Should().BeFalse();
    }

    [Fact]
    public void Weapon_IsNotSold_BeforeItsWorld()
    {
        var spec = WeaponSpec.All.MaxBy(spec => spec.Rank)!;

        new Profile { Chapter = Chapters.Order[spec.Rank - 1], Cogs = 9999 }.BuyWeapon(spec.Kind).Should().BeFalse();
    }

    [Fact]
    public void Weapon_LearnsUntilItsLastLevel_ThenHasAnotherName()
    {
        var weapon = new Weapon(WeaponKind.Sparker);
        var damage = weapon.Damage;

        for (var i = 0; i < 1000; i++)
        {
            weapon.Learn(100);
        }

        weapon.Level.Should().Be(Weapon.LastLevel);
        weapon.Name.Should().Be(weapon.Spec.LastName);
        weapon.Damage.Should().BeGreaterThan(damage * 2);
    }

    [Fact]
    public void Upgrade_CostsGlass_UntilTheLastTier()
    {
        var profile = new Profile { Glass = 9 };
        var weapon = profile.Give(WeaponKind.Sparker);

        for (var i = 0; i < Weapon.LastTier; i++)
        {
            profile.BuyUpgrade(weapon, Upgrade.Power).Should().BeTrue();
        }

        profile.BuyUpgrade(weapon, Upgrade.Power).Should().BeFalse();
        profile.Glass.Should().Be(9 - (Weapon.LastTier * Profile.GlassPrice));
    }

    [Fact]
    public void Armor_GivesMoreHealth()
    {
        var profile = new Profile { Cogs = 9999 };
        var health = profile.MaxHealth;

        profile.BuyArmor().Should().BeTrue();
        profile.MaxHealth.Should().BeGreaterThan(health);
    }
}
