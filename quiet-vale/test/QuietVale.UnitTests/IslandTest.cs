using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace QuietVale.UnitTests;

public class IslandTest(ITestOutputHelper output)
{
    private static readonly string[] s_detours =
        [Landmarks.BlanketChest, Landmarks.Ilo, Landmarks.PoolChest, Landmarks.LensChest, Landmarks.Bastian];

    private readonly Island _island = new();

    public static TheoryData<string> Marks => [.. Landmarks.OfIsland.Select(mark => mark.Name)];

    [Theory]
    [MemberData(nameof(Marks))]
    public void Landmark_CanBeReachedFromTheBeach(string name)
    {
        var mark = Landmarks.Get(name);

        // stands in front of the first stone, which is too large to stand in it
        var place = mark.Position + (mark.Kind == LandmarkKind.First ? new Vector2(0, 2.6f) : Vector2.Zero);
        var way = Player.FindPath(_island, _island.Start, place, true);

        way.Should().NotBeNull();
        (way!.Count == 0 ? 0 : Vector2.Distance(way[^1], place)).Should().BeLessThan(mark.Reach + 0.5f, "the last steps are shorter than the cells of the search");
    }

    [Theory]
    [MemberData(nameof(Marks))]
    public void Landmark_StandsClearOfTheScenery(string name)
    {
        var mark = Landmarks.Get(name);

        // leaves out what is itself made of stone, and is used from beside it
        var isStone = mark.Kind is LandmarkKind.Mirror or LandmarkKind.First;
        _island.Props.Where(prop => prop.Solid > 0 && !(isStone && prop.Position == mark.Position)
            && Vector2.Distance(prop.Position, mark.Position) < prop.Solid + 0.8f).Select(prop => prop.Model).Should().BeEmpty();
        _island.IsOpen(mark.Position, true).Should().BeTrue();
    }

    [Fact]
    public void Shrines_StandOnTheBeach_AndBeforeTheBoss_ApartFromTheRest()
    {
        var shrines = Landmarks.OfIsland.Where(mark => mark.Kind == LandmarkKind.Shrine).ToList();

        shrines.Should().HaveCount(2);
        shrines.Should().ContainSingle(shrine => Vector2.Distance(shrine.Position, _island.Square) < 9);
        shrines.Should().ContainSingle(shrine => Vector2.Distance(shrine.Position, _island.Gate) < 14 && shrine.Position.Y > _island.Gate.Y);
        foreach (var shrine in shrines)
        {
            Landmarks.OfIsland.Where(mark => mark != shrine && Vector2.Distance(mark.Position, shrine.Position) < 4).Select(mark => mark.Name).Should().BeEmpty();
        }
    }

    [Fact]
    public void Gate_ClosesTheWayToTheFirstStone()
    {
        Player.FindPath(_island, _island.Start, _island.Arena, false).Should().BeNull();
        Player.FindPath(_island, _island.Start, _island.Arena, true).Should().NotBeNull();
    }

    [Fact]
    public void Path_IsAlwaysFree()
    {
        foreach (var path in _island.Paths)
        {
            for (var i = 1; i < path.Length; i++)
            {
                for (var amount = 0f; amount <= 1; amount += 0.05f)
                {
                    var place = Vector2.Lerp(path[i - 1], path[i], amount);
                    if (Vector2.Distance(place, _island.Square) > 4)
                    {
                        _island.IsFree(place, 0.45f).Should().BeTrue($"nothing stands on the path at {place}");
                    }
                }
            }
        }
    }

    [Fact]
    public void Island_StaysDry_WithTheSeaAround()
    {
        var sea = 0;
        for (var x = -Land.HalfWidth; x < Land.HalfWidth; x += 1.7f)
        {
            for (var y = Land.North; y < Land.South; y += 1.7f)
            {
                var place = new Vector2(x, y);
                if (_island.IsOpen(place, true) && _island.IsOpen(place + new Vector2(0.5f, 0), true))
                {
                    MathF.Abs(_island.GetHeight(place) - _island.GetHeight(place + new Vector2(0.5f, 0))).Should().BeLessThan(0.8f, $"the slope is soft at {place}");
                    _island.GetHeight(place).Should().BeGreaterThan(Land.WaterLevel + 0.3f, $"nobody walks in the sea at {place}");
                }

                sea += _island.GetHeight(place) < Land.WaterLevel ? 1 : 0;
            }
        }

        sea.Should().BeGreaterThan(4000);
    }

    [Theory]
    [InlineData(0.8f, false)]
    [InlineData(0.8f, true)]
    [InlineData(0.4f, true)]
    [InlineData(0.15f, true)]
    public void Island_CanBeFinished(float skill, bool isCurious)
    {
        for (var seed = 1; seed <= 3; seed++)
        {
            var tale = Travel(seed, isCurious ? 16 : 14);
            var player = new Player(tale, new Random(seed), skill);

            var isFinished = player.Play(40, isCurious ? s_detours : null, Chapter.TheLastSong);

            output.WriteLine($"Skill {skill}, curious {isCurious}: {tale.Chapter} in {tale.PlayTime / 60:0.0} minutes, level {tale.Level}, "
                + $"{player.Falls} falls, {player.Wounds} wounds, boss {player.BossTime:0} s and {player.BossWounds} wounds, at {tale.Hero.Position}");
            isFinished.Should().BeTrue();
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Dial_SleepsWhenTheLightReachesTheCrystal(bool isAsTheGoalSays)
    {
        foreach (var dial in Dials.All)
        {
            var tale = Load(Chapter.TheNoon, Tale.KnowsAmma);
            dial.Trace(dial.Turns).IsDone.Should().BeFalse("there is something to do");
            for (var i = 0; i < 40 && !tale.Has(dial.Name); i++)
            {
                tale.Hero.Position = dial.Center;
                var mirror = isAsTheGoalSays
                    ? Landmarks.OfIsland.First(mark => mark.Position == tale.GetGoal().Targets[0])
                    : Landmarks.Get(dial.GetMirror(dial.Trace(tale.GetTurns(dial)).Lit - 1));
                Use(tale, mirror.Name);
            }

            tale.Has(dial.Name).Should().BeTrue();
            tale.SleepingDials.Should().Be(1);
            tale.IsThere(Landmarks.Get(dial.GetMirror(0))).Should().BeFalse("a dial that sleeps is left alone");
        }
    }

    [Fact]
    public void Light_GoesAlongFreeGround()
    {
        foreach (var dial in Dials.All)
        {
            var way = dial.Mirrors.Append(dial.Crystal).ToList();
            foreach (var (from, to) in way.Zip(way.Skip(1)))
            {
                Dial.Ways.Should().Contain(Vector2.Normalize(to - from), "a mirror looks along four ways only");
                MathF.Abs(_island.GetHeight(from) - _island.GetHeight(to)).Should().BeLessThan(0.3f);
            }
        }
    }

    [Fact]
    public void LastDial_OpensTheGate_AndNeveSings()
    {
        var tale = Load(Chapter.TheNoon, Tale.KnowsAmma, Dials.All[0].Name, Dials.All[1].Name);
        tale.Hero.Position = Dials.All[2].Center;
        for (var i = 0; i < 40 && tale.Chapter == Chapter.TheNoon; i++)
        {
            tale.Hero.Position = Dials.All[2].Center;
            Use(tale, Landmarks.OfIsland.First(mark => mark.Position == tale.GetGoal().Targets[0]).Name);
        }

        tale.Chapter.Should().Be(Chapter.TheStair);
        tale.Has(Tale.Duet).Should().BeTrue();
        tale.IsGateOpen.Should().BeFalse();
        Use(tale, "Stair");
        tale.IsGateOpen.Should().BeTrue();
        tale.Chapter.Should().Be(Chapter.TheFirst);
    }

    [Fact]
    public void Marrec_SailsToTheIsland()
    {
        var tale = Travel(1, 14);

        tale.Land.Should().BeOfType<Island>();
        tale.Chapter.Should().Be(Chapter.TheNoon);
        tale.Boss!.Kind.Should().Be(FighterKind.Solenne);
        tale.IsGateOpen.Should().BeFalse();
        tale.IsThere(Landmarks.Get(Dials.All[0].GetMirror(0))).Should().BeFalse("Amma explains the dials first");
    }

    [Fact]
    public void Everybody_ComesToTheFeast_AndCanBeReached()
    {
        var tale = Load(Chapter.TheFeast);
        var people = tale.Land.Marks.Where(mark => mark.Kind == LandmarkKind.Person).ToList();

        people.Should().HaveCount(13);
        tale.Foes.Should().BeEmpty();
        foreach (var person in people)
        {
            Faces.Get(person.Title).Should().NotBeNull();
            Story.GetTalk(person.Name, Chapter.TheFeast, _ => false).Lines
                .Should().NotContain(line => line.Text.Contains("Everybody is waiting"), $"{person.Name} has something to say");
            tale.Land.Props.Where(prop => prop.Solid > 0 && Vector2.Distance(prop.Position, person.Position) < prop.Solid + 0.4f).Select(prop => prop.Model)
                .Should().BeEmpty($"nothing touches {person.Name}");
            var way = Player.FindPath(tale.Land, tale.Land.Start, person.Position, true);
            way.Should().NotBeNull();
            tale.Hero.Position = person.Position + new Vector2(0.7f, 0);
            tale.FindUse().Should().Be(person, "people stand far enough from each other");
        }
    }

    [Fact]
    public void Feast_KeepsTheTreesOfTheVale()
    {
        new Valley(true).Props.Take(new Valley().Props.Count).Should().Equal(new Valley().Props);
    }

    [Fact]
    public void Gifts_ChangeTheFight()
    {
        var tale = Load(Chapter.TheNoon, Tale.Blanket);
        var other = Load(Chapter.TheNoon);
        for (var i = 0; i < 120; i++)
        {
            tale.Step(new Orders(), Player.Elapsed);
            other.Step(new Orders(), Player.Elapsed);
        }

        tale.Breath.Should().BeGreaterThan(other.Breath);
        Load(Chapter.TheNoon, Landmarks.PoolChest).Hero.MaxHealth.Should().Be(other.Hero.MaxHealth + 25);
    }

    private static void Use(Tale tale, string name)
    {
        tale.Hero.Position = Landmarks.Get(name).Position + new Vector2(0, 1.2f);
        tale.Step(new Orders(IsUsing: true), Player.Elapsed);
        while (tale.Talk is not null)
        {
            tale.Continue();
        }

        tale.Step(new Orders(), Player.Elapsed);
    }

    private static Tale Load(Chapter chapter, params string[] flags)
    {
        var tale = new Tale(new Random(1), new TaleData
        {
            Chapter = chapter,
            Flags = [.. flags],
            Level = 14,
            Stones = Enum.GetValues<StoneKind>().ToDictionary(stone => stone, _ => 0)
        });
        foreach (var foe in tale.Foes.Where(foe => !foe.IsBoss))
        {
            foe.Health = 0;
        }

        return tale;
    }

    private static Tale Travel(int seed, int level)
    {
        var tale = new Tale(new Random(seed), new TaleData
        {
            Chapter = Chapter.TheSail,
            Flags = ["Met", "Truth", Tale.SharpSword, Tale.KnowsHild, Tale.KnowsTolla, Tale.KnowsMorwen],
            Level = level,
            Stones = new()
            {
                [StoneKind.Ember] = 220,
                [StoneKind.Frost] = 0,
                [StoneKind.Dawn] = 0,
                [StoneKind.Gale] = 0,
                [StoneKind.Chime] = 0,
                [StoneKind.Tide] = 0
            }
        });
        tale.Hero.Position = tale.GetGoal().Targets[0] + new Vector2(0, 1.5f);
        tale.Step(new Orders(IsUsing: true), Player.Elapsed);
        while (tale.Talk is not null)
        {
            tale.Continue();
        }

        return tale;
    }
}
