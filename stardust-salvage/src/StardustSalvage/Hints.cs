namespace StardustSalvage;

/// <summary>
/// Decides when the advice about a button is on the screen: for a short time, again much later, and never once the player has done it.
/// </summary>
public sealed class Hints
{
    public const float ShowTime = 9;
    public const float Pause = 40;

    private readonly Dictionary<string, float> _times = [];
    private readonly HashSet<string> _learned = [];

    public bool IsShown(string move)
    {
        return !_learned.Contains(move) && _times.GetValueOrDefault(move) % (ShowTime + Pause) < ShowTime;
    }

    /// <summary>
    /// Counts the time in which the goal asks for a move.
    /// </summary>
    public void Update(string move, float elapsed)
    {
        _times[move] = _times.GetValueOrDefault(move) + elapsed;
    }

    public void Learn(string move)
    {
        _learned.Add(move);
    }
}
