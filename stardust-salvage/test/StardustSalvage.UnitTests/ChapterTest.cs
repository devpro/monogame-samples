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
    [InlineData(4, 60)]
    [InlineData(4, 144)]
    [InlineData(5, 60)]
    [InlineData(5, 144)]
    [InlineData(6, 60)]
    [InlineData(6, 144)]
    [InlineData(7, 60)]
    [InlineData(7, 144)]
    [InlineData(8, 60)]
    [InlineData(8, 144)]
    [InlineData(9, 60)]
    [InlineData(9, 144)]
    [InlineData(10, 60)]
    [InlineData(10, 144)]
    [InlineData(11, 60)]
    [InlineData(11, 144)]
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

    /// <summary>
    /// Follows the side path of each world, with the jumps that every hero has.
    /// </summary>
    [Theory]
    [InlineData(0, 1, 38, 8)]
    [InlineData(1, 1, 44, -36)]
    [InlineData(2, 4, -15, -216)]
    [InlineData(3, 3, -11, -92)]
    [InlineData(4, 1, -46, -40)]
    [InlineData(5, 1, -44, -72)]
    [InlineData(6, 1, -28, -20)]
    [InlineData(7, 2, -8, -70)]
    [InlineData(8, 0, 10, 14)]
    [InlineData(9, 0, -22, 1)]
    [InlineData(10, 0, 22, 1)]
    [InlineData(11, 1, -17, -66)]
    public void Treasure_CanBeReached(int chapter, int step, float x, float z)
    {
        var profile = CreateProfile(chapter);
        profile.Step = step;
        var mission = new Mission(chapter, profile, new Random(5));
        mission.Foes.Clear();
        mission.Zone.Update(0, []);
        mission.Hero.Place(new Vector3(x, mission.Zone.GetFloor(new Vector3(x, 40, z)), z), 0);
        var pilot = new Pilot(mission, 1 / 60f);
        Stop[] way = chapter switch
        {
            0 => [new(46, 0.8f, 9), new(52, 2.6f, 5)],
            1 => [Above(50, -42), Above(56, -48), Above(50, -54)],
            2 => [new(-23.5f, 13.6f, -218), new(-31, 15.4f, -223)],
            3 => [new(-19.5f, 10.6f, -92), new(-27, 12.4f, -97)],
            4 => [new(-48, 1.8f, -47), new(-48, 8, -61)],
            5 => [Above(-52, -76), Above(-58, -80), Above(-63, -74)],
            6 => [Above(-34, -24), Above(-40, -29), Above(-42, -37)],
            9 => [new(-37, 3, 2), new(-49, 8, -8)],
            10 => [new(37, 0.3f, 0.5f), new(37, 11, -4, 6), new(37, 11, -9)],
            11 => [new(-28, 3.6f, -66), new(-35, 5.6f, -71), new(-41, 7.6f, -65)],
            7 => [new(-18, 26.5f, -70, Stop.Wind), new(-28, 25, -70)],
            _ => [new(16, mission.Zone.GetGround(16, 17), 17), new(20, mission.Zone.GetGround(20, 6), 6), new(22, 0, 0), new(35, 0.1f, 0)]
        };

        var isTaken = pilot.TakeTreasure(60, way);

        TestContext.Current.TestOutputHelper?.WriteLine($"chapter {chapter}: {mission.Time:0} s, {pilot.Falls} falls, at {mission.Hero.Position}");
        isTaken.Should().BeTrue();
        profile.Treasures.Should().ContainSingle().Which.Should().Be((Treasure)chapter);

        Stop Above(float px, float pz)
        {
            return new Stop(px, mission.Zone.GetFloor(new Vector3(px, 40, pz)), pz);
        }
    }

    [Fact]
    public void Order_GoesOnceThroughEveryWorld()
    {
        Chapters.Order.Order().Should().Equal(Enumerable.Range(0, Chapters.Count));
        Chapters.Order[^1].Should().Be(Chapters.Final);
        Enum.GetValues<Treasure>().Should().HaveCount(Chapters.Count);
    }

    [Fact]
    public void EveryPlace_StandsOnSomething()
    {
        for (var chapter = 0; chapter < Chapters.Count; chapter++)
        {
            var zone = Chapters.Create(chapter);
            var places = zone.Crates.Concat(zone.Barrels).Concat(zone.Stalls.Select(stall => stall + new Vector3(0, 0,
                1.6f))).Concat(zone.Goals.Select(goal => goal.Start)).Concat(zone.Cells).Concat(zone.Stars).Append(zone.Treasure).Append(zone.Quest.Place)
                .Concat(zone.Quest.Kind == QuestKind.Targets ? [] : zone.Quest.Places)
                .Concat(zone.Lamps.Select(lamp => lamp.Place)).Concat(zone.Springs.Select(spring => spring.Place))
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
        for (var chapter = 0; chapter < Chapters.Count; chapter++)
        {
            Story.Get(TreasureSpec.GetTalk((Treasure)chapter)).Should().NotBeEmpty();
            foreach (var goal in Chapters.Create(chapter).Goals.Where(goal => goal.Talk is not null))
            {
                Story.Get(goal.Talk!).Should().NotBeEmpty();
            }
        }
    }

    /// <summary>
    /// Gives what a player who buys little has at the start of a chapter.
    /// </summary>
    public static Profile CreateProfile(int chapter)
    {
        var profile = new Profile { Chapter = chapter };
        var rank = Chapters.GetRank(chapter);
        if (rank > 0)
        {
            profile.Give(WeaponKind.Popper);
            var sparker = profile.Give(WeaponKind.Sparker);
            sparker.Level = Math.Min(Weapon.LastLevel, 1 + ((rank + 1) / 2));
        }

        if (rank > 3)
        {
            profile.Give(WeaponKind.Swarm).Level = Math.Min(Weapon.LastLevel, rank / 2);
            profile.Give(WeaponKind.Ribbon).Level = Math.Max(1, (rank / 2) - 1);
        }

        profile.Cogs = 2000;
        for (var i = 1; i < (rank + 1) / 2; i++)
        {
            profile.BuyArmor();
        }

        return profile;
    }
}
