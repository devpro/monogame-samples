using System.Text.Json;

namespace WindyCity;

/// <summary>
/// Keeps the names of the sights that were found, so that a visit goes on another day.
/// </summary>
public sealed class TourFile(string path)
{
    /// <summary>
    /// Gets the file of the current user.
    /// </summary>
    public static TourFile CreateDefault()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        return new TourFile(Path.Combine(folder, "monogame-samples", "windy-city.json"));
    }

    /// <summary>
    /// Reads the names, or gives none when there is no file or when it is damaged.
    /// </summary>
    public string[] Load()
    {
        try
        {
            return JsonSerializer.Deserialize<string[]>(File.ReadAllText(path)) ?? [];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    /// <summary>
    /// Writes the names, and tells if it is done. A full disk must not stop the game.
    /// </summary>
    public bool Save(IEnumerable<string> names)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // writes another file first, so that a crash never leaves a half file
            var draft = $"{path}.new";
            File.WriteAllText(draft, JsonSerializer.Serialize(names));
            File.Move(draft, path, true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
