using Microsoft.Xna.Framework;

namespace SampleKit.Drawing;

/// <summary>
/// The light that throws the shadows of a game.
/// </summary>
/// <param name="Direction">The way of the light, from the sun to the ground.</param>
/// <param name="Focus">The middle of the place with shadows, near what the player looks at.</param>
/// <param name="Reach">How far from the middle the shadows go. A small place has sharper ones.</param>
/// <param name="Share">The part of the light that a shadow takes, from 0 to 1.</param>
public readonly record struct Sun(Vector3 Direction, Vector3 Focus, float Reach, float Share = 0.5f)
{
    /// <summary>
    /// Gets how a point of the world goes on the shadow map.
    /// </summary>
    /// <param name="size">The width of the map, in pixels.</param>
    public Matrix GetView(int size)
    {
        var way = Vector3.Normalize(Direction);
        var side = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) > 0.99f ? Vector3.UnitX : Vector3.Up));
        var up = Vector3.Cross(side, way);
        // moves by whole pixels of the map, or the borders of the shadows would crawl with the camera
        var pixel = 2 * Reach / size;
        var center = (side * Snap(Vector3.Dot(Focus, side))) + (up * Snap(Vector3.Dot(Focus, up))) + (way * Vector3.Dot(Focus, way));
        return Matrix.CreateLookAt(center - (way * Reach * 3), center, up) * Matrix.CreateOrthographic(2 * Reach, 2 * Reach, 0, Reach * 6);

        float Snap(float place)
        {
            return MathF.Floor(place / pixel) * pixel;
        }
    }
}
