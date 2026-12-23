using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace QuietVale.UnitTests;

public class WhiteRoadTest(ITestOutputHelper output)
{
    private static readonly string[] s_detours =
        [Landmarks.Juna, Landmarks.Corin, "Lamp of the bend", Landmarks.CampChest, Landmarks.LakeChest, Landmarks.GaleStone, Landmarks.PineChest, Landmarks.Juna];

    private readonly WhiteRoad _road = new();

    public static TheoryData<string> Marks => [.. Landmarks.OfWhiteRoad.Select(mark => mark.Name)];

    [Theory]
    [MemberData(nameof(Marks))]
    public void Landmark_CanBeReachedFromTheInn(string name)
    {
        var mark = Landmarks.Get(name);

        var way = Player.FindPath(_road, _road.Start, mark.Position, true);

        way.Should().NotBeNull();
        (way!.Count == 0 ? 0 : Vector2.Distance(way[^1], mark.Position)).Should().BeLessThan(mark.Reach);
    }

    [Fact]
    public void Shrines_StandAtTheInn_AndBeforeTheBoss_ApartFromTheRest()
    {
        var shrines = Landmarks.OfWhiteRoad.Where(mark => mark.Kind == LandmarkKind.Shrine).ToList();

        shrines.Should().HaveCount(2);
        shrines.Should().ContainSingle(shrine => Vector2.Distance(shrine.Position, _road.Square) < 9);
        shrines.Should().ContainSingle(shrine => Vector2.Distance(shrine.Position, _road.Gate) < 10 && shrine.Position.Y > _road.Gate.Y);
        foreach (var shrine in shrines)
        {
            _road.Props.Where(prop => Vector2.Distance(prop.Position, shrine.Position) < prop.Solid + 1.7f).Select(prop => prop.Model).Should().BeEmpty();
            Landmarks.OfWhiteRoad.Where(mark => mark != shrine && Vector2.Distance(mark.Position, shrine.Position) < 4).Select(mark => mark.Name).Should().BeEmpty();
        }
    }

    [Fact]
    public void Pass_ClosesTheSummit()
    {
        Player.FindPath(_road, _road.Start, _road.Arena, false).Should().BeNull();
        Player.FindPath(_road, _road.Start, _road.Arena, true).Should().NotBeNull();
    }

    [Fact]
    public void Path_IsAlwaysFree()
    {
        foreach (var path in _road.Paths)
        {
            for (var i = 1; i < path.Length; i++)
            {
                for (var amount = 0f; amount <= 1; amount += 0.05f)
                {
                    var place = Vector2.Lerp(path[i - 1], path[i], amount);
                    if (Vector2.Distance(place, _road.Square) > 4)
                    {
                        _road.IsFree(place, 0.45f).Should().BeTrue($"nothing stands on the path at {place}");
                    }
                }
            }
        }
    }

    [Fact]
    public void Ground_HasNoStep_WhereOneCanWalk()
    {
        for (var x = -Land.HalfWidth; x < Land.HalfWidth; x += 1.7f)
        {
            for (var y = Land.North; y < Land.South; y += 1.7f)
            {
                var place = new Vector2(x, y);
                if (_road.IsOpen(place, true) && _road.IsOpen(place + new Vector2(0.5f, 0), true))
                {
                    MathF.Abs(_road.GetHeight(place) - _road.GetHeight(place + new Vector2(0.5f, 0))).Should().BeLessThan(0.8f, $"the slope is soft at {place}");
                }
            }
        }
    }

    [Theory]
    [InlineData(0.8f, false)]
    [InlineData(0.8f, true)]
    [InlineData(0.4f, true)]
    [InlineData(0.15f, true)]
    public void Road_CanBeFinished(float skill, bool isCurious)
    {
        for (var seed = 1; seed <= 3; seed++)
        {
            var tale = Travel(seed, isCurious ? 8 : 6);
            var player = new Player(tale, new Random(seed), skill);

            var isFinished = player.Play(60, isCurious ? s_detours : null, Chapter.TheThaw);

            output.WriteLine($"Skill {skill}, curious {isCurious}: {tale.Chapter} in {tale.PlayTime / 60:0.0} minutes, level {tale.Level}, "
                + $"{player.Falls} falls, {player.Wounds} wounds, boss {player.BossTime:0} s and {player.BossWounds} wounds, at {tale.Hero.Position}");
            isFinished.Should().BeTrue();
        }
    }

    [Fact]
    public void Maud_SendsThemToTheRoad_AndNothingIsLost()
    {
        var tale = Travel(1, 7);

        tale.Land.Should().BeOfType<WhiteRoad>();
        tale.Level.Should().Be(7);
        tale.Stones.Should().HaveCount(3);
        tale.Shrine.Name.Should().Be("Shrine of the inn");
        tale.Foes.Should().Contain(foe => foe.Kind == FighterKind.Lampwarden);
        tale.Has("Met").Should().BeFalse("the last fight of the road is another one");
        tale.IsGateOpen.Should().BeFalse();
        tale.IsCalm.Should().BeFalse();
    }

    [Fact]
    public void Lamp_WaitsUntilTheEnemiesAreGone()
    {
        var tale = Load(Chapter.TheLamps);
        var lamp = Landmarks.Get("Lamp of the camp");
        tale.Hero.Position = lamp.Position + new Vector2(0, 1.5f);

        tale.Step(new Orders(IsUsing: true), 0);
        tale.Lamps.Should().Be(0);

        foreach (var foe in tale.Foes)
        {
            foe.Health = 0;
        }

        tale.Step(new Orders(IsUsing: true), 0);
        tale.Lamps.Should().Be(1);
        tale.IsThere(lamp).Should().BeFalse();
        tale.GetGoal().Targets.Should().HaveCount(3);
    }

    [Fact]
    public void Lamp_WakesTheOnesWhoHoldIt()
    {
        var tale = Load(Chapter.TheLamps);
        var lamp = Landmarks.Get("Lamp of the camp");
        var foe = tale.Foes.First(foe => Vector2.Distance(foe.Home, lamp.Position) < 9);
        Clear(tale, foe);
        foe.Position = lamp.Position - new Vector2(0, 11.5f);
        tale.Hero.Position = lamp.Position + new Vector2(0, 1.5f);

        tale.Step(new Orders(IsUsing: true), 0);

        foe.IsAngry.Should().BeTrue("nobody finds an enemy who sleeps out of sight");
    }

    [Fact]
    public void Dark_ProtectsTheWarden_UntilTheThreeLampsBurn()
    {
        var tale = Load(Chapter.TheWarden, "Met", "Truth");
        var boss = tale.Boss!;
        tale.Hero.Position = boss.Position + new Vector2(0, 7);
        boss.IsAngry = true;
        boss.Health = boss.MaxHealth / 2;
        for (var i = 0; i < 1200 && !tale.IsDark; i++)
        {
            tale.Hero.Health = tale.Hero.MaxHealth;
            tale.Step(new Orders(), Player.Elapsed);
        }

        tale.IsDark.Should().BeTrue();
        tale.GetGoal().Targets.Should().HaveCount(3);
        foreach (var mark in Landmarks.OfWhiteRoad.Where(mark => mark.Kind == LandmarkKind.Brazier))
        {
            tale.Hero.Health = tale.Hero.MaxHealth;
            tale.Hero.Enter(FighterState.Free);
            tale.Hero.Position = mark.Position + new Vector2(0, 1);
            tale.Step(new Orders(IsUsing: true), 0);
        }

        tale.IsDark.Should().BeFalse();
        boss.State.Should().Be(FighterState.Stunned, "the light is the moment to strike");
    }

    [Fact]
    public void Shield_StopsTheFront_ButNotTheBack()
    {
        Strike(new Vector2(0, 1)).Should().BeLessThan(Strike(new Vector2(0, -1)) / 2);

        static int Strike(Vector2 facing)
        {
            var tale = Load(Chapter.TheLamps);
            var foe = tale.Foes.First(foe => foe.Kind == FighterKind.Bearer);
            Clear(tale, foe);
            tale.Hero.Position = new Vector2(0, 40);
            tale.Hero.Facing = new Vector2(0, -1);
            foe.Position = new Vector2(0, 38);
            foe.Enter(FighterState.Free);
            foe.IsAngry = true;
            // reads the blow from the events, because an enemy far from its home heals at once
            for (var i = 0; i < 40; i++)
            {
                foe.Facing = facing;
                foe.Enter(FighterState.Free);
                tale.Step(new Orders(IsAttacking: true), Player.Elapsed);
                if (tale.TakeEvents().FirstOrDefault(item => item.Kind == TaleEventKind.Hit && item.Actor == foe) is { } hit)
                {
                    return hit.Amount;
                }
            }

            return 0;
        }
    }

    [Fact]
    public void Gale_ThrowsBack()
    {
        var tale = Load(Chapter.TheLamps);
        var foe = tale.Foes.First(foe => foe.Kind == FighterKind.Drifter);
        Clear(tale, foe);
        tale.Hero.Position = new Vector2(0, 40);
        foe.Position = new Vector2(0, 37);

        tale.Step(new Orders(Command: Command.Gale), Player.Elapsed);

        Vector2.Distance(foe.Position, tale.Hero.Position).Should().BeGreaterThan(6);
        foe.State.Should().Be(FighterState.Stunned);
    }

    [Fact]
    public void Ice_KeepsTheHeroGliding()
    {
        Glide(new Vector2(56, 14)).Should().BeGreaterThan(1);
        Glide(new Vector2(0, 44)).Should().BeLessThan(0.05f, "only the ice glides");

        static float Glide(Vector2 place)
        {
            var tale = Load(Chapter.TheLamps);
            Clear(tale, null);
            tale.Hero.Position = place;
            for (var i = 0; i < 60; i++)
            {
                tale.Step(new Orders(new Vector2(0, -1)), Player.Elapsed);
            }

            var before = tale.Hero.Position;
            for (var i = 0; i < 60; i++)
            {
                tale.Step(new Orders(), Player.Elapsed);
            }

            return Vector2.Distance(before, tale.Hero.Position);
        }
    }

    [Theory]
    [InlineData(Chapter.TheLamps)]
    [InlineData(Chapter.TheWarden)]
    [InlineData(Chapter.TheThaw)]
    public void SavedRoad_StartsInTheSnow(Chapter chapter)
    {
        var tale = Load(chapter);

        tale.Land.IsSnowy.Should().BeTrue();
        tale.Shrine.Name.Should().Be("Shrine of the inn");
        tale.IsThere(Landmarks.Get(Landmarks.Wend)).Should().Be(chapter == Chapter.TheThaw);
        tale.Boss.Should().Match<Fighter?>(boss => boss == null == (chapter == Chapter.TheThaw));
    }

    private static void Clear(Tale tale, Fighter? kept)
    {
        foreach (var foe in tale.Foes.Where(foe => foe != kept))
        {
            foe.Health = 0;
        }

        tale.Neve.Position = new Vector2(0, 60);
    }

    private static Tale Load(Chapter chapter, params string[] flags)
    {
        return new Tale(new Random(1), new TaleData
        {
            Chapter = chapter,
            Flags = [Tale.KnowsHild, .. flags],
            Level = 7,
            Stones = Enum.GetValues<StoneKind>().ToDictionary(stone => stone, _ => 0)
        });
    }

    /// <summary>
    /// Leaves the free valley, as a player does after the first tale.
    /// </summary>
    private static Tale Travel(int seed, int level)
    {
        var tale = new Tale(new Random(seed), new TaleData
        {
            Chapter = Chapter.TheEnd,
            Flags = ["Met", "Truth", Tale.SharpSword],
            Level = level,
            Stones = new() { [StoneKind.Ember] = 90, [StoneKind.Frost] = 0, [StoneKind.Dawn] = 0 }
        });
        tale.Hero.Position = Landmarks.Get(Landmarks.Maud).Position + new Vector2(0, 1.5f);
        tale.Step(new Orders(IsUsing: true), Player.Elapsed);
        while (tale.Talk is not null)
        {
            tale.Continue();
        }

        return tale;
    }
}
