using AwesomeAssertions;
using Xunit;

namespace QuietVale.UnitTests;

public class SongTest
{
    public static TheoryData<Voice> Voices => [.. Enum.GetValues<Voice>()];

    [Theory]
    [MemberData(nameof(Voices))]
    public void Voice_LoopsWithoutAClick(Voice voice)
    {
        var sound = Song.Play(voice);

        sound.Should().HaveCount(Song.GetLength(voice));
        sound.Max(MathF.Abs).Should().BeInRange(0.7f, 0.81f);
        var steps = Enumerable.Range(1, sound.Length - 1).Max(i => MathF.Abs(sound[i] - sound[i - 1]));
        MathF.Abs(sound[0] - sound[^1]).Should().BeLessThanOrEqualTo(steps);
        steps.Should().BeLessThan(0.35f, "a jump between two values is heard as a click");
    }

    [Fact]
    public void Harp_StartsOnItsFirstNote()
    {
        var sound = Song.Play(Voice.Harp);

        // compares with the wave of the same note, which is strong only when the tune is right
        Measure(sound, 62).Should().BeGreaterThan(4 * Measure(sound, 61));
        Measure(sound, 62).Should().BeGreaterThan(4 * Measure(sound, 63));
    }

    [Fact]
    public void EachStone_AddsAVoice()
    {
        Count(StoneKind.Ember).Should().Be(1);
        Count(StoneKind.Ember, StoneKind.Frost).Should().Be(2);
        Count(StoneKind.Ember, StoneKind.Frost, StoneKind.Dawn).Should().Be(3);

        static int Count(params StoneKind[] stones)
        {
            var tale = new Tale(new Random(1), new TaleData { Chapter = Chapter.TheSongs, Stones = stones.ToDictionary(stone => stone, _ => 0) });
            return Enum.GetValues<Voice>().Count(voice => ValeSounds.GetVolume(voice, tale, false) > 0);
        }
    }

    [Fact]
    public void EachLamp_AddsToTheMusicOfTheRoad()
    {
        var volumes = Enumerable.Range(0, 5).Select(count =>
        {
            var lamps = Landmarks.OfWhiteRoad.Where(mark => mark.Kind == LandmarkKind.Lamp && mark.Name != Landmarks.HighLamp).Take(count).Select(mark => mark.Name);
            var tale = new Tale(new Random(1), new TaleData { Chapter = Chapter.TheLamps, Flags = [.. lamps], Stones = new() { [StoneKind.Ember] = 0 } });
            return Enum.GetValues<Voice>().Sum(voice => ValeSounds.GetVolume(voice, tale, false));
        }).ToList();

        volumes.Should().BeInAscendingOrder();
        volumes[4].Should().BeGreaterThan(volumes[0] * 2);
    }

    [Fact]
    public void EachVoice_AddsToTheMusicOfTheHarbour()
    {
        var volumes = Enumerable.Range(0, 4).Select(count =>
        {
            var flags = Harbour.Voices.Take(count).SelectMany(voice => new[] { voice.Name, Tale.GetHome(voice) });
            var tale = new Tale(new Random(1), new TaleData { Chapter = Chapter.TheRain, Flags = [.. flags], Stones = new() { [StoneKind.Ember] = 0 } });
            return Enum.GetValues<Voice>().Sum(voice => ValeSounds.GetVolume(voice, tale, false));
        }).ToList();

        volumes.Should().BeInAscendingOrder().And.OnlyHaveUniqueItems();
    }

    [Fact]
    public void EachDial_AddsToTheMusicOfTheIsland()
    {
        var volumes = Enumerable.Range(0, 4).Select(count =>
        {
            var flags = Dials.All.Take(count).Select(dial => dial.Name).Concat(count == 3 ? [Tale.Duet] : []);
            var tale = new Tale(new Random(1), new TaleData { Chapter = Chapter.TheNoon, Flags = [.. flags], Stones = new() { [StoneKind.Ember] = 0 } });
            return Enum.GetValues<Voice>().Sum(voice => ValeSounds.GetVolume(voice, tale, false));
        }).ToList();

        volumes.Should().BeInAscendingOrder().And.OnlyHaveUniqueItems();
    }

    [Fact]
    public void LastSong_EndsOnce_AndBeginsAgain()
    {
        var tale = new Tale(new Random(1), new TaleData { Chapter = Chapter.TheFeast, Stones = new() { [StoneKind.Ember] = 0 } });
        tale.Hero.Position = Landmarks.Get(Landmarks.Maud).Position + new Microsoft.Xna.Framework.Vector2(0, 1.2f);
        tale.Step(new Orders(IsUsing: true), Player.Elapsed);
        tale.Talk!.Lines[Story.SongIsOver].Text.Should().Contain("over");
        for (var i = 0; i < Story.SongIsOver; i++)
        {
            GetVolume().Should().BeGreaterThan(0);
            tale.Continue();
        }

        GetVolume().Should().Be(0);
        tale.Continue();
        GetVolume().Should().BeGreaterThan(0);

        float GetVolume()
        {
            return Enum.GetValues<Voice>().Sum(voice => ValeSounds.GetVolume(voice, tale, false));
        }
    }

    [Fact]
    public void Dark_TakesTheMelodyOfTheWardenAway()
    {
        var tale = new Tale(new Random(1), new TaleData { Chapter = Chapter.TheWarden, Flags = ["Met", "Truth"], Stones = new() { [StoneKind.Ember] = 0 } });
        tale.Hero.Position = tale.Boss!.Position + new Microsoft.Xna.Framework.Vector2(0, 7);
        tale.Boss.IsAngry = true;
        ValeSounds.GetVolume(Voice.Brass, tale, false).Should().BeGreaterThan(0);
        tale.Boss.Health = tale.Boss.MaxHealth / 2;

        for (var i = 0; i < 1200 && !tale.IsDark; i++)
        {
            tale.Hero.Health = tale.Hero.MaxHealth;
            tale.Step(new Orders(), Player.Elapsed);
        }

        ValeSounds.GetVolume(Voice.Brass, tale, false).Should().Be(0);
        ValeSounds.GetVolume(Voice.Gallop, tale, false).Should().BeGreaterThan(0);
        ValeSounds.GetVolume(Voice.Organ, tale, false).Should().Be(0);
    }

    [Fact]
    public void Boss_HasItsOwnMusic()
    {
        var tale = new Tale(new Random(1), new TaleData { Chapter = Chapter.TheChoirmaster, Stones = new() { [StoneKind.Ember] = 0 } });
        GetVoices().Should().NotContain(Voice.Organ);

        tale.Boss!.IsAngry = true;

        GetVoices().Should().BeEquivalentTo([Voice.Organ, Voice.March, Voice.BossDrums]);
        tale.Boss.Health = tale.Boss.MaxHealth / 3;
        GetVoices().Should().Contain(Voice.Chant, "the children sing in the second half");

        IEnumerable<Voice> GetVoices()
        {
            return Enum.GetValues<Voice>().Where(voice => ValeSounds.GetVolume(voice, tale, false) > 0);
        }
    }

    private static double Measure(float[] sound, int note)
    {
        var frequency = 440 * Math.Pow(2, (note - 69) / 12.0);
        var (real, imaginary) = (0.0, 0.0);
        for (var i = 0; i < Song.Rate; i++)
        {
            // fades both ends of the part that is measured, because a hard cut looks like other notes
            var window = 0.5 - (0.5 * Math.Cos(Math.Tau * i / Song.Rate));
            real += window * sound[i] * Math.Cos(Math.Tau * frequency * i / Song.Rate);
            imaginary += window * sound[i] * Math.Sin(Math.Tau * frequency * i / Song.Rate);
        }

        return Math.Sqrt((real * real) + (imaginary * imaginary));
    }
}
