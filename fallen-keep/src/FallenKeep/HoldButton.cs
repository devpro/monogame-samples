namespace FallenKeep;

/// <summary>
/// Gives two uses to one button: a short press, and a hold.
/// </summary>
public sealed class HoldButton
{
    private const float TapTime = 0.2f;

    private float _time;
    private bool _wasDown;

    public bool IsHeld { get; private set; }

    /// <summary>
    /// Tells if the button has just come up after a short press.
    /// </summary>
    public bool IsTapped { get; private set; }

    public void Step(float elapsed, bool isDown)
    {
        IsTapped = _wasDown && !isDown && _time < TapTime;
        _time = isDown && _wasDown ? _time + elapsed : 0;
        IsHeld = isDown && _time >= TapTime;
        _wasDown = isDown;
    }
}
