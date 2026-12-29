using System.Text.Json;

namespace SampleKit.Drawing;

/// <summary>
/// Keeps the video settings on the disk. All the samples share one file, so that a computer is set once.
/// </summary>
public sealed class VideoFile(string path)
{
    public static VideoFile CreateDefault()
    {
        return new VideoFile(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify), "monogame-samples", "video.json"));
    }

    public VideoSettings Load()
    {
        try
        {
            return File.Exists(path) ? (JsonSerializer.Deserialize<VideoSettings>(File.ReadAllText(path)) ?? VideoSettings.Beautiful).Repair() : VideoSettings.Beautiful;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            // starts anyway, because a broken file is no reason to refuse a game
            return VideoSettings.Beautiful;
        }
    }

    public void Save(VideoSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(settings));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // keeps the choice until the end of the game only, when the disk refuses it
        }
    }
}
