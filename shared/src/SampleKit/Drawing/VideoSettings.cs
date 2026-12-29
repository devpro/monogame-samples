namespace SampleKit.Drawing;

/// <summary>
/// Says how much work the picture may cost. The first values are the best ones, for a strong graphics card.
/// </summary>
public sealed record VideoSettings
{
    public static readonly VideoSettings Beautiful = new();

    public static readonly VideoSettings Balanced = new() { Picture = 100, Shadows = 2048 };

    public static readonly VideoSettings Light = new() { Picture = 67, Edges = 2, Shadows = 1024, HasSoftShade = false, HasGlow = false };

    // is the height from which a screen is fine enough, so that no more pixels are drawn than it has
    private const int FineHeight = 1800;

    private static readonly int[] s_pictures = [50, 67, 80, 100, 150];
    private static readonly int[] s_edges = [0, 2, 4];
    private static readonly int[] s_shadows = [0, 1024, 2048, 4096];
    private static readonly VideoSettings[] s_levels = [Light, Balanced, Beautiful];

    /// <summary>
    /// Gets how many lines are drawn for a hundred lines of the screen.
    /// </summary>
    public int Picture { get; init; } = 150;

    /// <summary>
    /// Gets how many samples smooth the edges of a shape, or zero.
    /// </summary>
    public int Edges { get; init; } = 4;

    /// <summary>
    /// Gets the size of the shadow map in pixels, or zero without shadows.
    /// </summary>
    public int Shadows { get; init; } = 4096;

    /// <summary>
    /// Gets if the corners and the gaps between things lose a part of the light.
    /// </summary>
    public bool HasSoftShade { get; init; } = true;

    /// <summary>
    /// Gets if bright things light the air around them.
    /// </summary>
    public bool HasGlow { get; init; } = true;

    public bool IsFullScreen { get; init; }

    /// <summary>
    /// Gets if the number of pictures per second is shown.
    /// </summary>
    public bool ShowsRate { get; init; }

    public string GetLevel()
    {
        return FindLevel() switch { 0 => "Light", 1 => "Balanced", 2 => "Beautiful", _ => "Own choice" };
    }

    public static VideoSettings Parse(string level)
    {
        return level.ToUpperInvariant() switch
        {
            "LIGHT" => Light,
            "BALANCED" => Balanced,
            "BEAUTIFUL" => Beautiful,
            _ => throw new ArgumentException($"Unknown quality {level}")
        };
    }

    /// <summary>
    /// Gets the size at which the world is drawn, before it is brought to the size of the screen.
    /// </summary>
    public (int Width, int Height) GetSize(int screenWidth, int screenHeight)
    {
        var picture = screenHeight < FineHeight ? Picture : Math.Min(Picture, 100);
        return (Math.Max(1, screenWidth * picture / 100), Math.Max(1, screenHeight * picture / 100));
    }

    /// <summary>
    /// Goes to the next level, and starts again after the last one. An own choice goes to one of both ends.
    /// </summary>
    public VideoSettings TurnLevel(int step)
    {
        var level = FindLevel();
        var next = level < 0 ? (step > 0 ? 0 : s_levels.Length - 1) : (level + step + s_levels.Length) % s_levels.Length;
        // keeps what the player chose for the screen, because a level says only how much is drawn
        return s_levels[next] with { IsFullScreen = IsFullScreen, ShowsRate = ShowsRate };
    }

    public VideoSettings TurnPicture(int step) => this with { Picture = Turn(s_pictures, Picture, step) };

    public VideoSettings TurnEdges(int step) => this with { Edges = Turn(s_edges, Edges, step) };

    public VideoSettings TurnShadows(int step) => this with { Shadows = Turn(s_shadows, Shadows, step) };

    /// <summary>
    /// Replaces each value that the samples do not know, because a file can be changed by hand.
    /// </summary>
    public VideoSettings Repair()
    {
        return this with
        {
            Picture = s_pictures.Contains(Picture) ? Picture : Beautiful.Picture,
            Edges = s_edges.Contains(Edges) ? Edges : Beautiful.Edges,
            Shadows = s_shadows.Contains(Shadows) ? Shadows : Beautiful.Shadows
        };
    }

    private static int Turn(int[] values, int value, int step)
    {
        return values[(Array.IndexOf(values, value) + step + values.Length) % values.Length];
    }

    private int FindLevel()
    {
        return Array.IndexOf(s_levels, this with { IsFullScreen = false, ShowsRate = false });
    }
}
