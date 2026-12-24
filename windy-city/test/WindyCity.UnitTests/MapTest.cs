using AwesomeAssertions;
using Microsoft.Xna.Framework;
using Xunit;

namespace WindyCity.UnitTests;

public sealed class MapTest
{
    private static readonly Vector2 s_screen = new(1280, 600);

    [Fact]
    public void Cursor_FindsThePlaceUnderASpot_InEveryView()
    {
        var cursor = new MapCursor(new(-1000, -500), new(2000, 1000));
        cursor.Open(new(300, 200), s_screen);
        for (var i = 0; i < 3; i++)
        {
            Vector2.Distance(cursor.GetPlace(cursor.GetSpot(new(300, 200), s_screen), s_screen), new(300, 200)).Should().BeLessThan(0.01f);
            cursor.Zoom(1, s_screen);
        }
    }

    [Fact]
    public void Cursor_ShowsTheWholeCityFirst_AndStaysInIt()
    {
        var cursor = new MapCursor(new(-1000, -500), new(2000, 1000));
        cursor.Open(new(1900, 900), s_screen);
        cursor.GetSpot(new(-1000, -500), s_screen).Y.Should().BeApproximately(0, 0.01f);
        cursor.GetSpot(new(2000, 1000), s_screen).Y.Should().BeApproximately(600, 0.01f);

        cursor.Zoom(1, s_screen);
        cursor.GetSpot(new(2000, 1000), s_screen).X.Should().BeApproximately(1280, 0.01f, "no empty border is shown");
        for (var i = 0; i < 300; i++)
        {
            cursor.Move(Vector2.One, s_screen, 1 / 60f);
        }

        cursor.Place.Should().Be(new Vector2(2000, 1000));
    }

    [Fact]
    public void Paint_KeepsAnIslandInTheWater()
    {
        var map = new CityMap([], [new Street("Bridge", 10, true, [new(0, 100), new(100, 100)])], [], [CreateSquare(20, 180), CreateSquare(120, 170)], []);
        var pixels = MapPainter.Paint(map, Vector2.Zero, 1, 200, 200);
        var (land, water, island, street) = (Get(5, 5), Get(30, 30), Get(150, 150), Get(50, 100));
        island.Should().Be(land);
        water.Should().NotBe(land);
        street.Should().NotBe(water).And.NotBe(land);

        Color Get(int x, int y)
        {
            return pixels[(y * 200) + x];
        }

        static Vector2[] CreateSquare(float from, float to)
        {
            // is large enough to count as water, and not as a fountain
            return [new(from, from), new(to, from), new(to, to + 40), new(from, to + 40)];
        }
    }
}
