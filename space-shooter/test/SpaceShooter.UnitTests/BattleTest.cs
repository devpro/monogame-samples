using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace SpaceShooter.UnitTests;

public class BattleTest
{
    private const float Elapsed = 1 / 60f;

    private readonly Battle _battle = new(new Random(1));

    [Fact]
    public void Update_KeepsTheShipInTheField()
    {
        Run(new Vector2(1, 1), false, 5);

        _battle.Ship.Should().Be(new Vector3(Battle.HalfWidth, Battle.HalfHeight, 0));
    }

    [Fact]
    public void Shot_DestroysADroneAndScores()
    {
        // uses a phase of zero and a short range, so that the drone stays in front of the ship
        _battle.Place(new Enemy(EnemyKind.Drone, new Vector3(0, 0, -10), 0));

        Run(Vector2.Zero, true, 0.2f);

        _battle.Enemies.Should().BeEmpty();
        _battle.Score.Should().Be(50);
        _battle.TakeExplosions().Should().Contain(explosion => explosion.IsLarge);
    }

    [Fact]
    public void Collision_CostsOneShield_ThenProtectsTheShip()
    {
        _battle.Place(new Enemy(EnemyKind.Asteroid, new Vector3(0, 0, -1), 0));
        _battle.Place(new Enemy(EnemyKind.Asteroid, new Vector3(0, 0, -4), 0));

        Run(Vector2.Zero, false, 0.3f);

        _battle.Shield.Should().Be(Battle.MaxShield - 1);
        _battle.Enemies.Should().BeEmpty();
    }

    [Fact]
    public void Fighter_FiresAtTheShip()
    {
        _battle.Place(new Enemy(EnemyKind.Fighter, new Vector3(0, 0, -120), 0));

        Run(Vector2.Zero, false, 1.2f);

        _battle.EnemyShots.Should().ContainSingle().Which.Velocity.Z.Should().BePositive();
    }

    [Fact]
    public void WeaponBonus_AddsAShot()
    {
        _battle.Place(new Bonus(BonusKind.Weapon, new Vector3(0, 0, -1)));

        Run(Vector2.Zero, true, Elapsed * 1.5f);

        _battle.Weapon.Should().Be(2);
        _battle.Bonuses.Should().BeEmpty();
    }

    [Fact]
    public void Waves_FollowEachOther_UntilTheShipIsLost()
    {
        Run(Vector2.Zero, true, 300);

        _battle.Wave.Should().BeGreaterThan(1);
        _battle.IsOver.Should().BeTrue();
        _battle.Shield.Should().Be(0);
    }

    private void Run(Vector2 move, bool isFiring, float seconds)
    {
        for (var time = 0f; time < seconds; time += Elapsed)
        {
            _battle.Update(move, isFiring, Elapsed);
        }
    }
}
