using AwesomeAssertions;
using Xunit;

namespace FallenKeep.UnitTests;

public class HoldButtonTest
{
    private readonly HoldButton _button = new();

    [Fact]
    public void ShortPressIsATapWhenTheButtonComesUp()
    {
        Hold(6).Should().BeFalse();
        _button.IsHeld.Should().BeFalse();

        _button.Step(1 / 60f, false);
        _button.IsTapped.Should().BeTrue();

        _button.Step(1 / 60f, false);
        _button.IsTapped.Should().BeFalse();
    }

    [Fact]
    public void LongPressIsAHoldAndNeverATap()
    {
        Hold(20).Should().BeTrue();

        _button.Step(1 / 60f, false);
        _button.IsTapped.Should().BeFalse();
        _button.IsHeld.Should().BeFalse();
    }

    private bool Hold(int frames)
    {
        for (var i = 0; i < frames; i++)
        {
            _button.Step(1 / 60f, true);
        }

        return _button.IsHeld;
    }
}
