using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace QuietVale.UnitTests;

public class GalleriesTest(ITestOutputHelper output)
{
    private static readonly string[] s_detours =
        [Landmarks.Odo, Landmarks.Sefa, Landmarks.WorkingsChest, Landmarks.Odo, Landmarks.WaterChest, Landmarks.ShaftChest, Landmarks.ChimeStone];

    private readonly Galleries _deep = new();

    public static TheoryData<string> Marks => [.. Landmarks.OfGalleries.Select(mark => mark.Name)];

    [Theory]
    [MemberData(nameof(Marks))]
    public void Landmark_CanBeReachedFromTheCamp(string name)
    {
        var mark = Landmarks.Get(name);

        var way = Player.FindPath(_deep, _deep.Start, mark.Position, true);

        way.Should().NotBeNull();
        (way!.Count == 0 ? 0 : Vector2.Distance(way[^1], mark.Position)).Should().BeLessThan(mark.Reach + 0.5f, "the last steps are shorter than the cells of the search");
    }

    [Fact]
    public void Shrines_StandAtTheCamp_AndBeforeTheBoss_ApartFromTheRest()
    {
        var shrines = Landmarks.OfGalleries.Where(mark => mark.Kind == LandmarkKind.Shrine).ToList();

        shrines.Should().HaveCount(2);
        shrines.Should().ContainSingle(shrine => Vector2.Distance(shrine.Position, _deep.Square) < 9);
        shrines.Should().ContainSingle(shrine => Vector2.Distance(shrine.Position, _deep.Gate) < 13 && shrine.Position.Y > _deep.Gate.Y);
        foreach (var shrine in shrines)
        {
            _deep.Props.Where(prop => Vector2.Distance(prop.Position, shrine.Position) < prop.Solid + 1.7f).Select(prop => prop.Model).Should().BeEmpty();
            Landmarks.OfGalleries.Where(mark => mark != shrine && Vector2.Distance(mark.Position, shrine.Position) < 4).Select(mark => mark.Name).Should().BeEmpty();
        }
    }

    [Fact]
    public void Door_ClosesTheHeart()
    {
        Player.FindPath(_deep, _deep.Start, _deep.Arena, false).Should().BeNull();
        Player.FindPath(_deep, _deep.Start, _deep.Arena, true).Should().NotBeNull();
    }

    [Fact]
    public void Path_IsAlwaysFree()
    {
        foreach (var path in _deep.Paths)
        {
            for (var i = 1; i < path.Length; i++)
            {
                for (var amount = 0f; amount <= 1; amount += 0.05f)
                {
                    var place = Vector2.Lerp(path[i - 1], path[i], amount);
                    if (Vector2.Distance(place, _deep.Square) > 4)
                    {
                        _deep.IsFree(place, 0.45f).Should().BeTrue($"nothing stands on the path at {place}");
                    }
                }
            }
        }
    }

    [Fact]
    public void Ground_IsSoftUnderFoot_WithWallsAround()
    {
        var walls = 0;
        for (var x = -Land.HalfWidth; x < Land.HalfWidth; x += 1.7f)
        {
            for (var y = Land.North; y < Land.South; y += 1.7f)
            {
                var place = new Vector2(x, y);
                if (_deep.IsOpen(place, true) && _deep.IsOpen(place + new Vector2(0.5f, 0), true))
                {
                    MathF.Abs(_deep.GetHeight(place) - _deep.GetHeight(place + new Vector2(0.5f, 0))).Should().BeLessThan(0.8f, $"the slope is soft at {place}");
                    _deep.GetHeight(place).Should().BeGreaterThan(Land.WaterLevel - 0.35f, $"nobody walks under water at {place}");
                }

                walls += _deep.GetHeight(place) > 8 ? 1 : 0;
            }
        }

        walls.Should().BeGreaterThan(4000, "the galleries are cut in the rock");
    }

    [Fact]
    public void SlantedWall_LetsTheHeroSlide()
    {
        var walls = 0;
        for (var x = -Land.HalfWidth; x < Land.HalfWidth; x += 0.7f)
        {
            for (var y = Land.North; y < Land.South; y += 0.7f)
            {
                var place = new Vector2(x, y);
                foreach (var way in new[] { Vector2.UnitX, Vector2.UnitY, -Vector2.UnitX, -Vector2.UnitY })
                {
                    var side = (way + new Vector2(-way.Y, way.X)) * 0.07f;
                    if (_deep.IsFree(place, 0.45f) && !_deep.IsOpen(place + (way * 0.1f), true) && _deep.IsFree(place + side, 0.45f))
                    {
                        walls++;
                        _deep.Move(place, way * 0.1f, 0.45f, true).Should().NotBe(place, $"a wall that leans does not stop the hero at {place}");
                    }
                }
            }
        }

        walls.Should().BeGreaterThan(20);
    }

    [Theory]
    [InlineData(0.8f, false)]
    [InlineData(0.8f, true)]
    [InlineData(0.4f, true)]
    [InlineData(0.15f, true)]
    public void Deep_CanBeFinished(float skill, bool isCurious)
    {
        for (var seed = 1; seed <= 3; seed++)
        {
            var tale = Travel(seed, isCurious ? 11 : 9);
            var player = new Player(tale, new Random(seed), skill);

            var isFinished = player.Play(40, isCurious ? s_detours : null, Chapter.TheChorus);

            output.WriteLine($"Skill {skill}, curious {isCurious}: {tale.Chapter} in {tale.PlayTime / 60:0.0} minutes, level {tale.Level}, "
                + $"{player.Falls} falls, {player.Wounds} wounds, boss {player.BossTime:0} s and {player.BossWounds} wounds, at {tale.Hero.Position}");
            isFinished.Should().BeTrue();
        }
    }

    [Fact]
    public void Wend_SendsThemDown()
    {
        var tale = Travel(1, 9);

        tale.Land.Should().BeOfType<Galleries>();
        tale.Shrine.Name.Should().Be("Shrine of the camp");
        tale.Boss!.Kind.Should().Be(FighterKind.Listener);
        tale.IsGateOpen.Should().BeFalse();
        tale.IsThere(Landmarks.Get(Landmarks.WorkingsBell)).Should().BeFalse("Tolla explains the bells first");
    }

    [Fact]
    public void Bell_PlaysItsTune_ThenWaitsForTheAnswer()
    {
        var tale = Listen();
        var notes = tale.TakeEvents().Where(item => item.Kind == TaleEventKind.Note).Select(item => item.Amount);
        notes.Should().Equal(Tunes.Get(Landmarks.WorkingsBell));

        foreach (var note in Tunes.Get(Landmarks.WorkingsBell))
        {
            tale.Bells.Should().Be(0);
            Play(tale, note);
        }

        tale.Bells.Should().Be(1);
        tale.Bell.Should().BeNull();
        tale.Talk.Should().NotBeNull();
    }

    [Fact]
    public void WrongNote_OnlyPlaysTheTuneAgain()
    {
        var tale = Listen();
        var health = tale.Hero.Health;

        Play(tale, 0);
        Play(tale, 3);

        tale.HasMissed.Should().BeTrue("the colors are shown from now on");
        tale.IsBellPlaying.Should().BeTrue();
        tale.FoundNotes.Should().Be(0);
        tale.Hero.Health.Should().Be(health);
    }

    [Fact]
    public void Tune_IsForgotten_WhenTheHeroLeaves()
    {
        var tale = Listen();
        tale.Hero.Position = new Vector2(0, 40);

        tale.Step(new Orders(), Player.Elapsed);

        tale.Bell.Should().BeNull();
        tale.IsThere(Landmarks.Get(Landmarks.WorkingsBell)).Should().BeTrue();
    }

    [Fact]
    public void LastVerse_GoesDownLikeAStair()
    {
        Tunes.Get(Landmarks.Heart).Select(note => Tunes.Pitches[note]).Should().BeInDescendingOrder();
    }

    [Fact]
    public void Reflections_ProtectTheListener()
    {
        var tale = Load(Chapter.TheListener, "Met", "Truth");
        var boss = tale.Boss!;
        boss.IsAngry = true;
        boss.Health = boss.MaxHealth / 2;
        tale.Hero.Position = boss.Position + new Vector2(0, 11);
        for (var i = 0; i < 1200 && !tale.IsSplit; i++)
        {
            tale.Hero.Health = tale.Hero.MaxHealth;
            tale.Step(new Orders(), Player.Elapsed);
        }

        tale.IsSplit.Should().BeTrue();
        tale.GetGoal().Targets.Should().HaveCount(2);
        foreach (var reflection in tale.Foes.Where(foe => foe.Kind == FighterKind.Reflection).ToList())
        {
            reflection.Health = 1;
            for (var i = 0; i < 600 && reflection.IsAlive; i++)
            {
                tale.Hero.Health = tale.Hero.MaxHealth;
                tale.Hero.Position = reflection.Position + new Vector2(0, 1.5f);
                tale.Hero.Facing = new Vector2(0, -1);
                tale.Step(new Orders(IsAttacking: true), Player.Elapsed);
            }
        }

        tale.IsSplit.Should().BeFalse();
        boss.State.Should().Be(FighterState.Stunned);
    }

    [Fact]
    public void Chime_MakesEachBlowRingTwice()
    {
        Count(false).Should().Be(1);
        Count(true).Should().Be(2);

        static int Count(bool isRinging)
        {
            var tale = Load(Chapter.TheDeep);
            var foe = tale.Foes.First(foe => foe.Kind == FighterKind.Digger);
            foreach (var other in tale.Foes.Where(other => other != foe))
            {
                other.Health = 0;
            }

            tale.Hero.Position = foe.Position + new Vector2(0, 2);
            tale.Neve.Position = new Vector2(0, 60);
            if (isRinging)
            {
                tale.Step(new Orders(Command: Command.Chime), Player.Elapsed);
                tale.Hero.Enter(FighterState.Free);
            }

            tale.TakeEvents();
            for (var i = 0; i < 40; i++)
            {
                tale.Step(new Orders(IsAttacking: true), Player.Elapsed);
                var hits = tale.TakeEvents().Count(item => item.Kind == TaleEventKind.Hit && item.Actor == foe);
                if (hits > 0)
                {
                    return hits;
                }
            }

            return 0;
        }
    }

    private static Tale Listen()
    {
        var tale = Load(Chapter.TheDeep);
        foreach (var foe in tale.Foes)
        {
            foe.Health = 0;
        }

        tale.Hero.Position = Landmarks.Get(Landmarks.WorkingsBell).Position + new Vector2(1.6f, 0);
        tale.Step(new Orders(IsUsing: true), Player.Elapsed);
        for (var i = 0; i < 600 && tale.IsBellPlaying; i++)
        {
            tale.Step(new Orders(), Player.Elapsed);
        }

        return tale;
    }

    private static void Play(Tale tale, int note)
    {
        tale.Hero.Position = Landmarks.Get($"{Landmarks.WorkingsBell} {note}").Position + new Vector2(0, 1.3f);
        tale.Step(new Orders(IsUsing: true), Player.Elapsed);
    }

    private static Tale Load(Chapter chapter, params string[] flags)
    {
        return new Tale(new Random(1), new TaleData
        {
            Chapter = chapter,
            Flags = [Tale.KnowsTolla, .. flags],
            Level = 10,
            Stones = Enum.GetValues<StoneKind>().ToDictionary(stone => stone, _ => 0)
        });
    }

    private static Tale Travel(int seed, int level)
    {
        var tale = new Tale(new Random(seed), new TaleData
        {
            Chapter = Chapter.TheThaw,
            Flags = ["Met", "Truth", Tale.SharpSword, Tale.KnowsHild],
            Level = level,
            Stones = new() { [StoneKind.Ember] = 90, [StoneKind.Frost] = 0, [StoneKind.Dawn] = 0, [StoneKind.Gale] = 0 }
        });
        tale.Hero.Position = Landmarks.Get(Landmarks.Wend).Position + new Vector2(0, 1.5f);
        tale.Step(new Orders(IsUsing: true), Player.Elapsed);
        while (tale.Talk is not null)
        {
            tale.Continue();
        }

        return tale;
    }
}
