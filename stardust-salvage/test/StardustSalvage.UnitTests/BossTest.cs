using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace StardustSalvage.UnitTests;

public class BossTest
{
    private const float Elapsed = 1 / 60f;

    [Theory]
    [InlineData(1, 3)]
    [InlineData(2, 7)]
    [InlineData(3, 6)]
    [InlineData(4, 3)]
    [InlineData(5, 3)]
    [InlineData(6, 5)]
    [InlineData(7, 5)]
    [InlineData(8, 4)]
    [InlineData(9, 3)]
    [InlineData(10, 4)]
    [InlineData(11, 5)]
    public void Boss_CanBeBeaten_ButIsNoWalk(int chapter, int step)
    {
        var profile = new Profile { Chapter = chapter, Step = step, HasBoots = chapter > 1 };
        var level = Math.Clamp((Chapters.GetRank(chapter) + 1) / 2, 1, Weapon.LastLevel);
        profile.Give(WeaponKind.Popper).Level = level;
        profile.Give(WeaponKind.Swarm).Level = level;
        var sparker = profile.Give(WeaponKind.Sparker);
        sparker.Level = Math.Min(Weapon.LastLevel, level + 1);
        var mission = new Mission(chapter, profile, new Random(3));
        var boss = mission.Boss!;
        var hurts = 0;

        // counts the hits before the pilot reads the events
        var pilot = new Pilot(mission, Elapsed) { OnEvent = happening => hurts += happening.Kind == EventKind.HeroHurt ? 1 : 0 };
        while (boss.IsAlive && mission.Time < 400)
        {
            pilot.Play(mission.Time + 1);
            boss = mission.Boss!;
        }

        TestContext.Current.TestOutputHelper?.WriteLine($"chapter {chapter} boss {boss.Name}: {mission.Time:0} s, {hurts} hits, {pilot.Defeats} defeats, health {mission.Health:0}");
        boss.IsAlive.Should().BeFalse();
        mission.Time.Should().BeInRange(35, 330);
    }

    [Fact]
    public void Shark_IsStunned_WhenAPillarIsInTheWay()
    {
        var mission = CreateMission(1, 3);
        var shark = (SandShark)mission.Boss!;
        var pillar = shark.Pillars[0];
        var wasStunned = false;
        for (var i = 0; i < 60 * 40 && !wasStunned; i++)
        {
            var away = Vector3.Normalize((pillar.Place - shark.Position) with { Y = 0 });
            mission.Hero.Place((pillar.Place + (away * 4)) with { Y = mission.Zone.GetGround(0, -140) }, 0);
            mission.Update(default, Elapsed);
            wasStunned = shark.State == SandShark.Mode.Stunned;
        }

        wasStunned.Should().BeTrue();
        shark.IsOpen.Should().BeTrue();
        shark.Weakness.Should().BeGreaterThan(1);
        shark.Pillars.Should().Contain(other => !other.IsUp);
    }

    [Theory]
    [InlineData(2.5f)]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(10)]
    public void Shark_IsStunned_EachTimeTheHeroHides(float away)
    {
        var mission = CreateMission(1, 3);
        var shark = (SandShark)mission.Boss!;
        var (before, spot, charges, stuns) = (shark.State, mission.Hero.Position, 0, 0);
        for (var i = 0; i < 60 * 200; i++)
        {
            if (shark.State == SandShark.Mode.Rush && before != SandShark.Mode.Rush)
            {
                // waits behind the pillar that is between the shark and the middle, also after the pillars came back
                var pillar = shark.Pillars.Where(pillar => pillar.IsUp).MinBy(pillar => Vector3.Distance(pillar.Place, shark.Position))!;
                spot = pillar.Place + (Vector3.Normalize((pillar.Place - shark.Position) with { Y = 0 }) * away);
                charges++;
            }

            stuns += shark.State == SandShark.Mode.Stunned && before != SandShark.Mode.Stunned ? 1 : 0;
            before = shark.State;
            mission.Hero.Place(spot with { Y = mission.Zone.GetGround(spot.X, spot.Z) }, 0);
            mission.Heal();
            mission.Update(default, Elapsed);
        }

        TestContext.Current.TestOutputHelper?.WriteLine($"pillars at {away}: {stuns} of {charges}");
        charges.Should().BeGreaterThan(8);
        stuns.Should().BeGreaterThan(charges * 3 / 4);
    }

    [Fact]
    public void Saucer_Falls_WhenItsPylonsAreBroken()
    {
        var mission = CreateMission(2, 7);
        var saucer = (Saucer)mission.Boss!;
        saucer.CanBeAimed.Should().BeFalse();

        foreach (var pylon in saucer.Parts)
        {
            pylon.Hurt(pylon.MaxHealth);
        }

        mission.Update(default, Elapsed);

        saucer.State.Should().Be(Saucer.Mode.Fallen);
        saucer.CanBeAimed.Should().BeTrue();
    }

    [Fact]
    public void Wave_PassesUnderAJump()
    {
        var mission = CreateMission(3, 6);
        mission.Hero.Place(mission.Zone.Arena + new Vector3(0, 0, 10), 0);
        mission.Update(new Orders(Vector2.Zero, true, true), Elapsed);
        for (var i = 0; i < 12; i++)
        {
            mission.Update(new Orders(Vector2.Zero, false, true), Elapsed);
        }

        mission.Waves.Add(new Wave(mission.Hero.Position with { Y = mission.Zone.Arena.Y } + new Vector3(0, 0, 2.5f), 13, 30, 10));
        for (var i = 0; i < 10; i++)
        {
            mission.Update(new Orders(Vector2.Zero, false, true), Elapsed);
        }

        mission.Health.Should().Be(mission.Profile.MaxHealth);
    }

    private static Mission CreateMission(int chapter, int step)
    {
        return new Mission(chapter, new Profile { Chapter = chapter, Step = step }, new Random(1));
    }
}
