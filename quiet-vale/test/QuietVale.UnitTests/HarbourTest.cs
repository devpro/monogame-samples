using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace QuietVale.UnitTests;

public class HarbourTest(ITestOutputHelper output)
{
    private static readonly string[] s_detours =
        [Landmarks.MarketChest, Landmarks.RopeChest, Landmarks.WreckChest, Landmarks.TideStone];

    private readonly Harbour _harbour = new();

    public static TheoryData<string> Marks => [.. Landmarks.OfHarbour.Select(mark => mark.Name)];

    [Theory]
    [MemberData(nameof(Marks))]
    public void Landmark_CanBeReachedFromTheTown(string name)
    {
        var mark = Landmarks.Get(name);

        var way = Player.FindPath(_harbour, _harbour.Start, mark.Position, true);

        way.Should().NotBeNull();
        (way!.Count == 0 ? 0 : Vector2.Distance(way[^1], mark.Position)).Should().BeLessThan(mark.Reach + 0.5f, "the last steps are shorter than the cells of the search");
    }

    [Theory]
    [MemberData(nameof(Marks))]
    public void Landmark_StandsClearOfTheScenery(string name)
    {
        var mark = Landmarks.Get(name);

        _harbour.Props.Where(prop => prop.Solid > 0 && Vector2.Distance(prop.Position, mark.Position) < prop.Solid + 0.8f).Select(prop => prop.Model).Should().BeEmpty();
        _harbour.IsOpen(mark.Position, true).Should().BeTrue();
    }

    [Fact]
    public void Shrines_StandInTheTown_AndBeforeTheBoss_ApartFromTheRest()
    {
        var shrines = Landmarks.OfHarbour.Where(mark => mark.Kind == LandmarkKind.Shrine).ToList();

        shrines.Should().HaveCount(2);
        shrines.Should().ContainSingle(shrine => Vector2.Distance(shrine.Position, _harbour.Square) < 9);
        shrines.Should().ContainSingle(shrine => Vector2.Distance(shrine.Position, _harbour.Gate) < 14 && shrine.Position.Y > _harbour.Gate.Y);
        foreach (var shrine in shrines)
        {
            Landmarks.OfHarbour.Where(mark => mark != shrine && Vector2.Distance(mark.Position, shrine.Position) < 4).Select(mark => mark.Name).Should().BeEmpty();
        }
    }

    [Fact]
    public void SeaGate_ClosesTheBreakwater()
    {
        Player.FindPath(_harbour, _harbour.Start, _harbour.Arena, false).Should().BeNull();
        Player.FindPath(_harbour, _harbour.Start, _harbour.Arena, true).Should().NotBeNull();
    }

    [Fact]
    public void Path_IsAlwaysFree()
    {
        foreach (var path in _harbour.Paths)
        {
            for (var i = 1; i < path.Length; i++)
            {
                for (var amount = 0f; amount <= 1; amount += 0.05f)
                {
                    var place = Vector2.Lerp(path[i - 1], path[i], amount);
                    if (Vector2.Distance(place, _harbour.Square) > 4)
                    {
                        _harbour.IsFree(place, 0.45f).Should().BeTrue($"nothing stands on the path at {place}");
                    }
                }
            }
        }
    }

    [Fact]
    public void Quays_StayDry_WithTheSeaAround()
    {
        var sea = 0;
        for (var x = -Land.HalfWidth; x < Land.HalfWidth; x += 1.7f)
        {
            for (var y = Land.North; y < Land.South; y += 1.7f)
            {
                var place = new Vector2(x, y);
                if (_harbour.IsOpen(place, true) && _harbour.IsOpen(place + new Vector2(0.5f, 0), true))
                {
                    MathF.Abs(_harbour.GetHeight(place) - _harbour.GetHeight(place + new Vector2(0.5f, 0))).Should().BeLessThan(0.8f, $"the slope is soft at {place}");
                    _harbour.GetHeight(place).Should().BeGreaterThan(Land.WaterLevel + 0.3f, $"nobody walks in the sea at {place}");
                }

                sea += _harbour.GetHeight(place) < Land.WaterLevel ? 1 : 0;
            }
        }

        sea.Should().BeGreaterThan(4000);
    }

    [Theory]
    [InlineData(0.8f, false)]
    [InlineData(0.8f, true)]
    [InlineData(0.4f, true)]
    [InlineData(0.15f, true)]
    public void Harbour_CanBeFinished(float skill, bool isCurious)
    {
        for (var seed = 1; seed <= 3; seed++)
        {
            var tale = Travel(seed, isCurious ? 14 : 12);
            var player = new Player(tale, new Random(seed), skill);

            var isFinished = player.Play(40, isCurious ? s_detours : null, Chapter.TheSail);

            output.WriteLine($"Skill {skill}, curious {isCurious}: {tale.Chapter} in {tale.PlayTime / 60:0.0} minutes, level {tale.Level}, "
                + $"{player.Falls} falls, {player.Wounds} wounds, boss {player.BossTime:0} s and {player.BossWounds} wounds, at {tale.Hero.Position}");
            isFinished.Should().BeTrue();
        }
    }

    [Fact]
    public void Tolla_SendsThemToTheHarbour()
    {
        var tale = Travel(1, 12);

        tale.Land.Should().BeOfType<Harbour>();
        tale.Chapter.Should().Be(Chapter.TheRain);
        tale.Shrine.Name.Should().Be("Shrine of the quay");
        tale.Boss!.Kind.Should().Be(FighterKind.Captain);
        tale.IsGateOpen.Should().BeFalse();
        tale.IsThere(Landmarks.Get("Voice of the beach")).Should().BeFalse("Morwen explains the voices first");
    }

    [Fact]
    public void Voice_GoesHomeToItsOwnLanternOnly()
    {
        var tale = Load(Chapter.TheRain);
        var voice = Harbour.Voices[0];
        Use(tale, voice.Name);
        tale.Carried.Should().Be(voice);
        tale.GetGoal().Text.Should().Contain(voice.ColorName);

        Use(tale, Harbour.Voices[1].Owner);
        tale.Carried.Should().Be(voice, "a wrong lantern changes nothing");
        tale.Voices.Should().Be(0);

        Use(tale, voice.Owner);
        tale.Carried.Should().BeNull();
        tale.Voices.Should().Be(1);
        tale.Chapter.Should().Be(Chapter.TheRain);
    }

    [Fact]
    public void SecondVoice_WaitsUntilTheFirstIsHome()
    {
        var tale = Load(Chapter.TheRain);
        Use(tale, Harbour.Voices[0].Name);

        Use(tale, Harbour.Voices[1].Name);

        tale.Carried.Should().Be(Harbour.Voices[0]);
        tale.Has(Harbour.Voices[1].Name).Should().BeFalse();
    }

    [Fact]
    public void Voice_IsStillThere_WhenTheTaleIsReadAgain()
    {
        var tale = Load(Chapter.TheRain);
        Use(tale, Harbour.Voices[2].Name);

        var again = new Tale(new Random(1), tale.GetData());

        again.Carried.Should().Be(Harbour.Voices[2]);
    }

    [Fact]
    public void LastVoice_OpensTheWayToTheGate()
    {
        var tale = Load(Chapter.TheRain);
        foreach (var voice in Harbour.Voices)
        {
            Use(tale, voice.Name);
            Use(tale, voice.Owner);
        }

        tale.Chapter.Should().Be(Chapter.TheChain);
        Use(tale, "Sea gate");
        tale.IsGateOpen.Should().BeTrue();
        tale.Chapter.Should().Be(Chapter.TheCaptain);
    }

    [Fact]
    public void Rain_StopsWithTheWordsThatSaySo()
    {
        Story.LowerTheChain.Lines[Story.RainStops].Text.Should().Contain("stops");
        var tale = Load(Chapter.TheTide);
        tale.IsThere(Landmarks.Get("Wheel")).Should().BeTrue();
        tale.Hero.Position = Landmarks.Get("Wheel").Position + new Vector2(0, 1.6f);
        tale.Step(new Orders(IsUsing: true), Player.Elapsed);

        ValeSounds.GetVolume(Voice.Rain, tale, false).Should().BeGreaterThan(0);
        for (var i = 0; i < Story.RainStops; i++)
        {
            tale.Continue();
        }

        ValeSounds.GetVolume(Voice.Rain, tale, false).Should().Be(0);
    }

    [Fact]
    public void Tide_PullsTheEnemiesNear()
    {
        var tale = Load(Chapter.TheRain, false);
        var foe = tale.Foes.First(other => other.Kind == FighterKind.Hauler);
        tale.Hero.Position = foe.Position + new Vector2(0, 6);
        tale.Neve.Position = new Vector2(0, 60);

        tale.Step(new Orders(Command: Command.Tide), Player.Elapsed);

        Vector2.Distance(foe.Position, tale.Hero.Position).Should().BeLessThan(2.6f);
        foe.State.Should().Be(FighterState.Stunned);
    }

    [Fact]
    public void Orders_GiveEachStoneItsOwnSpell()
    {
        foreach (var stone in Enum.GetValues<StoneKind>())
        {
            ((Command)stone).ToString().Should().Be(stone.ToString());
        }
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

    private static Tale Load(Chapter chapter, bool isAlone = true)
    {
        var tale = new Tale(new Random(1), new TaleData
        {
            Chapter = chapter,
            Flags = [Tale.KnowsMorwen],
            Level = 12,
            Stones = Enum.GetValues<StoneKind>().ToDictionary(stone => stone, _ => 0)
        });
        foreach (var foe in tale.Foes.Where(foe => isAlone && !foe.IsBoss))
        {
            foe.Health = 0;
        }

        return tale;
    }

    private static Tale Travel(int seed, int level)
    {
        var tale = new Tale(new Random(seed), new TaleData
        {
            Chapter = Chapter.TheChorus,
            Flags = ["Met", "Truth", Tale.SharpSword, Tale.KnowsHild, Tale.KnowsTolla],
            Level = level,
            Stones = new() { [StoneKind.Ember] = 220, [StoneKind.Frost] = 0, [StoneKind.Dawn] = 0, [StoneKind.Gale] = 0, [StoneKind.Chime] = 0 }
        });
        tale.Hero.Position = Landmarks.Get(Landmarks.Tolla).Position + new Vector2(0, 1.5f);
        tale.Step(new Orders(IsUsing: true), Player.Elapsed);
        while (tale.Talk is not null)
        {
            tale.Continue();
        }

        return tale;
    }
}
