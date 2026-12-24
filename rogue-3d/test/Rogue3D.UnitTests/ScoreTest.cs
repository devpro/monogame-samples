using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace Rogue3D.UnitTests;

public class ScoreTest
{
    public static TheoryData<int> Pieces => [.. Enumerable.Range(0, Score.Count)];

    public static TheoryData<string> Noises => ["wind", "drops", "fire"];

    [Theory]
    [MemberData(nameof(Pieces))]
    public void Voices_LoopTogether_WithoutAClick(int piece)
    {
        var voices = Enum.GetValues<Voice>().Select(voice => Score.Play(piece, voice)).ToList();

        // keeps the voices together, because a fight adds the drums in the middle of a loop
        voices.Select(voice => voice.Length).Distinct().Should().ContainSingle();
        voices.Should().OnlyContain(voice => IsSmoothLoop(voice));
    }

    [Theory]
    [MemberData(nameof(Noises))]
    public void Noise_LoopsWithoutAClick(string name)
    {
        var sound = name switch { "wind" => Score.PlayWind(), "drops" => Score.PlayDrops(), _ => Score.PlayFire() };

        IsSmoothLoop(sound).Should().BeTrue();
    }

    [Fact]
    public void EachLevel_HasItsOwnPiece_AndTheKingToo()
    {
        var levels = Enumerable.Range(1, Place.Count).ToList();

        levels.Select(depth => Score.GetPiece(depth, false)).Append(Score.Boss).Append(Score.King)
            .Should().OnlyHaveUniqueItems().And.HaveCount(Score.Count);
        levels.Where(depth => Place.Get(depth).Boss is not null).Select(depth => Score.GetPiece(depth, true))
            .Should().Equal(Score.Boss, Score.Boss, Score.Boss, Score.King);
    }

    [Fact]
    public void Fight_AddsTheDrums()
    {
        RogueMusic.GetVolume(Voice.Drums, 0).Should().Be(0);
        RogueMusic.GetVolume(Voice.Drums, 1).Should().BeGreaterThan(0);
        RogueMusic.GetVolume(Voice.Melody, 1).Should().BeLessThan(RogueMusic.GetVolume(Voice.Melody, 0));
    }

    [Fact]
    public void Sound_ComesFromItsSide_AndIsSofterFarAway()
    {
        var ear = new Vector2(10, 10);

        RogueSounds.GetPan(new Vector2(7, 10), ear).Should().BeNegative();
        RogueSounds.GetPan(new Vector2(13, 10), ear).Should().BePositive();
        RogueSounds.GetPan(new Vector2(90, 10), ear).Should().BeLessThan(1);
        RogueSounds.GetNearness(ear, ear).Should().Be(1);
        RogueSounds.GetNearness(new Vector2(16, 10), ear).Should().BeLessThan(RogueSounds.GetNearness(new Vector2(12, 10), ear));
    }

    /// <summary>
    /// Tells if the step from the end to the start is no larger than the ones inside, because a larger one is heard as a click.
    /// </summary>
    private static bool IsSmoothLoop(float[] sound)
    {
        var step = Enumerable.Range(1, sound.Length - 1).Max(i => MathF.Abs(sound[i] - sound[i - 1]));
        return sound.Max(MathF.Abs) is > 0.7f and < 0.81f && step < 0.5f && MathF.Abs(sound[0] - sound[^1]) <= step;
    }
}
