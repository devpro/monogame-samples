using System.Text.Json;

namespace QuietVale;

/// <summary>
/// Keeps the tale on the disk.
/// </summary>
public sealed class SaveFile(string path)
{
    /// <summary>
    /// Gets the file of the current user.
    /// </summary>
    public static SaveFile CreateDefault()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        return new SaveFile(Path.Combine(folder, "monogame-samples", "quiet-vale.json"));
    }

    /// <summary>
    /// Reads the tale, or gives nothing when there is no file or when it is damaged.
    /// </summary>
    public TaleData? Load()
    {
        try
        {
            return JsonSerializer.Deserialize<TaleData>(File.ReadAllText(path));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Writes the tale, and tells if it is done. A full disk must not stop the game.
    /// </summary>
    public bool Save(TaleData data)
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
