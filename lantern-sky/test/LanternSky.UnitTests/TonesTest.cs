using AwesomeAssertions;
using Xunit;

namespace LanternSky.UnitTests;

public class TonesTest
{
    [Fact]
    public void Breath_IsNeverTooLoud_AndStartsAndEndsSoftly()
    {
        var breath = Tones.Breath(0.2f, 1);

        breath.Max(MathF.Abs).Should().BeInRange(0.1f, 1);
        MathF.Abs(breath[0]).Should().BeLessThan(0.01f);
        MathF.Abs(breath[^1]).Should().BeLessThan(0.01f);
    }

    [Fact]
    public void Wind_HasNoJointAtItsEnd()
    {
        var wind = Tones.Wind(3, 0.03f, 1);

        var largest = Enumerable.Range(1, wind.Length - 1).Max(i => MathF.Abs(wind[i] - wind[i - 1]));
        MathF.Abs(wind[^1] - wind[0]).Should().BeLessThan(largest * 1.5f);
    }

    [Fact]
    public void Bell_StartsAndEndsSoftly()
    {
        var bell = Tones.Bell(440, 1);

        MathF.Abs(bell[0]).Should().BeLessThan(0.01f);
        MathF.Abs(bell[^1]).Should().BeLessThan(0.03f);
    }
}
