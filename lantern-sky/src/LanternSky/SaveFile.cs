using System.Text.Json;

namespace LanternSky;

/// <summary>
/// What is kept between two games: the region where the ship is, the last one that is open, and the most motes found in each.
/// </summary>
public sealed record Progress(int Region, int Open, IReadOnlyList<int> Motes, bool IsInverted, bool IsFinished, bool HasFreeAim = false)
{
    public static Progress Start { get; } = new(0, 0, [.. LanternSky.Region.All.Select(_ => 0)], false, false);

    /// <summary>
    /// Tells if the numbers can be used, because a file can be changed by hand.
    /// </summary>
    public bool IsValid => Open >= 0 && Open < LanternSky.Region.All.Count && Region >= 0 && Region <= Open && Motes?.Count == LanternSky.Region.All.Count;

    public Progress WithMotes(int region, int count)
    {
        return this with { Motes = [.. Motes.Select((most, i) => i == region ? Math.Max(most, count) : most)] };
    }
}

/// <summary>
/// Keeps the progress on the disk.
/// </summary>
public sealed class SaveFile(string path)
{
    public static SaveFile CreateDefault()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        return new SaveFile(Path.Combine(folder, "monogame-samples", "lantern-sky.json"));
    }

    public Progress Load()
    {
        try
        {
            return JsonSerializer.Deserialize<Progress>(File.ReadAllText(path)) is { IsValid: true } progress ? progress : Progress.Start;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return Progress.Start;
        }
    }

    /// <summary>
    /// Writes the progress, and tells if it is done. A full disk must not stop the game.
    /// </summary>
    public bool Save(Progress progress)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // writes another file first, so that a crash never leaves a half file
            var draft = $"{path}.new";
            File.WriteAllText(draft, JsonSerializer.Serialize(progress));
            File.Move(draft, path, true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
