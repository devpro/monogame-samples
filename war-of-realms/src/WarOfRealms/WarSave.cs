using System.Text.Json;

namespace WarOfRealms;

/// <summary>
/// Keeps the war on the disk at the start of each turn. Without a path, keeps nothing.
/// </summary>
public sealed class WarSave(string? path)
{
    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "monogame-samples", "war-of-realms.json");

    /// <summary>
    /// Reads the war to go on with, or nothing when the file is absent or damaged.
    /// </summary>
    public War? Load(Random random)
    {
        try
        {
            var data = path is null ? null : JsonSerializer.Deserialize<WarData>(File.ReadAllText(path));
            return data is not null && IsValid(data) ? new War(random, data) : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public void Store(War war)
    {
        Try(file =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            // writes another file first, so that a crash never leaves a half file
            var draft = $"{file}.new";
            File.WriteAllText(draft, JsonSerializer.Serialize(war.GetData()));
            File.Move(draft, file, true);
        });
    }

    public void Clear()
    {
        Try(File.Delete);
    }

    private static bool IsValid(WarData data)
    {
        var board = new Board();
        return data is { Provinces: not null, Gold: not null, Shards: not null, Turn: > 0, CompanyHearts: >= 0 and <= Company.MaxHearts }
            && data.Player is RealmKind.Aldermark or RealmKind.Skarholm or RealmKind.Solmere && Enum.IsDefined(data.Challenge)
            && data.Provinces.Length == board.Regions.Count && data.CompanyRegion >= 0 && data.CompanyRegion < board.Regions.Count
            && data.Provinces.All(province => province is { Soldiers: > 0 } && Enum.IsDefined(province.Owner) && Enum.IsDefined(province.Building))
            && data.Shards.All(shard => board.ShardPlaces.Any(region => region.Index == shard));
    }

    private void Try(Action<string> action)
    {
        try
        {
            if (path is not null)
            {
                action(path);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // goes on without the file, because a full disk must not stop the game
        }
    }
}
