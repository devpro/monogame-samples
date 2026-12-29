namespace LanternSky;

public enum Mood
{
    Calm,
    Fight,
    Boss
}

/// <summary>
/// Chooses the music for what happens. It waits a little before each change, so that a short meeting does not turn the music on and off.
/// </summary>
public sealed class MoodWatch
{
    private const float RiseTime = 0.8f;
    private const float CalmTime = 6;

    private float _time;

    public Mood Mood { get; private set; }

    public void Step(bool isInFight, bool isBossNear, float elapsed)
    {
        var wished = isBossNear ? Mood.Boss : isInFight ? Mood.Fight : Mood.Calm;
        _time = wished == Mood ? 0 : _time + elapsed;
        if (_time > (wished > Mood ? RiseTime : CalmTime))
        {
            (Mood, _time) = (wished, 0);
        }
    }

    public void Reset()
    {
        (Mood, _time) = (Mood.Calm, 0);
    }
}
