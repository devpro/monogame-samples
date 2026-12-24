using AwesomeAssertions;
using Xunit;

namespace WindyCity.UnitTests;

public class MenuTest
{
    [Fact]
    public void Move_GoesAroundAtBothEnds()
    {
        var menu = new Menu("", new MenuItem("a"), new MenuItem("b"), new MenuItem("c"));
        menu.Move(-1);
        menu.Index.Should().Be(2);
        menu.Move(1);
        menu.Index.Should().Be(0);
    }

    [Fact]
    public void Choose_DoesTheLine_OrTakesTheNextValue()
    {
        var (started, value) = (false, 0);
        var menu = new Menu("", new MenuItem("start", () => started = true), new MenuItem("car", GetValue: () => $"{value}", Change: step => value += step));
        menu.Choose();
        started.Should().BeTrue();
        menu.Move(1);
        menu.Choose();
        menu.Change(-1);
        menu.Change(-1);
        value.Should().Be(-1);
    }
}
