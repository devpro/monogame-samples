using System.Text.Json;

namespace StardustSalvage;

/// <summary>
/// Keeps the profile on the disk between two games.
/// </summary>
public sealed class SaveFile(string path)
{
    /// <summary>
    /// Gets the file of the current user.
    /// </summary>
    public static SaveFile CreateDefault()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        return new SaveFile(Path.Combine(folder, "monogame-samples", "stardust-salvage.json"));
    }

    /// <summary>
    /// Reads the profile, or gives a new one when there is no file or when it is damaged.
    /// </summary>
    public Profile Load()
    {
        try
        {
            return JsonSerializer.Deserialize<ProfileData>(File.ReadAllText(path)) is { } data ? new Profile(data) : new Profile();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return new Profile();
        }
    }

    /// <summary>
    /// Writes the profile, and tells if it is done. A full disk must not stop the game.
    /// </summary>
    public bool Save(Profile profile)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // writes another file first, so that a crash never leaves a half file
            var draft = $"{path}.new";
            File.WriteAllText(draft, JsonSerializer.Serialize(profile.GetData()));
            File.Move(draft, path, true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
