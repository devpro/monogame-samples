namespace FallenKeep;

/// <summary>
/// Says how much work the picture may cost. The first values are the best ones, for a strong graphics card.
/// </summary>
public sealed record VideoSettings
{
    public static readonly VideoSettings Beautiful = new();

    public static readonly VideoSettings Balanced = new() { Picture = 100, Edges = 2, Shadows = 2048, Grass = 70 };

    public static readonly VideoSettings Light = new() { Picture = 67, Edges = 2, Shadows = 1024, Grass = 40, HasFullLight = false, HasFineImages = false };

    private static readonly int[] s_pictures = [50, 67, 80, 100, 150];
    private static readonly int[] s_edges = [0, 2, 4];
    private static readonly int[] s_shadows = [1024, 2048, 4096];
    private static readonly int[] s_grass = [40, 70, 100];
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
    /// Gets the size of a shadow map, in pixels.
    /// </summary>
    public int Shadows { get; init; } = 4096;

    /// <summary>
    /// Gets the share of the tufts that grow, in percent.
    /// </summary>
    public int Grass { get; init; } = 100;

    /// <summary>
    /// Gets if all the lamps shine on the steel, and if the borders of the shadows are soft.
    /// </summary>
    public bool HasFullLight { get; init; } = true;

    /// <summary>
    /// Gets if the images of the stones and the armours keep their whole size, which takes much memory. It counts from the next start.
    /// </summary>
    public bool HasFineImages { get; init; } = true;

    /// <summary>
    /// Gets if the number of pictures per second is shown.
    /// </summary>
    public bool ShowsRate { get; init; }

    public string Level => FindLevel() switch { 0 => "Light", 1 => "Balanced", 2 => "Beautiful", _ => "Own choice" };

    /// <summary>
    /// Goes to the next level, and starts again after the last one. An own choice goes to one of both ends.
    /// </summary>
    public VideoSettings TurnLevel(int step)
    {
        var level = FindLevel();
        var next = level < 0 ? (step > 0 ? 0 : s_levels.Length - 1) : (level + step + s_levels.Length) % s_levels.Length;
        return s_levels[next] with { ShowsRate = ShowsRate };
    }

    public VideoSettings TurnPicture(int step) => this with { Picture = Turn(s_pictures, Picture, step) };

    public VideoSettings TurnEdges(int step) => this with { Edges = Turn(s_edges, Edges, step) };

    public VideoSettings TurnShadows(int step) => this with { Shadows = Turn(s_shadows, Shadows, step) };

    public VideoSettings TurnGrass(int step) => this with { Grass = Turn(s_grass, Grass, step) };

    /// <summary>
    /// Replaces each value that the game does not know, because a file can be changed by hand.
    /// </summary>
    public VideoSettings Repair()
    {
        return this with
        {
            Picture = s_pictures.Contains(Picture) ? Picture : Beautiful.Picture,
            Edges = s_edges.Contains(Edges) ? Edges : Beautiful.Edges,
            Shadows = s_shadows.Contains(Shadows) ? Shadows : Beautiful.Shadows,
            Grass = s_grass.Contains(Grass) ? Grass : Beautiful.Grass
        };
    }

    private static int Turn(int[] values, int value, int step)
    {
        return values[(Array.IndexOf(values, value) + step + values.Length) % values.Length];
    }

    private int FindLevel()
    {
        return Array.IndexOf(s_levels, this with { ShowsRate = false });
    }
}
