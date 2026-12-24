using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace StardustSalvage.UnitTests;

public sealed class QuestTest
{
    private const float Elapsed = 1 / 60f;

    public static TheoryData<int> Worlds => [.. Enumerable.Range(0, Chapters.Count)];

    [Theory]
    [MemberData(nameof(Worlds))]
    public void Quest_CanBeDone_InEachWorld(int chapter)
    {
        var mission = Create(chapter);
        var (cogs, glass) = (mission.Profile.Cogs, mission.Profile.Glass);
        var quest = mission.Errand.Quest;
        var pilot = new Pilot(mission, Elapsed);
        Stop[] way = chapter switch
        {
            // goes over the stones to the next island
            0 => [At(0), At(1), At(2), At(3), new(-20, 0, 0), new(0, 0, 0), At(4)],
            4 => [At(0), At(1), new(0, 1.8f, -15), new(0, 1.7f, -19), new(0, 0.9f, -23.5f), new(2, 1.1f, -30), At(2), At(3), new(-10, 1.8f, -52), new(8, 1.8f, -50), At(4)],
            7 => [At(0), new(0, 0, -9), new(0, 1, -30), new(10, 1, -37), At(1), new(10, 1, -37), At(2), new(0, 1, -44), new(0, 15.5f, -53, Stop.Wind), new(0, 14, -66), At(3)],
            9 => [At(0), new(0, 0, -5), At(2), new(-22, 0, 2), At(1), new(-20, 0, 2), new(0, 0, -10), new(0, 0, -24), new(0, 0, -41), At(3), new(0, 0, -56), At(4)],
            _ => [.. quest.Places.Select((_, i) => At(i))]
        };

        var isDone = pilot.DoQuest(150, way);

        TestContext.Current.TestOutputHelper?.WriteLine(
            $"quest {chapter} {quest.Kind}: {mission.Errand.Count}/{mission.Errand.Total}, {mission.Errand.TimeLeft:0} of {quest.Time:0} s left, "
            + $"{mission.Time:0} s, {pilot.Falls} falls, at {mission.Hero.Position}");
        isDone.Should().BeTrue();
        mission.Profile.Quests.Should().Equal(chapter);
        mission.Profile.Cogs.Should().BeGreaterThanOrEqualTo(cogs + Errand.GetCogs(mission.Zone));
        mission.Profile.Glass.Should().BeGreaterThanOrEqualTo(glass + Quest.Glass);
        // comes after the talks of the goals that the way reached
        var talks = new List<string?>();
        for (var i = 0; i < 6; i++)
        {
            talks.Add(mission.Talk);
            mission.Talk = null;
            mission.Update(default, Elapsed);
        }

        talks.Should().Contain(Quest.GetTalk(chapter, "done"));

        Stop At(int index)
        {
            var place = quest.Places[index];
            return new Stop(place.X, quest.Kind == QuestKind.Race ? place.Y - 1.6f : place.Y, place.Z);
        }
    }

    [Theory]
    [MemberData(nameof(Worlds))]
    public void Friend_HasWords_ForEachMoment(int chapter)
    {
        foreach (var part in chapter == 0 ? ["early", "ask", "wait", "done", "after"] : new[] { "ask", "wait", "done", "after" })
        {
            Story.Get(Quest.GetTalk(chapter, part)).Should().NotBeEmpty();
        }
    }

    [Theory]
    [MemberData(nameof(Worlds))]
    public void Friend_CanBeTalkedTo_WithoutTheStallOrTheShip(int chapter)
    {
        var mission = Create(chapter);
        var place = mission.Errand.Quest.Place + new Vector3(0, 0, 1.4f);
        mission.Hero.Place(place with { Y = mission.Zone.GetFloor(place + Vector3.Up) }, 0);

        mission.IsFriendOpen.Should().BeTrue();
        mission.IsNearStall.Should().BeFalse();
        mission.IsShipOpen.Should().BeFalse();
    }

    [Fact]
    public void Race_IsLost_WhenTheTimeIsOver_AndCanBeTriedAgain()
    {
        var mission = Create(1);
        var errand = mission.Errand;
        errand.Talk();
        Run(mission, 60);
        errand.TimeLeft.Should().Be(errand.Quest.Time);

        mission.Hero.Place(errand.Quest.Places[0] - new Vector3(0, 1.6f, 0), 0);
        Run(mission, (int)(errand.Quest.Time * 60) + 10);

        (errand.IsActive, errand.IsDone, errand.IsOffered).Should().Be((false, false, true));
        errand.Talk();
        (errand.IsActive, errand.Count).Should().Be((true, 0));
    }

    [Fact]
    public void FirstQuest_WaitsUntilTheHeroCanShoot()
    {
        new Mission(0, new Profile(), new Random(1)).Errand.IsOffered.Should().BeFalse();
        new Mission(0, new Profile { Step = 3 }, new Random(1)).Errand.IsOffered.Should().BeTrue();
    }

    [Fact]
    public void Quests_AreSaved_AndAllOfThemGiveTheGoldenHammer()
    {
        var profile = new Profile();
        profile.Quests.UnionWith(Enumerable.Range(0, Chapters.Count - 1));
        profile.HasGoldenHammer.Should().BeFalse();
        profile.Quests.Add(Chapters.Count - 1);

        var copy = new Profile(profile.GetData());

        copy.Quests.Should().HaveCount(Chapters.Count);
        copy.HasGoldenHammer.Should().BeTrue();
        Story.Get("quest-all").Should().NotBeEmpty();
    }

    [Fact]
    public void Moon_LetsTheHeroJumpHigher()
    {
        GetHeight(9).Should().BeGreaterThan(GetHeight(4) * 1.7f);

        static float GetHeight(int chapter)
        {
            var mission = Create(chapter);
            var start = mission.Hero.Position.Y;
            var highest = start;
            for (var i = 0; i < 90; i++)
            {
                mission.Update(new Orders(Vector2.Zero, i == 0, true), Elapsed);
                highest = MathF.Max(highest, mission.Hero.Position.Y);
            }

            return highest - start;
        }
    }

    private static Mission Create(int chapter)
    {
        var profile = ChapterTest.CreateProfile(chapter);
        profile.Give(WeaponKind.Sparker);
        profile.Step = chapter == 0 ? 4 : 0;
        var mission = new Mission(chapter, profile, new Random(3)) { Talk = null };
        // leaves only the enemies of the quest
        mission.Foes.Clear();
        return mission;
    }

    private static void Run(Mission mission, int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            mission.Update(default, Elapsed);
        }
    }
}
