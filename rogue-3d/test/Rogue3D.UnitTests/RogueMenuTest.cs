using AwesomeAssertions;
using Xunit;

namespace Rogue3D.UnitTests;

public class RogueMenuTest
{
    private static readonly RunData s_run = new() { Depth = 4 };

    private readonly RogueMenu _menu = new();

    [Fact]
    public void Title_OffersTheSavedGameFirst()
    {
        _menu.Open(MenuPage.Title);
        _menu.Choose().Should().Be(MenuChoice.NewGame);

        _menu.Open(MenuPage.Title, s_run);

        _menu.Choose().Should().Be(MenuChoice.GoOn);
        _menu.Items[0].Hint.Should().Contain("The Old Graveyard");
    }

    [Fact]
    public void Move_GoesAroundTheList()
    {
        _menu.Open(MenuPage.Title);

        _menu.Move(-1);
        _menu.Choose().Should().Be(MenuChoice.Quit);
        _menu.Move(1);
        _menu.Index.Should().Be(0);
    }

    [Theory]
    [InlineData(false, MenuChoice.StartAgain)]
    [InlineData(true, MenuChoice.OneLife)]
    public void Dead_OffersTheLevelAgain_OnlyInAnAdventure(bool isFinal, MenuChoice expected)
    {
        _menu.Open(MenuPage.Dead, s_run with { IsFinal = isFinal });

        _menu.Choose().Should().Be(expected);
        _menu.Items.Any(item => item.Choice == MenuChoice.StartAgain).Should().Be(!isFinal);
    }

    [Fact]
    public void Back_LeadsFromTheHelpToThePause_ThenToTheGame()
    {
        _menu.Open(MenuPage.Pause);
        _menu.Open(MenuPage.Help);

        _menu.GoBack(s_run);
        _menu.Page.Should().Be(MenuPage.Pause);
        _menu.GoBack(s_run);
        _menu.IsOpen.Should().BeFalse();
    }
}
