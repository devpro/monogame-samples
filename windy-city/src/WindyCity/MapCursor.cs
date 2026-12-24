using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// Moves the cross and the picture of the large map. All places are in meters, and the screen is in the units of the panels.
/// </summary>
public sealed class MapCursor(Vector2 low, Vector2 high)
{
    // are the parts of the city that fill the screen
    private static readonly float[] s_zooms = [1, 2.4f, 5];

    private int _zoom;

    public Vector2 Place { get; private set; }

    /// <summary>
    /// Gets the place in the middle of the screen.
    /// </summary>
    public Vector2 Middle { get; private set; }

    /// <summary>
    /// Gets how many meters one unit of the screen shows.
    /// </summary>
    public float Scale { get; private set; } = 1;

    public void Open(Vector2 place, Vector2 screen)
    {
        _zoom = 0;
        Place = place;
        Arrange(screen);
    }

    public void Zoom(int step, Vector2 screen)
    {
        _zoom = (_zoom + step + s_zooms.Length) % s_zooms.Length;
        Arrange(screen);
    }

    /// <summary>
    /// Zooms without going from the nearest view to the farthest one, for a wheel.
    /// </summary>
    public void Turn(int step, Vector2 screen)
    {
        _zoom = Math.Clamp(_zoom + step, 0, s_zooms.Length - 1);
        Arrange(screen);
    }

    /// <param name="way">The way of the stick or of the arrows, up to 1.</param>
    public void Move(Vector2 way, Vector2 screen, float elapsed)
    {
        // crosses the screen in the same time in every view
        Place = Vector2.Clamp(Place + (way * 420 * Scale * elapsed), low, high);
        Arrange(screen);
    }

    public void Point(Vector2 spot, Vector2 screen)
    {
        // keeps the picture still, or the place would run away from the mouse
        Place = Vector2.Clamp(GetPlace(spot, screen), low, high);
    }

    public Vector2 GetSpot(Vector2 place, Vector2 screen)
    {
        return ((place - Middle) / Scale) + (screen / 2);
    }

    public Vector2 GetPlace(Vector2 spot, Vector2 screen)
    {
        return Middle + ((spot - (screen / 2)) * Scale);
    }

    private void Arrange(Vector2 screen)
    {
        var size = high - low;
        Scale = MathF.Max(size.X / screen.X, size.Y / screen.Y) / s_zooms[_zoom];
        // stops the picture at the borders of the city, and centers a side that is all in view
        var half = Vector2.Min(screen * Scale / 2, size / 2);
        Middle = Vector2.Clamp(Place, low + half, high - half);
    }
}
