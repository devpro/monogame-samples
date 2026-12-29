using Microsoft.Xna.Framework;

namespace SampleKit.Drawing;

/// <summary>
/// The sky behind a world. The shares go from 0 to 1.
/// </summary>
public sealed record Sky(Color Low, Color High)
{
    public Color Light { get; init; } = Color.Black;

    /// <summary>
    /// Gets the way from the ground to the sun.
    /// </summary>
    public Vector3 SunWay { get; init; } = Vector3.Up;

    public Color CloudColor { get; init; } = Color.White;

    public float Clouds { get; init; }

    public float Stars { get; init; }

    public float Mist { get; init; }

    public float Time { get; init; }
}
