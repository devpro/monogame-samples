using AwesomeAssertions;
using Xunit;

namespace Launcher.UnitTests;

public class SampleListTest
{
    private readonly SampleList _list = new(Sample.All);

    [Fact]
    public void Move_GoesAroundTheList()
    {
        _list.Move(-1);
        _list.Current.Should().Be(Sample.All[^1]);

        _list.Move(1);
        _list.Index.Should().Be(0);
    }

    [Theory]
    [InlineData(-1, false, 0)]
    [InlineData(39, true, 0)]
    [InlineData(40, true, 1)]
    [InlineData(100000, false, 0)]
    public void Point_ChoosesTheRowUnderTheMouse(float y, bool isFound, int expected)
    {
        _list.Point(y, 40).Should().Be(isFound);
        _list.Index.Should().Be(expected);
    }
}
