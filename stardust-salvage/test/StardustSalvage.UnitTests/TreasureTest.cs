using System.Text.Json;
using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace StardustSalvage.UnitTests;

public class TreasureTest
{
    private const float Elapsed = 1 / 60f;

    [Fact]
    public void Treasure_IsTakenOnce_AndTellsWhatItDoes()
    {
        var mission = Create();
        mission.Talk = null;
        mission.Hero.Place(mission.Zone.Treasure, 0);

        mission.Update(default, Elapsed);

        mission.Profile.Treasures.Should().Equal((Treasure)mission.Chapter);
        mission.Talk.Should().Be(TreasureSpec.GetTalk((Treasure)mission.Chapter));
        mission.ClearEvents();
        mission.Talk = null;
        mission.Update(default, Elapsed);
        mission.Events.Should().NotContain(happening => happening.Kind == EventKind.Treasure);
        mission.Talk.Should().BeNull();
    }

    [Fact]
    public void Umbrella_GlidesFarther()
    {
        GetFall(Treasure.Umbrella).Should().BeLessThan(GetFall() * 0.75f);

        static float GetFall(params Treasure[] treasures)
        {
            var mission = Create(treasures);
            mission.Hero.Place(new Vector3(0, 30, 0), 0);
            for (var i = 0; i < 100; i++)
            {
                mission.Update(new Orders(Vector2.Zero, i is 0 or 20, true), Elapsed);
            }

            return 30 - mission.Hero.Position.Y + 3;
        }
    }

    [Fact]
    public void Spring_GivesOneMoreJump()
    {
        GetHeight(Treasure.Spring).Should().BeGreaterThan(GetHeight() + 1.2f);

        static float GetHeight(params Treasure[] treasures)
        {
            var mission = Create(treasures);
            var highest = 0f;
            for (var i = 0; i < 120; i++)
            {
                mission.Update(new Orders(Vector2.Zero, i % 24 == 0 && i < 72, true), Elapsed);
                highest = MathF.Max(highest, mission.Hero.Position.Y);
            }

            return highest;
        }
    }

    [Fact]
    public void Ember_SavesOnce()
    {
        var mission = Create(Treasure.Ember);
        mission.HurtHero(9999, Vector3.Zero);
        mission.IsDown.Should().BeFalse();
        mission.Health.Should().BeGreaterThan(0);

        Run(mission, default, 60 * 3);
        mission.HurtHero(9999, Vector3.Zero);
        mission.IsDown.Should().BeTrue();
    }

    [Fact]
    public void Sunstone_RepairsInPeace()
    {
        GetHealth(Treasure.Sunstone).Should().BeGreaterThan(GetHealth());

        static float GetHealth(params Treasure[] treasures)
        {
            var mission = Create(treasures);
            mission.HurtHero(50, Vector3.Zero);
            Run(mission, default, 60 * 8);
            return mission.Health;
        }
    }

    [Fact]
    public void Toaster_FillsTheWeapons()
    {
        var mission = Create(Treasure.Toaster);
        // is not the first weapon, which fills itself without a treasure
        var weapon = mission.Profile.Give(WeaponKind.Popper);
        weapon.Ammo = 0;

        Run(mission, default, 60 * 10);

        weapon.Ammo.Should().BeInRange(2, 5);
    }

    [Fact]
    public void Travel_KeepsThePlaceOfTheTale()
    {
        var profile = new Profile { Chapter = 5, Step = 2 };
        profile.CanVisit(1).Should().BeTrue();
        profile.CanVisit(6).Should().BeFalse();

        profile.Travel(1);
        (profile.Chapter, profile.Step, profile.IsVisiting).Should().Be((1, 0, true));
        profile.Step = 3;
        var copy = new Profile(profile.GetData());
        copy.Travel(4);
        copy.Advance().Should().BeFalse();

        (copy.Chapter, copy.Step, copy.IsVisiting).Should().Be((5, 2, false));
    }

    [Fact]
    public void Tale_GoesThroughAllTheWorlds_AndEndsOnce()
    {
        var profile = new Profile();
        var visited = new List<int> { profile.Chapter };
        while (!profile.Advance())
        {
            visited.Add(profile.Chapter);
        }

        visited.Should().Equal(Chapters.Order);
        (profile.IsFinished, profile.Chapter, profile.CanVisit(8)).Should().Be((true, 0, true));
    }

    /// <summary>
    /// Reads a game of a player who saved before there were treasures.
    /// </summary>
    [Fact]
    public void OldSave_StillLoads()
    {
        const string text = """
            {"Cogs":120,"Glass":3,"Armor":1,"Chapter":2,"Step":4,"IsFinished":false,"HasBoots":true,"Current":0,"Weapons":[],"Found":["1-2"]}
            """;

        var profile = new Profile(JsonSerializer.Deserialize<ProfileData>(text)!);

        (profile.Chapter, profile.Step, profile.TaleChapter, profile.IsVisiting).Should().Be((2, 4, 2, false));
        profile.Treasures.Should().BeEmpty();
        profile.CanVisit(5).Should().BeTrue();
        profile.CanVisit(6).Should().BeFalse();
    }

    private static Mission Create(params Treasure[] treasures)
    {
        // plays on the first island, where the ground is flat and no enemy is near
        var profile = new Profile { Chapter = 4 };
        profile.Treasures.UnionWith(treasures);
        var mission = new Mission(4, profile, new Random(1));
        mission.Foes.Clear();
        return mission;
    }

    private static void Run(Mission mission, Orders orders, int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            mission.Update(orders, Elapsed);
        }
    }
}
