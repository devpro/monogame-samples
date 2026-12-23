using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace QuietVale.UnitTests;

public class TaleTest(ITestOutputHelper output)
{
    private static readonly string[] s_detours =
        [Landmarks.Pim, Landmarks.TowerChest, Landmarks.WoodChest, Landmarks.PondChest, Landmarks.Pim, Landmarks.Brann, Landmarks.Osk, "Echo 1", "Echo 2", "Echo 3", "Echo 4"];

    [Theory]
    [InlineData(0.8f, false)]
    [InlineData(0.8f, true)]
    [InlineData(0.4f, true)]
    [InlineData(0.15f, true)]
    public void Tale_CanBeFinished(float skill, bool isCurious)
    {
        for (var seed = 1; seed <= 3; seed++)
        {
            var tale = new Tale(new Random(seed));
            var player = new Player(tale, new Random(seed), skill);

            var isFinished = player.Play(60, isCurious ? s_detours : null);

            output.WriteLine($"Skill {skill}, curious {isCurious}: {tale.Chapter} in {tale.PlayTime / 60:0.0} minutes, level {tale.Level}, "
                + $"{player.Falls} falls, {player.Wounds} wounds, "
                + $"boss {player.BossTime:0} s and {player.BossWounds} wounds, "
                + $"stones {string.Join(", ", tale.Stones.Select(stone => stone.Level))}, echoes {tale.Echoes}, at {tale.Hero.Position}");
            isFinished.Should().BeTrue();
        }
    }

    [Fact]
    public void Talk_WithMaud_BringsNeve()
    {
        var tale = Start();

        tale.HasNeve.Should().BeTrue();
        tale.Chapter.Should().Be(Chapter.TheSongs);
        tale.GetGoal().Targets.Should().HaveCount(2, "the two songs can be found in any order");
    }

    [Fact]
    public void Choosing_AlmostStopsTheFight()
    {
        var tale = Start();
        var foe = Meet(tale, 5);
        Run(tale, new Orders(), 0.1f);
        var before = foe.Position;

        Run(tale, new Orders(IsChoosing: true), 1);

        Vector2.Distance(before, foe.Position).Should().BeLessThan(0.3f);
        tale.Hero.Health.Should().Be(tale.Hero.MaxHealth);
    }

    [Fact]
    public void Attack_GoesOn_WhileItIsHeld()
    {
        var tale = Start();
        var foe = Meet(tale, 2);

        Run(tale, new Orders(IsAttacking: true), 3);

        foe.IsAlive.Should().BeFalse();
    }

    [Fact]
    public void Block_StopsMostOfABlow_AndAllOfItAtTheLastMoment()
    {
        Fall(new Orders()).Should().BeGreaterThan(5);
        Fall(new Orders(IsBlocking: true)).Should().BeInRange(1, 3);

        var tale = Start();
        var foe = Meet(tale, 1.8f);
        RunUntil(tale, new Orders(), () => foe.State == FighterState.Prepare && foe.StateDuration - foe.StateTime < 0.15f);
        Run(tale, new Orders(IsBlocking: true), 0.3f);
        tale.Hero.Health.Should().Be(tale.Hero.MaxHealth);
        foe.State.Should().Be(FighterState.Stunned);

        int Fall(Orders orders)
        {
            var other = Start();
            var minion = Meet(other, 1.8f);
            RunUntil(other, orders, () => minion.State == FighterState.Prepare);
            RunUntil(other, orders, () => minion.State != FighterState.Prepare);
            return other.Hero.MaxHealth - other.Hero.Health;
        }
    }

    [Fact]
    public void Ember_HurtsAndBurns()
    {
        var tale = Start();
        var foe = Meet(tale, 6);
        var breath = tale.Breath;

        tale.Step(new Orders(Command: Command.Ember), Player.Elapsed);
        Run(tale, new Orders(IsBlocking: true), 0.8f);

        tale.Breath.Should().BeLessThan(breath);
        foe.Health.Should().BeLessThan(foe.MaxHealth);
    }

    [Fact]
    public void Spell_StaysReady_OnceItIsChosen()
    {
        var tale = new Tale(new Random(1), new TaleData { Chapter = Chapter.TheSongs, Stones = new() { [StoneKind.Ember] = 0, [StoneKind.Dawn] = 0 } });
        var breath = tale.Breath;

        tale.Step(new Orders(Command: Command.Dawn), Player.Elapsed);

        tale.Spell.Should().Be(StoneKind.Dawn);
        tale.Breath.Should().BeGreaterThanOrEqualTo(breath, "nothing is spent without a wound to heal");
        new Tale(new Random(1), tale.GetData()).Spell.Should().Be(StoneKind.Dawn);

        tale.ChangeSpell(1);
        tale.Spell.Should().Be(StoneKind.Ember, "the stones that are not found are left out");
    }

    [Fact]
    public void Everybody_StandsStill_WhileAMessageIsRead()
    {
        var tale = new Tale(new Random(1), new TaleData { Chapter = Chapter.TheSongs, Stones = new() { [StoneKind.Ember] = 0 } });
        tale.Hero.Position = Landmarks.Get("Echo 1").Position + new Vector2(0, 5);
        for (var i = 0; i < 300 && tale.Talk is null; i++)
        {
            tale.Step(new Orders(new Vector2(0, -1)), Player.Elapsed);
        }

        tale.Talk.Should().NotBeNull("the echo speaks");
        tale.Step(new Orders(new Vector2(0, -1)), Player.Elapsed);

        tale.Foes.Append(tale.Hero).Append(tale.Neve).Should().OnlyContain(fighter => !fighter.IsMoving);
    }

    [Fact]
    public void Candle_GoesFromOsk_ToTheGrave_AndBack()
    {
        var tale = new Tale(new Random(1), new TaleData { Chapter = Chapter.TheWayHome, Stones = new() { [StoneKind.Ember] = 0 } });
        var grave = Landmarks.Get(Landmarks.LisGrave);
        tale.IsThere(grave).Should().BeFalse("nobody has spoken of Lis yet");

        Visit(tale, Landmarks.Osk);
        tale.IsThere(grave).Should().BeTrue();

        Visit(tale, Landmarks.LisGrave);
        tale.IsThere(grave).Should().BeFalse();
        tale.Has(Landmarks.LisGrave).Should().BeTrue();

        Visit(tale, Landmarks.Osk);
        tale.Has(Tale.OskThanks).Should().BeTrue();
    }

    [Fact]
    public void Rest_BeforeTheGate_BringsATalk_Once()
    {
        var tale = new Tale(new Random(1), new TaleData { Chapter = Chapter.TheGate, Stones = new() { [StoneKind.Ember] = 0 } });

        Visit(tale, "Shrine of the graves").Should().BeGreaterThan(3);
        Visit(tale, "Shrine of the graves").Should().Be(0, "a second rest is only a rest");
    }

    [Fact]
    public void Echoes_ChangeTheFarewell_WhenAllAreHeard()
    {
        Story.GetFarewell(true).Lines.Count.Should().BeGreaterThan(Story.GetFarewell(false).Lines.Count);
        Story.GetFarewell(true).End.Should().Be(TalkEnd.FreeSongs);
    }

    [Fact]
    public void Walk_BringsNewWords()
    {
        var tale = new Tale(new Random(1), new TaleData { Chapter = Chapter.TheSongs, Stones = new() { [StoneKind.Ember] = 0 } });
        var words = new HashSet<string>();
        for (var i = 0; i < 3 * 60 * 60; i++)
        {
            tale.Step(new Orders(), Player.Elapsed);
            if (tale.Subtitle is { } line)
            {
                words.Add(line.Text);
            }
        }

        words.Count.Should().BeGreaterThan(9);
    }

    /// <summary>
    /// Uses a place, reads all that is said, and counts the lines.
    /// </summary>
    private static int Visit(Tale tale, string name)
    {
        tale.Hero.Position = Landmarks.Get(name).Position + new Vector2(0, 1.5f);
        tale.Step(new Orders(), Player.Elapsed);
        tale.Step(new Orders(IsUsing: true), Player.Elapsed);
        var lines = 0;
        for (; tale.Talk is not null; lines++)
        {
            tale.Continue();
        }

        return lines;
    }

    [Fact]
    public void Command_IsRefused_WhenItIsNotPossible()
    {
        var tale = Start();
        tale.TakeEvents();

        tale.Step(new Orders(Command: Command.Frost), Player.Elapsed);

        tale.TakeEvents().Should().Contain(item => item.Kind == TaleEventKind.Refused);
        tale.GetObstacle(Command.Frost).Should().Be("Not found");
        tale.GetObstacle(Command.Crescendo).Should().Be("0%");
    }

    [Fact]
    public void Fall_BringsTheHeroBack_AndLosesNothing()
    {
        var tale = Start();
        var foe = Meet(tale, 1.5f);
        tale.Hero.Health = 1;

        RunUntil(tale, new Orders(), () => !tale.Hero.IsAlive);
        Run(tale, new Orders(), Tale.FallTime + 0.2f);

        tale.Hero.Health.Should().Be(tale.Hero.MaxHealth);
        Vector2.Distance(tale.Hero.Position, tale.Shrine.Position).Should().BeLessThan(4);
        tale.Chapter.Should().Be(Chapter.TheSongs);
        foe.IsAlive.Should().BeTrue();
    }

    [Theory]
    [InlineData(Chapter.TheSongs)]
    [InlineData(Chapter.TheChoirmaster)]
    [InlineData(Chapter.TheWayHome)]
    [InlineData(Chapter.TheEnd)]
    public void SavedTale_IsTheSameAfterAReturn(Chapter chapter)
    {
        var folder = Directory.CreateTempSubdirectory("quiet-vale");
        try
        {
            var file = new SaveFile(Path.Combine(folder.FullName, "tale.json"));
            var data = new TaleData
            {
                Chapter = chapter,
                Flags = [Landmarks.TowerChest, "Echo 1", "Met"],
                Shrine = "Shrine of the graves",
                Level = 4,
                Experience = 12,
                Potions = 2,
                Stones = new() { [StoneKind.Ember] = 90, [StoneKind.Frost] = 5 },
                SwordStone = StoneKind.Frost,
                PlayTime = 321
            };

            file.Save(new Tale(new Random(1), data).GetData()).Should().BeTrue();

            var tale = new Tale(new Random(1), file.Load());
            tale.GetData().Should().BeEquivalentTo(data);
            tale.FindStone(StoneKind.Ember)!.Level.Should().Be(2);
            tale.Foes.Count.Should().Be(chapter >= Chapter.TheWayHome ? 0 : tale.Foes.Count);
        }
        finally
        {
            folder.Delete(true);
        }
    }

    [Fact]
    public void SavedTale_IsIgnored_WhenItIsDamaged()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "{ \"Chapter\": ");

            new SaveFile(path).Load().Should().BeNull();
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static Tale Start()
    {
        var tale = new Tale(new Random(3));
        var player = new Player(tale, new Random(3), 1);
        while (tale.Chapter == Chapter.TheQuiet)
        {
            if (tale.Talk is null)
            {
                player.Go(Landmarks.Get(Landmarks.Maud).Position, true);
            }
            else
            {
                tale.Continue();
            }
        }

        return tale;
    }

    /// <summary>
    /// Brings a single enemy in front of the hero.
    /// </summary>
    private static Fighter Meet(Tale tale, float distance)
    {
        var foe = tale.Foes[0];
        tale.Hero.Position = new Vector2(0, 24);
        tale.Neve.Position = new Vector2(0, 40);
        foe.Position = tale.Hero.Position - new Vector2(0, distance);
        tale.Hero.Facing = new Vector2(0, -1);
        return foe;
    }

    private static void Run(Tale tale, Orders orders, float time)
    {
        for (var i = 0; i < time / Player.Elapsed; i++)
        {
            tale.Step(orders, Player.Elapsed);
        }
    }

    private static void RunUntil(Tale tale, Orders orders, Func<bool> isDone)
    {
        for (var i = 0; i < 1200 && !isDone(); i++)
        {
            tale.Step(orders, Player.Elapsed);
        }

        isDone().Should().BeTrue();
    }
}
