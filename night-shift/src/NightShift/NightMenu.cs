namespace NightShift;

/// <summary>
/// A line of a menu. The value is written on its right, and a line that moves has a left and a right.
/// The last action runs while the line is chosen, to show a car or a part before it is bought.
/// </summary>
public sealed record MenuItem(string Title, string Hint, Action Choose, string Value = "", Action<int>? Move = null, bool IsOpen = true, Action? Show = null);

/// <summary>
/// Holds one page of a menu and the line that is chosen.
/// </summary>
public sealed class NightMenu
{
    public string Title { get; private set; } = "";

    public IReadOnlyList<MenuItem> Items { get; private set; } = [];

    public int Index { get; private set; }

    public Action? Back { get; private set; }

    /// <summary>
    /// Opens a page. The same page opened again keeps its line, because a choice often only changes a value.
    /// </summary>
    public void Open(string title, IReadOnlyList<MenuItem> items, Action? back, int first = 0)
    {
        Index = Math.Clamp(title == Title ? Index : first, 0, Math.Max(0, items.Count - 1));
        (Title, Items, Back) = (title, items, back);
    }

    public void Move(int step)
    {
        if (Items.Count > 0)
        {
            Index = (Index + step + Items.Count) % Items.Count;
        }
    }

    public void Choose()
    {
        if (Items.Count > 0 && Items[Index].IsOpen)
        {
            Items[Index].Choose();
        }
    }

    public void Turn(int step)
    {
        if (Items.Count > 0 && Items[Index].IsOpen)
        {
            Items[Index].Move?.Invoke(step);
        }
    }
}
