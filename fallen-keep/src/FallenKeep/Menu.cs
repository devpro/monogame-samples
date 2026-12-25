namespace FallenKeep;

/// <summary>
/// One choice of a menu.
/// </summary>
/// <param name="Value">What stands at the end of the line, such as a price.</param>
/// <param name="Note">What the choice does, shown while it is the marked one.</param>
/// <param name="IsOpen">Tells if it can be chosen now.</param>
/// <param name="Turn">Goes to the value before or after, for a line that holds one.</param>
public sealed record MenuLine(string Label, Action Choose, string Value = "", string Note = "", bool IsOpen = true, Action<int>? Turn = null);

/// <summary>
/// A short list of choices.
/// </summary>
/// <param name="leave">Goes back to where the menu was opened from.</param>
public sealed class Menu(string title, IReadOnlyList<MenuLine> lines, Action leave, int index = 0)
{
    public string Title { get; } = title;

    public IReadOnlyList<MenuLine> Lines { get; } = lines;

    public int Index { get; private set; } = index;

    public void Move(int step)
    {
        Index = (Index + step + Lines.Count) % Lines.Count;
    }

    /// <summary>
    /// Changes the value of the marked line, and tells if it has one.
    /// </summary>
    public bool Turn(int step)
    {
        var turn = Lines[Index].Turn;
        turn?.Invoke(step);
        return turn is not null;
    }

    /// <summary>
    /// Does what the marked line says, and tells if it can be done.
    /// </summary>
    public bool Choose()
    {
        var line = Lines[Index];
        if (line.IsOpen)
        {
            line.Choose();
        }

        return line.IsOpen;
    }

    public void Leave()
    {
        leave();
    }
}
