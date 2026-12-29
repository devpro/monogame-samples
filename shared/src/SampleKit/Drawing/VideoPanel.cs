using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace SampleKit.Drawing;

/// <summary>
/// The page of the video settings, which opens over every sample with F10.
/// </summary>
public sealed class VideoPanel
{
    private const int RowCount = 9;
    private const int Width = 520;
    private const int RowHeight = 34;

    private static readonly Color s_panel = new(24, 29, 40);
    private static readonly Color s_chosen = new(62, 84, 112);
    private static readonly Color s_text = new(206, 212, 220);
    private static readonly Color s_title = new(236, 214, 160);

    private int _row;
    private float _rate;
    private bool _wasOpen;

    public bool IsOpen { get; private set; }

    /// <summary>
    /// Gets if the game stands still, also in the step in which the panel closes.
    /// </summary>
    public bool HoldsGame => IsOpen || _wasOpen;

    public VideoSettings Update(InputReader input, VideoSettings video)
    {
        _wasOpen = IsOpen;
        if (input.IsPressed(Keys.F10))
        {
            IsOpen = !IsOpen;
            return video;
        }

        if (!IsOpen)
        {
            return video;
        }

        if (input.IsPressed(Keys.Escape))
        {
            IsOpen = false;
            return video;
        }

        if (input.IsRepeated(Keys.Up, Keys.W))
        {
            _row = (_row + RowCount - 1) % RowCount;
        }
        else if (input.IsRepeated(Keys.Down, Keys.S))
        {
            _row = (_row + 1) % RowCount;
        }

        var isChosen = input.IsPressed(Keys.Enter, Keys.Space);
        var step = (isChosen || input.IsPressed(Keys.Right, Keys.D) ? 1 : 0) - (input.IsPressed(Keys.Left, Keys.A) ? 1 : 0);
        if (_row == RowCount - 1)
        {
            IsOpen = !isChosen;
            return video;
        }

        return step == 0 ? video : _row switch
        {
            0 => video.TurnLevel(step),
            1 => video.TurnPicture(step),
            2 => video.TurnEdges(step),
            3 => video.TurnShadows(step),
            4 => video with { HasSoftShade = !video.HasSoftShade },
            5 => video with { HasGlow = !video.HasGlow },
            6 => video with { IsFullScreen = !video.IsFullScreen },
            _ => video with { ShowsRate = !video.ShowsRate }
        };
    }

    public void Draw(Hud hud, VideoSettings video, int screenWidth, int screenHeight, float elapsed, bool hasGamePad)
    {
        if (elapsed > 0)
        {
            // moves slowly, because a number that changes with each picture cannot be read
            _rate = _rate == 0 ? 1 / elapsed : MathHelper.Lerp(_rate, 1 / elapsed, 0.05f);
        }

        if (video.ShowsRate)
        {
            hud.CenteredText($"{_rate:0} pictures per second", screenWidth / 2f, 8, s_text);
        }

        if (!IsOpen)
        {
            return;
        }

        var (left, top) = ((screenWidth - Width) / 2, (screenHeight - 440) / 2);
        hud.Rectangle(left, top, Width, 440, s_panel);
        hud.Text("Picture", left + 28, top + 24, s_title, 4);
        (string Name, string Value)[] rows =
        [
            ("Quality", video.GetLevel()),
            ("Fineness", $"{video.Picture}%"),
            ("Smooth edges", video.Edges == 0 ? "Off" : $"{video.Edges} samples"),
            ("Shadows", video.Shadows switch { 0 => "Off", 1024 => "Plain", 2048 => "Fine", _ => "Very fine" }),
            ("Soft shade", video.HasSoftShade ? "On" : "Off"),
            ("Glow", video.HasGlow ? "On" : "Off"),
            ("Full screen", video.IsFullScreen ? "On" : "Off"),
            ("Frame rate", video.ShowsRate ? "Shown" : "Hidden"),
            ("Back to the game", string.Empty)
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            var y = top + 80 + (i * RowHeight);
            if (i == _row)
            {
                hud.Rectangle(left + 16, y, Width - 32, RowHeight, s_chosen);
            }

            var color = i == _row ? Color.White : s_text;
            hud.Text(rows[i].Name, left + 28, y + 9, color);
            hud.Text(rows[i].Value, left + Width - 28 - hud.Measure(rows[i].Value, 2), y + 9, color);
        }

        hud.Text(hasGamePad ? "D-pad: choose and change   Back: close" : "Arrows: choose and change   Escape: close", left + 28, top + 404, s_text);
    }
}
