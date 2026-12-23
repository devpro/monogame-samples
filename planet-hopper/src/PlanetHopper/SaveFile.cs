using System.Text.Json;

namespace PlanetHopper;

/// <summary>
/// Keeps the backpack on the disk between two games.
/// </summary>
public sealed class SaveFile(string path)
{
    /// <summary>
    /// Gets the file of the current user.
    /// </summary>
    public static SaveFile CreateDefault()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        return new SaveFile(Path.Combine(folder, "monogame-samples", "planet-hopper.json"));
    }

    /// <summary>
    /// Reads the backpack, or gives a new one when there is no file or when it is damaged.
    /// </summary>
    public Backpack Load()
    {
        try
        {
            return JsonSerializer.Deserialize<BackpackData>(File.ReadAllText(path)) is { } data ? new Backpack(data) : new Backpack();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return new Backpack();
        }
    }

    /// <summary>
    /// Writes the backpack, and tells if it is done. A full disk must not stop the game.
    /// </summary>
    public bool Save(Backpack backpack)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // writes another file first, so that a crash never leaves a half file
            var draft = $"{path}.new";
            File.WriteAllText(draft, JsonSerializer.Serialize(backpack.GetData()));
            File.Move(draft, path, true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
