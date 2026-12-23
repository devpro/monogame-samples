using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Xunit;

namespace SampleKit.UnitTests;

public class InputReaderTest
{
    private const float Elapsed = 1 / 60f;

    private readonly InputReader _input;
    private GamePadState _gamePad;

    public InputReaderTest()
    {
        _input = new InputReader(new SampleOptions(), () => default, () => default, () => _gamePad);
        _input.Map(Buttons.A, Keys.Space);
        _input.Map(Buttons.LeftThumbstickUp, Keys.Up);
    }

    [Fact]
    public void Button_ActsAsItsKey()
    {
        Update(CreateGamePad(Buttons.A));
        _input.IsPressed(Keys.Space).Should().BeTrue();

        Update(CreateGamePad(Buttons.A));
        _input.IsPressed(Keys.Space).Should().BeFalse("the button was already down");
        _input.IsDown(Keys.Space).Should().BeTrue();

        Update(CreateGamePad());
        _input.IsDown(Keys.Space).Should().BeFalse();
    }

    [Fact]
    public void Start_ActsAsEnter_InEveryGame()
    {
        Update(CreateGamePad(Buttons.Start));

        _input.IsPressed(Keys.Enter).Should().BeTrue();
    }

    [Theory]
    [InlineData(0.3f, false)]
    [InlineData(0.8f, true)]
    public void Stick_ActsAsAKey_WhenItIsPushedFar(float push, bool isDown)
    {
        Update(new GamePadState(new Vector2(0, push), Vector2.Zero, 0, 0, []));

        _input.IsDown(Keys.Up).Should().Be(isDown);
        _input.Stick.Y.Should().Be(push);
    }

    [Fact]
    public void Triggers_AreAnalog()
    {
        Update(new GamePadState(Vector2.Zero, Vector2.Zero, 0.25f, 0.75f, []));

        _input.LeftTrigger.Should().Be(0.25f);
        _input.RightTrigger.Should().Be(0.75f);
    }

    [Fact]
    public void GamePad_IsDetected_WhenItIsPluggedInAndOut()
    {
        Update(GamePadState.Default);
        _input.HasGamePad.Should().BeFalse();

        Update(CreateGamePad(Buttons.A));
        _input.HasGamePad.Should().BeTrue();

        Update(GamePadState.Default);
        _input.HasGamePad.Should().BeFalse();
        _input.IsDown(Keys.Space).Should().BeFalse("a button must not stay down when the pad is lost");
    }

    [Fact]
    public void Mouse_TurnsWithoutEnd_WhenItIsHeld()
    {
        var position = new Point(100, 100);
        var input = new InputReader(
            new SampleOptions(), () => default,
            () => new MouseState(position.X, position.Y, 0, default, default, default, default, default),
            () => GamePadState.Default, point => position = point);

        input.Update(Elapsed);
        input.HoldMouse(new Point(640, 360));
        for (var i = 0; i < 50; i++)
        {
            position += new Point(30, -4);
            input.Update(Elapsed);
            input.MouseMove.Should().Be(new Vector2(30, -4));
            input.HoldMouse(new Point(640, 360));
        }

        input.HoldMouse(null);
        position += new Point(30, 0);
        input.Update(Elapsed);
        input.MouseMove.Should().Be(Vector2.Zero, "the mouse is free");
    }

    [Fact]
    public void RightClick_IsReportedOnce_WhileTheButtonStaysDown()
    {
        var button = ButtonState.Released;
        var input = new InputReader(
            new SampleOptions(), () => default,
            () => new MouseState(0, 0, 0, default, default, button, default, default),
            () => GamePadState.Default, _ => { });

        input.Update(Elapsed);
        input.IsRightClicked.Should().BeFalse();

        button = ButtonState.Pressed;
        input.Update(Elapsed);
        input.IsRightClicked.Should().BeTrue();
        input.Update(Elapsed);
        input.IsRightClicked.Should().BeFalse();
        input.IsRightMouseDown.Should().BeTrue();
        input.IsMouseDown.Should().BeFalse();
    }

    private static GamePadState CreateGamePad(params Buttons[] buttons)
    {
        return new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, buttons);
    }

    private void Update(GamePadState gamePad)
    {
        _gamePad = gamePad;
        _input.Update(Elapsed);
    }
}
