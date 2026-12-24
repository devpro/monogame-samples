namespace Rogue3D;

public enum MenuPage
{
    None,
    Title,
    Mode,
    Help,
    Pause,
    Dead,
    Won
}

public enum MenuChoice
{
    GoOn,
    NewGame,
    Adventure,
    OneLife,
    StartAgain,
    Help,
    Leave,
    Back,
    Quit
}

/// <summary>
/// A line of a menu, with a sentence that tells what it does.
/// </summary>
public sealed record MenuItem(MenuChoice Choice, string Title, string Hint);

/// <summary>
/// Holds the pages of the menu and the line that is chosen. The game does what the choice says.
/// </summary>
public sealed class RogueMenu
{
    private MenuPage _previous;

    public MenuPage Page { get; private set; } = MenuPage.None;

    public IReadOnlyList<MenuItem> Items { get; private set; } = [];

    public int Index { get; private set; }

    public bool IsOpen => Page != MenuPage.None;

    /// <summary>
    /// Opens a page. The run is the saved game on the title, and the game that just ended on the page of a death.
    /// </summary>
    public void Open(MenuPage page, RunData? run = null)
    {
        (_previous, Page, Index) = (Page, page, 0);
        Items = page switch
        {
            MenuPage.Title when run is not null =>
            [
                new(MenuChoice.GoOn, "Go on", $"Level {run.Depth}, {Place.Get(run.Depth).Name}, {(run.IsFinal ? "one life" : "adventure")}"),
                new(MenuChoice.NewGame, "New game", "It replaces the saved game"),
                new(MenuChoice.Help, "Help", "The keys, and how to fight"),
                new(MenuChoice.Quit, "Quit", "The saved game stays")
            ],
            MenuPage.Title =>
            [
                new(MenuChoice.NewGame, "New game", "Eight places, and an amulet at the end"),
                new(MenuChoice.Help, "Help", "The keys, and how to fight"),
                new(MenuChoice.Quit, "Quit", "See you soon")
            ],
            MenuPage.Mode =>
            [
                new(MenuChoice.Adventure, "Adventure", "A death starts the level again"),
                new(MenuChoice.OneLife, "One life", "A death ends the game"),
                new(MenuChoice.Back, "Back", "To the first page")
            ],
            MenuPage.Pause =>
            [
                new(MenuChoice.GoOn, "Go on", "Back to the fight"),
                new(MenuChoice.Help, "Help", "The keys, and how to fight"),
                new(MenuChoice.Leave, "Save, and back to the menu", "It goes on from the start of the last level")
            ],
            MenuPage.Dead when run is { IsFinal: false } =>
            [
                new(MenuChoice.StartAgain, "Start the level again", $"{Place.Get(run.Depth).Name}, with all the health"),
                new(MenuChoice.Leave, "Back to the menu", "The game stays saved")
            ],
            MenuPage.Dead =>
            [
                new(MenuChoice.OneLife, "New game", "One life again, on new levels"),
                new(MenuChoice.Leave, "Back to the menu", "To choose another way to play")
            ],
            MenuPage.Won => [new(MenuChoice.Leave, "Back to the menu", "The next game has new levels")],
            MenuPage.Help => [new(MenuChoice.Back, "Back", "")],
            _ => []
        };
    }

    public void Close()
    {
        Open(MenuPage.None);
    }

    public void Move(int step)
    {
        if (Items.Count > 0)
        {
            Index = (Index + step + Items.Count) % Items.Count;
        }
    }

    public MenuChoice? Choose()
    {
        return Items.Count > 0 ? Items[Index].Choice : null;
    }

    /// <summary>
    /// Goes to the page before. The game gives the saved run again, because the title shows it.
    /// </summary>
    public void GoBack(RunData? run)
    {
        Open(Page == MenuPage.Help && _previous == MenuPage.Pause ? MenuPage.Pause : Page == MenuPage.Pause ? MenuPage.None : MenuPage.Title, run);
    }
}
