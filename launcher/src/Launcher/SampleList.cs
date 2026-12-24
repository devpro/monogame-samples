namespace Launcher;

/// <summary>
/// Holds the samples and the one that is chosen.
/// </summary>
public sealed class SampleList(IReadOnlyList<Sample> samples)
{
    public IReadOnlyList<Sample> Samples => samples;

    public int Index { get; private set; }

    public Sample Current => samples[Index];

    public void Move(int step)
    {
        Index = (Index + step + samples.Count) % samples.Count;
    }

    /// <summary>
    /// Chooses the row at a height, counted from the top of the list. Tells if there is one.
    /// </summary>
    public bool Point(float y, float rowHeight)
    {
        var index = (int)MathF.Floor(y / rowHeight);
        if (index < 0 || index >= samples.Count)
        {
            return false;
        }

        Index = index;
        return true;
    }
}
