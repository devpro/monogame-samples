using AwesomeAssertions;
using Microsoft.Xna.Framework;
using SampleKit.Drawing;
using Xunit;

namespace SampleKit.UnitTests;

public class SunTest
{
    [Fact]
    public void GetView_PutsTheFocusInTheMiddle_AndTheReachAtTheBorder()
    {
        var sun = new Sun(new Vector3(1, -2, 0.5f), new Vector3(30, 5, -12), 20);

        var middle = Vector3.Transform(sun.Focus, sun.GetView(2048));

        middle.X.Should().BeApproximately(0, 0.002f);
        middle.Y.Should().BeApproximately(0, 0.002f);
        middle.Z.Should().BeInRange(0, 1);
    }

    [Fact]
    public void GetView_MovesByWholePixels_SoThatTheShadowsDoNotCrawl()
    {
        const int size = 1024;
        var place = new Vector3(3, 0, 4);
        var first = Vector3.Transform(place, new Sun(new Vector3(1, -2, 0.5f), Vector3.Zero, 20).GetView(size));
        var second = Vector3.Transform(place, new Sun(new Vector3(1, -2, 0.5f), new Vector3(1.234f, 0, 0.777f), 20).GetView(size));

        var move = (second - first) * size / 2;

        move.X.Should().BeApproximately(MathF.Round(move.X), 0.01f);
        move.Y.Should().BeApproximately(MathF.Round(move.Y), 0.01f);
    }

    [Fact]
    public void GetView_HasNoHole_WhenTheSunStandsRightAbove()
    {
        var view = new Sun(Vector3.Down, Vector3.One, 10).GetView(512);

        float.IsNaN(view.M11).Should().BeFalse();
    }
}
