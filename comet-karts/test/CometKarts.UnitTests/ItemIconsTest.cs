using AwesomeAssertions;
using Xunit;

namespace CometKarts.UnitTests;

public class ItemIconsTest
{
    [Fact]
    public void Icons_FillTheirPlace_AndDiffer()
    {
        var icons = Enum.GetValues<Item>().Select(item => ItemIcons.Paint(item, 64)).ToList();

        // looks at the shapes too, because colors alone are hard to tell apart for some players
        icons.Should().OnlyContain(icon => icon.Count(pixel => pixel.A > 100) > 64 * 64 / 5);
        foreach (var (first, second) in icons.SelectMany((icon, i) => icons.Skip(i + 1).Select(other => (icon, other))))
        {
            first.Zip(second).Count(pair => Math.Abs(pair.First.A - pair.Second.A) > 80).Should().BeGreaterThan(64 * 64 / 8);
        }
    }
}
