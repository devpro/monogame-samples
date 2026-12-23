using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace SampleKit;

public sealed class InputReader(SampleOptions options)
{
    private const float RepeatDelay = 0.25f;
    private const float RepeatInterval = 0.12f;

    private readonly Dictionary<Keys, float> _heldTimes = [];
    private KeyboardState _keyboard;
    private KeyboardState _previousKeyboard;
    private MouseState _mouse;
    private MouseState _previousMouse;
    private float _elapsed;
    private int _frame;

    public Point MousePosition => _mouse.Position;

    public bool IsClicked => _mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;

    public void Update(float elapsed)
    {
        _elapsed = elapsed;
        _previousKeyboard = _keyboard;
        _previousMouse = _mouse;
        if (options.IsScripted)
        {
            _keyboard = ReadScript();
        }
        else
        {
            _keyboard = Keyboard.GetState();
            _mouse = Mouse.GetState();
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
