using System.Text.Json;

namespace NightShift;

/// <summary>
/// Keeps the game of the player on the disk.
/// </summary>
public sealed class ProfileFile(string path)
{
    /// <summary>
    /// Gets the file of the current user.
    /// </summary>
    public static ProfileFile CreateDefault()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        return new ProfileFile(Path.Combine(folder, "monogame-samples", "night-shift.json"));
    }

    /// <summary>
    /// Reads the game, or gives nothing when there is no file or when it is damaged.
    /// </summary>
    public Profile? Load()
    {
        try
        {
            var profile = JsonSerializer.Deserialize<Profile>(File.ReadAllText(path));
            // refuses a garage that cannot work, because the file can be changed by hand
            return profile is { Credits: >= 0, Cars.Count: > 0, Medals: not null, Ranks: not null, Times: not null, Ghosts: not null, Jobs: not null }
                && profile.Cars.All(car => car?.Tuning is { Gearing: >= -Tuning.MaxGearing and <= Tuning.MaxGearing } tuning
                    && car.Name is not null && Enum.GetValues<Part>().All(part => Profile.GetLevel(tuning, part) is >= 0 and <= Tuning.MaxLevel)) ? profile : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Writes the game, and tells if it is done. A full disk must not stop the game.
    /// </summary>
    public bool Save(Profile profile)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            // writes another file first, so that a crash never leaves a half file
            var draft = $"{path}.new";
            File.WriteAllText(draft, JsonSerializer.Serialize(profile));
            File.Move(draft, path, true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
