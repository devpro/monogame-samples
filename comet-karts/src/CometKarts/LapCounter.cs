namespace CometKarts;

/// <summary>
/// Counts a lap only when every sector is crossed in order, so that a shortcut or a U-turn on the line gives nothing.
/// </summary>
public sealed class LapCounter
{
    private const int Sectors = 8;

    private int _nextSector = 1;
    private float _fraction;

    public int Laps { get; private set; }

    /// <summary>
    /// Gets the laps driven, with the part of the current one.
    /// </summary>
    public float Progress => Laps + (_nextSector == 1 && _fraction > 0.5f ? _fraction - 1 : _fraction);

    public void Update(float fraction)
    {
        _fraction = fraction;
        if ((int)(fraction * Sectors) != _nextSector)
        {
            return;
        }

        if (_nextSector == 0)
        {
            Laps++;
        }

        _nextSector = (_nextSector + 1) % Sectors;
    }
}
