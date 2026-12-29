using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SampleKit.Drawing;
using Xunit;

namespace SampleKit.UnitTests;

public class VideoPanelTest
{
    private readonly InputReader _input;
    private readonly VideoPanel _panel = new();
    private Keys[] _keys = [];
    private GamePadState _gamePad = GamePadState.Default;

    public VideoPanelTest()
    {
        _input = new InputReader(new SampleOptions(), () => new KeyboardState(_keys), () => default, () => _gamePad);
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

    [Fact]
    public void Update_WorksWithAGamePadOnly_OnceTheGameOpensThePanel()
    {
        _input.Map(Buttons.A, Keys.LeftShift);
        _input.HasStickArrows = true;
        _panel.Open();

        PressPad(new GamePadState(new Vector2(0, -1), Vector2.Zero, 0, 0, []), VideoSettings.Beautiful).Should().Be(VideoSettings.Beautiful);
        PressPad(new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, [Buttons.A]), VideoSettings.Beautiful).Picture.Should().Be(50);
        _panel.IsOpen.Should().BeTrue();

        PressPad(new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, [Buttons.B]), VideoSettings.Beautiful);
        _panel.IsOpen.Should().BeFalse();
    }

    private VideoSettings PressPad(GamePadState pad, VideoSettings video)
    {
        _gamePad = pad;
        _input.Update(0.02f);
        video = _panel.Update(_input, video);
        _gamePad = new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, []);
        _input.Update(0.02f);
        return _panel.Update(_input, video);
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
