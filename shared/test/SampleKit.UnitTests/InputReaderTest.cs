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
    public void Device_FollowsTheHandsOfThePlayer()
    {
        var (keys, position, pad) = (new KeyboardState(), new Point(5, 5), CreateGamePad());
        var input = new InputReader(new SampleOptions(), () => keys,
            () => new MouseState(position.X, position.Y, 0, default, default, default, default, default), () => pad);
        input.Update(Elapsed);
        input.Device.Should().Be(InputDevice.GamePad, "a connected game pad is the first guess");

        position = new Point(9, 5);
        input.Update(Elapsed);
        input.Device.Should().Be(InputDevice.Mouse);
        input.Update(Elapsed);
        input.Device.Should().Be(InputDevice.Mouse, "nothing else was used since");

        keys = new KeyboardState(Keys.Space);
        input.Update(Elapsed);
        input.Device.Should().Be(InputDevice.Keyboard);

        (keys, pad) = (default, CreateGamePad(Buttons.B));
        input.Update(Elapsed);
        input.Device.Should().Be(InputDevice.Keyboard, "the game has no use for this button");
        pad = CreateGamePad(Buttons.Start);
        input.Update(Elapsed);
        input.Device.Should().Be(InputDevice.GamePad);
        pad = GamePadState.Default;
        input.Update(Elapsed);
        input.Device.Should().Be(InputDevice.Keyboard, "the game pad is gone");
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

    [Fact]
    public void RightStick_SwitchesToFullScreen_UnlessTheGameTakesItAway()
    {
        Update(CreateGamePad(Buttons.RightStick));
        _input.IsPressed(Keys.F11).Should().BeTrue();

        _input.Unmap(Buttons.RightStick);
        Update(CreateGamePad(Buttons.RightStick));
        _input.IsDown(Keys.F11).Should().BeFalse();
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

    [Fact]
    public void Vibrate_ShakesTheGamePad_OnlyWhileItIsUsed()
    {
        var pad = GamePadState.Default;
        var calls = new List<(float, float)>();
        var input = new InputReader(new SampleOptions(), () => default, () => default, () => pad, null, (heavy, light) => calls.Add((heavy, light)));
        input.Update(Elapsed);
        input.Vibrate(0.5f, 0.2f);
        calls.Should().BeEmpty("no pad is connected");

        pad = CreateGamePad(Buttons.A);
        input.Update(Elapsed);
        input.Vibrate(0.5f, 0.2f);
        input.Vibrate(0.5f, 0.2f);
        input.Vibrate(0, 0);
        calls.Should().Equal((0.5f, 0.2f), (0, 0));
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
