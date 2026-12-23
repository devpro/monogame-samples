using Microsoft.Xna.Framework.Input;

namespace SampleKit;

/// <summary>
/// Command line options that every sample accepts.
/// </summary>
public sealed record SampleOptions
{
    public int Seed { get; init; } = Environment.TickCount;

    public string? ScreenshotPath { get; init; }

    public int Frames { get; init; } = 120;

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
                "--press" => options with { Press = ParseKeys(value) },
                "--hold" => options with { Hold = ParseKeys(value) },
                _ => throw new ArgumentException($"Unknown option {args[i]}")
            };
        }

        return options;
    }

    private static Keys[] ParseKeys(string value)
    {
        return [.. value.Split(',').Select(name => Enum.Parse<Keys>(name, ignoreCase: true))];
    }
}
