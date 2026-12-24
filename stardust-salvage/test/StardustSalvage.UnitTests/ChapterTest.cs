using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace StardustSalvage.UnitTests;

public class ChapterTest
{
    [Theory]
    [InlineData(0, 60)]
    [InlineData(0, 144)]
    [InlineData(1, 60)]
    [InlineData(1, 144)]
    [InlineData(2, 60)]
    [InlineData(2, 144)]
    [InlineData(3, 60)]
    [InlineData(3, 144)]
    public void Chapter_CanBePlayedToItsEnd(int chapter, int rate)
    {
        var mission = new Mission(chapter, CreateProfile(chapter), new Random(5));
        var pilot = new Pilot(mission, 1f / rate);

        var isOver = pilot.Play(900);

        TestContext.Current.TestOutputHelper?.WriteLine(
            $"chapter {chapter} at {rate}: {mission.Time:0} s, {pilot.Falls} falls, {pilot.Defeats} defeats, {mission.Profile.Cogs} cogs, {mission.Profile.Glass} glass, "
            + $"goal {mission.Profile.Step} {mission.Goal.Text} at {mission.Hero.Position}, boss {mission.Boss?.Health}, "
            + string.Join(", ", mission.Profile.Weapons.Select(weapon => $"{weapon.Kind} {weapon.Level} {weapon.Ammo:0}")));
        isOver.Should().BeTrue();
    }

    [Fact]
    public void EveryPlace_StandsOnSomething()
    {
        for (var chapter = 0; chapter <= Chapters.Last; chapter++)
        {
            var zone = Chapters.Create(chapter);
            var places = zone.Crates.Concat(zone.Barrels).Concat(zone.Stalls).Concat(zone.Goals.Select(goal => goal.Start)).Concat(zone.Cells).Concat(zone.Stars)
                .Concat(zone.Spawns.Where(spawn => spawn.Kind is not FoeKind.Drone and not FoeKind.Target).Select(spawn => spawn.Place));
            foreach (var place in places)
            {
                zone.GetFloor(place).Should().BeInRange(place.Y - 5.5f, place.Y + 0.6f, $"{place} of {zone.Name} needs a floor");
                zone.IsInside(place + new Vector3(0, 0.8f, 0)).Should().BeFalse($"{place} of {zone.Name} must be free");
            }
        }
    }

    [Fact]
    public void EveryGoal_HasItsTalk()
    {
        for (var chapter = 0; chapter <= Chapters.Last; chapter++)
        {
            foreach (var goal in Chapters.Create(chapter).Goals.Where(goal => goal.Talk is not null))
            {
                Story.Get(goal.Talk!).Should().NotBeEmpty();
            }
        }
    }

    /// <summary>
    /// Gives what a player who buys little has at the start of a chapter.
    /// </summary>
    private static Profile CreateProfile(int chapter)
    {
        var profile = new Profile { Chapter = chapter };
        if (chapter > 0)
        {
            profile.Give(WeaponKind.Popper);
            var sparker = profile.Give(WeaponKind.Sparker);
            sparker.Level = chapter + 1;
        }

        if (chapter > 1)
        {
            profile.Give(WeaponKind.Swarm).Level = chapter;
            profile.Give(WeaponKind.Ribbon).Level = chapter - 1;
        }

        profile.Cogs = 1300;
        for (var i = 1; i < chapter; i++)
        {
            profile.BuyArmor();
        }

        return profile;
    }
}
