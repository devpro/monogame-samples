using System.Text.Json;

namespace Rogue3D;

/// <summary>
/// Keeps the current game on the disk, until the hero wins or dies for good.
/// </summary>
public sealed class RunFile(string path)
{
    /// <summary>
    /// Gets the file of the current user.
    /// </summary>
    public static RunFile CreateDefault()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        return new RunFile(Path.Combine(folder, "monogame-samples", "rogue-3d.json"));
    }

    /// <summary>
    /// Reads the game, or gives nothing when there is no file or when it is damaged.
    /// </summary>
    public RunData? Load()
    {
        try
        {
            var run = JsonSerializer.Deserialize<RunData>(File.ReadAllText(path));
            // refuses a hero that cannot play, because the file can be changed by hand
            return run is { Depth: >= 1, Level: >= 1, Health: >= 1, Attack: >= 1 } && run.Depth <= Place.Count && run.Health <= run.MaxHealth ? run : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Writes the game, and tells if it is done. A full disk must not stop the game.
    /// </summary>
    public bool Save(RunData run)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // writes another file first, so that a crash never leaves a half file
            var draft = $"{path}.new";
            File.WriteAllText(draft, JsonSerializer.Serialize(run));
            File.Move(draft, path, true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public void Delete()
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // keeps the old game, which is better than a crash
        }
    }
}
