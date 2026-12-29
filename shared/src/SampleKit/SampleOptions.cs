using Microsoft.Xna.Framework.Input;
using SampleKit.Drawing;

namespace SampleKit;

/// <summary>
/// Command line options that every sample accepts.
/// </summary>
public sealed record SampleOptions
{
    public int Seed { get; init; } = Environment.TickCount;

    public string? ScreenshotPath { get; init; }

    public int Frames { get; init; } = 120;

    /// <summary>
    /// Gets the size of the window of a script, which may be larger than the screen, so that a small computer checks the picture of a large one.
    /// </summary>
    public (int Width, int Height) Size { get; init; } = (1280, 720);

    /// <summary>
    /// Gets the video settings of a script, which leaves those of the player alone.
    /// </summary>
    public VideoSettings Quality { get; init; } = VideoSettings.Beautiful;

    public IReadOnlyList<Keys> Press { get; init; } = [];

    public IReadOnlyList<Keys> Hold { get; init; } = [];

    /// <summary>
    /// Tells if the keys come from the command line, in which case the real keyboard and mouse are ignored.
    /// </summary>
    public bool IsScripted => ScreenshotPath is not null;

    public static SampleOptions Parse(string[] args)
    {
        var options = new SampleOptions();
        for (var i = 0; i < args.Length; i += 2)
        {
            if (i + 1 == args.Length)
            {
                throw new ArgumentException($"Option {args[i]} needs a value");
            }

            var value = args[i + 1];
            options = args[i] switch
            {
                "--seed" => options with { Seed = int.Parse(value) },
                "--screenshot" => options with { ScreenshotPath = value },
                "--frames" => options with { Frames = int.Parse(value) },
                "--size" => options with { Size = ParseSize(value) },
                "--quality" => options with { Quality = VideoSettings.Parse(value) },
                "--press" => options with { Press = ParseKeys(value) },
                "--hold" => options with { Hold = ParseKeys(value) },
                _ => throw new ArgumentException($"Unknown option {args[i]}")
            };
        }

        return options;
    }

    private static (int Width, int Height) ParseSize(string value)
    {
        return value.Split('x') is [var width, var height] && int.TryParse(width, out var wide) && int.TryParse(height, out var high) && wide > 0 && high > 0
            ? (wide, high)
            : throw new ArgumentException($"Size {value} is not like 1280x720");
    }

    private static Keys[] ParseKeys(string value)
    {
        return [.. value.Split(',').Select(name => Enum.Parse<Keys>(name, ignoreCase: true))];
    }
}
