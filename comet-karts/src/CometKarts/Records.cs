using System.Text.Json;

namespace CometKarts;

public sealed record WorldRecord(float RaceTime, float LapTime);

/// <summary>
/// Keeps the best times of the player on the disk. Without a path, keeps them until the end of the game.
/// </summary>
public sealed class Records
{
    private readonly string? _path;
    private readonly Dictionary<string, WorldRecord> _records;

    public Records(string? path)
    {
        _path = path;
        _records = Read(path);
    }

    /// <summary>
    /// Gets the file of the current user.
    /// </summary>
    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "monogame-samples", "comet-karts.json");

    public WorldRecord? Get(World world)
    {
        return _records.GetValueOrDefault(world.Name);
    }

    /// <summary>
    /// Keeps the best of the two times, and tells if the race is a new record.
    /// </summary>
    public bool Add(World world, float raceTime, float lapTime)
    {
        var record = Get(world);
        _records[world.Name] = new WorldRecord(MathF.Min(raceTime, record?.RaceTime ?? raceTime), MathF.Min(lapTime, record?.LapTime ?? lapTime));
        Write();
        return record is null || raceTime < record.RaceTime;
    }

    private static Dictionary<string, WorldRecord> Read(string? path)
    {
        try
        {
            var records = path is null ? null : JsonSerializer.Deserialize<Dictionary<string, WorldRecord?>>(File.ReadAllText(path));
            // drops what a race cannot give, because a time of zero could never be beaten
            return records?.Where(entry => entry.Value is { RaceTime: > 0, LapTime: > 0 }).ToDictionary(entry => entry.Key, entry => entry.Value!) ?? [];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    private void Write()
    {
        if (_path is null)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            // writes another file first, so that a crash never leaves a half file
            var draft = $"{_path}.new";
            File.WriteAllText(draft, JsonSerializer.Serialize(_records));
            File.Move(draft, _path, true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // goes on without the file, because a full disk must not stop the game
        }
    }
}
