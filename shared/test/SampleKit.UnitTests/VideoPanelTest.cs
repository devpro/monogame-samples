using AwesomeAssertions;
using Microsoft.Xna.Framework.Input;
using SampleKit.Drawing;
using Xunit;

namespace SampleKit.UnitTests;

public class VideoPanelTest
{
    private readonly InputReader _input;
    private readonly VideoPanel _panel = new();
    private Keys[] _keys = [];

    public VideoPanelTest()
    {
        _input = new InputReader(new SampleOptions(), () => new KeyboardState(_keys), () => default, () => GamePadState.Default);
    }

    [Fact]
    public void Update_ChangesTheLevel_OnlyWhileThePanelIsOpen()
    {
        Press(Keys.Right, VideoSettings.Beautiful).Should().Be(VideoSettings.Beautiful);

        Press(Keys.F10, VideoSettings.Beautiful);
        _panel.IsOpen.Should().BeTrue();
        Press(Keys.Right, VideoSettings.Beautiful).Should().Be(VideoSettings.Light);
    }

    [Fact]
    public void HoldsGame_InTheStepThatCloses_SoThatEscapeDoesNotCloseTheGameToo()
    {
        Press(Keys.F10, VideoSettings.Beautiful);
        _keys = [Keys.Escape];
        _input.Update(0.02f);
        _panel.Update(_input, VideoSettings.Beautiful);

        _panel.IsOpen.Should().BeFalse();
        _panel.HoldsGame.Should().BeTrue();

        _input.Update(0.02f);
        _panel.Update(_input, VideoSettings.Beautiful);
        _panel.HoldsGame.Should().BeFalse();
    }

    private VideoSettings Press(Keys key, VideoSettings video)
    {
        _keys = [key];
        _input.Update(0.02f);
        video = _panel.Update(_input, video);
        _keys = [];
        _input.Update(0.02f);
        return _panel.Update(_input, video);
    }
}
