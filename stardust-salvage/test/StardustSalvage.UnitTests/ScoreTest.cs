using AwesomeAssertions;
using Xunit;

namespace StardustSalvage.UnitTests;

public class ScoreTest
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(Score.Boss)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(12)]
    public void Voices_LoopTogether_WithoutAJump(int piece)
    {
        var voices = Enum.GetValues<Voice>().Select(voice => Score.Play(piece, voice)).ToList();

        // keeps the voices together, because a fight adds the drums in the middle of a loop
        voices.Select(voice => voice.Length).Distinct().Should().ContainSingle();
        voices.Should().OnlyContain(voice => voice.All(value => MathF.Abs(value) <= 0.81f));
        // starts and ends the soft voices at almost the same level, because a jump is heard as a click
        voices.Take(3).Should().OnlyContain(voice => MathF.Abs(voice.First() - voice.Last()) < 0.12f);
    }
}
