using AwesomeAssertions;
using Microsoft.Xna.Framework.Input;
using Xunit;

namespace SampleKit.UnitTests;

public class KeyPositionsTest
{
    [Fact]
    public void Translate_ReadsAnAzertyKeyboard_ByPosition()
    {
        // presses the keys that are marked Z, Q and 1, at the places of W, A and 1 on a US keyboard
        var typed = new KeyboardState(Keys.Z, Keys.Q, Keys.Space);
        int[] scancodes = [26, 4, 30];

        var keyboard = KeyPositions.Translate(typed, scancodes.Contains);

        keyboard.GetPressedKeys().Should().BeEquivalentTo([Keys.W, Keys.A, Keys.D1, Keys.Space]);
    }

    [Theory]
    [InlineData(29, Keys.Z)]
    [InlineData(38, Keys.D9)]
    [InlineData(39, Keys.D0)]
    public void Translate_FollowsTheNumbersOfSdl(int scancode, Keys expected)
    {
        KeyPositions.Translate(default, code => code == scancode).GetPressedKeys().Should().Equal(expected);
    }
}
