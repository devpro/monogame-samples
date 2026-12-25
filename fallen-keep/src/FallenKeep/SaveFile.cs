using System.Text.Json;

namespace FallenKeep;

/// <summary>
/// Keeps the journey, or the choices for the picture, on the disk.
/// </summary>
public sealed class SaveFile<T>(string path)
    where T : class
{
    /// <summary>
    /// Gets a file of the current user.
    /// </summary>
    public static SaveFile<T> CreateDefault(string name)
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        return new SaveFile<T>(Path.Combine(folder, "monogame-samples", $"{name}.json"));
    }

    /// <summary>
    /// Reads the file, or gives nothing when there is no file or when it is damaged.
    /// </summary>
    public T? Load()
    {
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Writes the file, and tells if it is done. A full disk must not stop the game.
    /// </summary>
    public bool Save(T data)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // writes another file first, so that a crash never leaves a half file
            var draft = $"{path}.new";
            File.WriteAllText(draft, JsonSerializer.Serialize(data));
            File.Move(draft, path, true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
