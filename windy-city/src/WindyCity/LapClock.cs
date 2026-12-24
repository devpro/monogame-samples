namespace WindyCity;

/// <summary>
/// Measures the laps. Only a lap that goes all the way around counts, so that going back and forth over the line gives nothing.
/// </summary>
public sealed class LapClock(int lapLength, float start)
{
    private int _laps = (int)MathF.Floor(start / lapLength);

    public float Time { get; private set; }

    public float? Last { get; private set; }

    public float? Best { get; private set; }

    /// <summary>
    /// Gets if the car has passed the line once. The way to the line is not a lap.
    /// </summary>
    public bool IsRunning { get; private set; }

    /// <summary>
    /// Moves the clock, and tells if a lap ends.
    /// </summary>
    /// <param name="progress">The place on the circuit, which goes on after each lap.</param>
    /// <param name="elapsed">The time since the last call.</param>
    public bool Update(float progress, float elapsed)
    {
        Time += IsRunning ? elapsed : 0;
        var laps = (int)MathF.Floor(progress / lapLength);
        if (laps <= _laps)
        {
            return false;
        }

        _laps = laps;
        var isLap = IsRunning;
        if (isLap)
        {
            Last = Time;
            Best = MathF.Min(Best ?? Time, Time);
        }

        (IsRunning, Time) = (true, 0);
        return isLap;
    }

    public static string Format(float? time)
    {
        return time is { } value ? $"{(int)(value / 60)}:{value % 60:00.00}" : "-:--.--";
    }
}
