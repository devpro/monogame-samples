using Microsoft.Xna.Framework;

namespace QuietVale;

/// <summary>
/// The tunes of the crystal bells. Each note has its own color and size, so that a tune is seen as well as heard.
/// </summary>
public static class Tunes
{
    public static readonly string[] Names = ["amber", "rose", "azure", "violet"];

    // leaves green out, because it belongs to the shrines
    public static readonly Vector3[] Colors = [new(0.92f, 0.6f, 0.26f), new(0.9f, 0.44f, 0.56f), new(0.36f, 0.62f, 0.94f), new(0.66f, 0.46f, 0.94f)];

    /// <summary>
    /// Gets the pitch of each note, from the lowest one.
    /// </summary>
    public static readonly int[] Pitches = [62, 65, 69, 74];

    /// <summary>
    /// Gets the notes of a bell. The heart plays the end of the song, which goes down like a stair.
    /// </summary>
    public static IReadOnlyList<int> Get(string bell)
    {
        return bell switch
        {
            Landmarks.WorkingsBell => [0, 1, 2],
            Landmarks.WaterBell => [2, 0, 3],
            Landmarks.ShaftBell => [3, 1, 2, 0],
            _ => [3, 2, 1, 0]
        };
    }
}
