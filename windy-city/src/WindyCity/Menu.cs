namespace WindyCity;

/// <summary>
/// One line of a menu. It does something when it is chosen, or holds a value that changes to the left and to the right.
/// </summary>
public sealed record MenuItem(string Label, Action? Choose = null, Func<string>? GetValue = null, Action<int>? Change = null);

/// <summary>
/// A list from which one line is chosen.
/// </summary>
public sealed class Menu(string title, params MenuItem[] items)
{
    public string Title => title;

    public IReadOnlyList<MenuItem> Items => items;

    public int Index { get; private set; }

    /// <summary>
    /// Goes back to the first line.
    /// </summary>
    public void Reset()
    {
        Index = 0;
    }

    /// <summary>
    /// Moves up or down, and goes around at both ends.
    /// </summary>
    public void Move(int step)
    {
        Index = (Index + step + items.Length) % items.Length;
    }

    public void Change(int step)
    {
        items[Index].Change?.Invoke(step);
    }

    /// <summary>
    /// Does what the line says. A line with a value goes to its next one, so that one button is enough.
    /// </summary>
    public void Choose()
    {
        if (items[Index].Choose is { } choose)
        {
            choose();
        }
        else
        {
            Change(1);
        }
    }
}
