namespace Rogue3D;

/// <summary>
/// Decides when a held key gives the next step, so that a step starts just when the previous one ends.
/// </summary>
public sealed class StepPace
{
    public const float StepTime = 1 / 6f;
    public const float AttackTime = 0.4f;

    // accepts a small rounding error, which would add a frame without movement
    private const float Tolerance = 0.001f;

    private float _delay;

    public bool IsReady(bool isPressed, bool isHeld, float elapsed)
    {
        _delay -= elapsed;
        return isPressed || (isHeld && _delay <= Tolerance);
    }

    public void Start(bool isAttack)
    {
        _delay = isAttack ? AttackTime : StepTime;
    }
}
