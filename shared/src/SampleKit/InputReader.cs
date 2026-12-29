using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace SampleKit;

/// <summary>
/// The device that the player holds.
/// </summary>
public enum InputDevice
{
    Keyboard,
    Mouse,
    GamePad
}

/// <summary>
/// Reads the keyboard, the mouse and the first game pad. The buttons of the game pad act as keys, so that a game reads both at once.
/// </summary>
public sealed class InputReader(
    SampleOptions options, Func<KeyboardState> readKeyboard, Func<MouseState> readMouse, Func<GamePadState> readGamePad,
    Action<Point>? moveMouse = null, Action<float, float>? vibrate = null)
{
    private const float RepeatDelay = 0.25f;
    private const float RepeatInterval = 0.12f;

    // is high enough to ignore a stick that is pushed a little to the side
    private const float StickThreshold = 0.5f;

    private static readonly (Buttons Button, Keys Key)[] s_stickArrows =
    [
        (Buttons.LeftThumbstickUp, Keys.Up), (Buttons.LeftThumbstickDown, Keys.Down),
        (Buttons.LeftThumbstickLeft, Keys.Left), (Buttons.LeftThumbstickRight, Keys.Right)
    ];

    private readonly Dictionary<Keys, float> _heldTimes = [];
    private readonly Dictionary<Buttons, Keys> _buttons = new()
    {
        [Buttons.Start] = Keys.Enter,
        [Buttons.Back] = Keys.Escape,
        [Buttons.RightStick] = Keys.F11,
        [Buttons.DPadUp] = Keys.Up,
        [Buttons.DPadDown] = Keys.Down,
        [Buttons.DPadLeft] = Keys.Left,
        [Buttons.DPadRight] = Keys.Right
    };

    private GamePadState _gamePad;
    private GamePadState _previousGamePad;
    private Point? _mouseOrigin;
    private KeyboardState _keyboard;
    private KeyboardState _previousKeyboard;
    private MouseState _mouse;
    private MouseState _previousMouse;
    private InputDevice? _device;
    private Vector2 _vibration;
    private float _vibrationTime;
    private float _elapsed;
    private int _frame;

    public InputReader(SampleOptions options)
        : this(options, KeyPositions.Read, Mouse.GetState, FindGamePad, position => Mouse.SetPosition(position.X, position.Y), VibrateGamePads)
    {
    }

    public bool HasGamePad => _gamePad.IsConnected;

    /// <summary>
    /// Gets or sets if the left stick acts as the arrows too, while a menu is open in a game that steers with the stick.
    /// </summary>
    public bool HasStickArrows { get; set; }

    /// <summary>
    /// Gets the device that was used last, to name its buttons. It is a connected game pad before the first use.
    /// </summary>
    public InputDevice Device => _device is null or InputDevice.GamePad ? HasGamePad ? InputDevice.GamePad : InputDevice.Keyboard : _device.Value;

    /// <summary>
    /// Gets the left stick, from -1 to 1 on each axis. A positive Y is up.
    /// </summary>
    public Vector2 Stick => _gamePad.ThumbSticks.Left;

    /// <summary>
    /// Gets the right stick, from -1 to 1 on each axis. A positive Y is up.
    /// </summary>
    public Vector2 RightStick => _gamePad.ThumbSticks.Right;

    /// <summary>
    /// Gets the move of the mouse in pixels, while it is held at a point.
    /// </summary>
    public Vector2 MouseMove { get; private set; }

    public bool IsMouseDown => _mouse.LeftButton == ButtonState.Pressed;

    public bool IsRightMouseDown => _mouse.RightButton == ButtonState.Pressed;

    /// <summary>
    /// Gets the turn of the wheel since the last step. It is positive away from the user.
    /// </summary>
    public int WheelMove => _mouse.ScrollWheelValue - _previousMouse.ScrollWheelValue;

    public float LeftTrigger => _gamePad.Triggers.Left;

    public float RightTrigger => _gamePad.Triggers.Right;

    public Point MousePosition => _mouse.Position;

    public bool IsClicked => _mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;

    public bool IsRightClicked => _mouse.RightButton == ButtonState.Pressed && _previousMouse.RightButton == ButtonState.Released;

    /// <summary>
    /// Shakes the game pad, until the next call. Stays still while the keyboard is used.
    /// </summary>
    /// <param name="heavy">The strength of the slow motor, from 0 to 1.</param>
    /// <param name="light">The strength of the fast motor, from 0 to 1.</param>
    public void Vibrate(float heavy, float light)
    {
        var strength = !options.IsScripted && HasGamePad && Device != InputDevice.Keyboard ? new Vector2(heavy, light) : Vector2.Zero;
        // speaks to the pad after a change only, because each call is slow, and once a second, because a pad stops by itself or comes back
        if (strength == _vibration && (strength == Vector2.Zero || _vibrationTime < 1))
        {
            return;
        }

        (_vibration, _vibrationTime) = (strength, 0);
        vibrate?.Invoke(strength.X, strength.Y);
    }

    /// <summary>
    /// Makes a button of the game pad act as a key.
    /// </summary>
    public void Map(Buttons button, Keys key)
    {
        _buttons[button] = key;
    }

    /// <summary>
    /// Takes the key of a button away, for a game in which it would be pressed by accident.
    /// </summary>
    public void Unmap(Buttons button)
    {
        _buttons.Remove(button);
    }

    /// <summary>
    /// Makes the left stick act as the arrows, for a game that moves by whole tiles.
    /// </summary>
    public void MapStickToArrows()
    {
        Map(Buttons.LeftThumbstickUp, Keys.Up);
        Map(Buttons.LeftThumbstickDown, Keys.Down);
        Map(Buttons.LeftThumbstickLeft, Keys.Left);
        Map(Buttons.LeftThumbstickRight, Keys.Right);
    }

    /// <summary>
    /// Brings the mouse back to a point after each step, so that it can turn without end. Lets it free without a point.
    /// </summary>
    public void HoldMouse(Point? center)
    {
        if (options.IsScripted || center is not { } point)
        {
            _mouseOrigin = null;
            return;
        }

        moveMouse?.Invoke(point);
        // reads the point again, because a scaled screen can round it and the view would drift
        var position = readMouse().Position;
        var isRounded = Math.Abs(position.X - point.X) <= 2 && Math.Abs(position.Y - point.Y) <= 2;
        _mouseOrigin = isRounded ? position : point;
    }

    public void Update(float elapsed)
    {
        _elapsed = elapsed;
        _vibrationTime += elapsed;
        _previousKeyboard = _keyboard;
        _previousMouse = _mouse;
        if (options.IsScripted)
        {
            _keyboard = ReadScript();
        }
        else
        {
            _previousGamePad = _gamePad;
            _gamePad = readGamePad();
            _keyboard = AddButtons(readKeyboard());
            _mouse = readMouse();
            _device = FindDevice() ?? _device;
            MouseMove = _mouseOrigin is { } origin ? (_mouse.Position - origin).ToVector2() : Vector2.Zero;
        }

        foreach (var key in _heldTimes.Keys.Where(key => !_keyboard.IsKeyDown(key)).ToList())
        {
            _heldTimes.Remove(key);
        }

        foreach (var key in _keyboard.GetPressedKeys())
        {
            _heldTimes[key] = _heldTimes.TryGetValue(key, out var time) ? time + elapsed : 0;
        }

        _frame++;
    }

    public bool IsDown(params ReadOnlySpan<Keys> keys)
    {
        foreach (var key in keys)
        {
            if (_keyboard.IsKeyDown(key))
            {
                return true;
            }
        }

        return false;
    }

    public bool IsPressed(params ReadOnlySpan<Keys> keys)
    {
        foreach (var key in keys)
        {
            if (_keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Tells if a button is pressed, whatever key it acts as. A shared page needs it, because each game gives the buttons other keys.
    /// </summary>
    public bool IsButtonPressed(Buttons button)
    {
        return _gamePad.IsButtonDown(button) && _previousGamePad.IsButtonUp(button);
    }

    /// <summary>
    /// Tells if a key is pressed, then again at a regular pace while it stays down.
    /// </summary>
    public bool IsRepeated(params ReadOnlySpan<Keys> keys)
    {
        foreach (var key in keys)
        {
            if (IsPressed(key))
            {
                return true;
            }

            if (_heldTimes.TryGetValue(key, out var time) && time >= RepeatDelay
                && CountRepeats(time) > CountRepeats(time - _elapsed))
            {
                return true;
            }
        }

        return false;
    }

    private static int CountRepeats(float time)
    {
        return time < RepeatDelay ? 0 : 1 + (int)((time - RepeatDelay) / RepeatInterval);
    }

    /// <summary>
    /// Finds the first game pad that is connected, because one that is plugged in again may get another number.
    /// </summary>
    private static GamePadState FindGamePad()
    {
        for (var i = 0; i < GamePad.MaximumGamePadCount; i++)
        {
            var state = GamePad.GetState(i);
            if (state.IsConnected)
            {
                return state;
            }
        }

        return GamePadState.Default;
    }

    private static void VibrateGamePads(float heavy, float light)
    {
        for (var i = 0; i < GamePad.MaximumGamePadCount; i++)
        {
            if (GamePad.GetState(i).IsConnected)
            {
                GamePad.SetVibration(i, heavy, light);
                return;
            }
        }
    }

    private KeyboardState AddButtons(KeyboardState keyboard)
    {
        if (!_gamePad.IsConnected)
        {
            return keyboard;
        }

        var keys = _buttons.Where(entry => IsButtonDown(entry.Key)).Select(entry => entry.Value);
        return new KeyboardState([.. keyboard.GetPressedKeys(), .. keys, .. HasStickArrows ? GetStickArrows() : []]);
    }

    private IEnumerable<Keys> GetStickArrows()
    {
        return s_stickArrows.Where(entry => IsButtonDown(entry.Button)).Select(entry => entry.Key);
    }

    private InputDevice? FindDevice()
    {
        if (_gamePad.IsConnected && (LeftTrigger > StickThreshold || RightTrigger > StickThreshold || _buttons.Keys.Any(IsButtonDown) || (HasStickArrows && GetStickArrows().Any())))
        {
            return InputDevice.GamePad;
        }

        // ignores the first position of the mouse, which is not a move
        var isMouseUsed = _frame > 0 && (_mouse.Position != _previousMouse.Position || IsMouseDown || IsRightMouseDown);
        return _keyboard.GetPressedKeyCount() > 0 ? InputDevice.Keyboard : isMouseUsed ? InputDevice.Mouse : null;
    }

    private bool IsButtonDown(Buttons button)
    {
        return button switch
        {
            Buttons.LeftThumbstickUp => Stick.Y > StickThreshold,
            Buttons.LeftThumbstickDown => Stick.Y < -StickThreshold,
            Buttons.LeftThumbstickLeft => Stick.X < -StickThreshold,
            Buttons.LeftThumbstickRight => Stick.X > StickThreshold,
            _ => _gamePad.IsButtonDown(button)
        };
    }

    private KeyboardState ReadScript()
    {
        var keys = new List<Keys>(options.Hold);
        // releases on odd frames, so that the same key can be pressed twice in a row
        if (_frame % 2 == 0 && _frame / 2 < options.Press.Count)
        {
            keys.Add(options.Press[_frame / 2]);
        }

        return new KeyboardState(keys.ToArray());
    }
}
