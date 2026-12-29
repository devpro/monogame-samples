using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace SampleKit.Drawing;

/// <summary>
/// The page of the video settings, which opens over every sample with F10, or from the menu of a sample.
/// </summary>
public sealed class VideoPanel
{
    private const int RowCount = 9;
    private const int Width = 640;
    private const int Height = 480;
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

    public void Open()
    {
        (IsOpen, _row) = (true, 0);
    }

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

        if (input.IsPressed(Keys.Escape) || input.IsButtonPressed(Buttons.B))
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

        var isChosen = input.IsPressed(Keys.Enter, Keys.Space) || input.IsButtonPressed(Buttons.A);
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
            var rate = $"{_rate:0} fps";
            var width = hud.Measure(rate, 1);
            // stays small and in the corner, on a plain ground, because the sky behind can be as bright as the letters
            hud.Rectangle(screenWidth - width - 16, 4, width + 12, 18, s_panel);
            hud.Text(rate, screenWidth - width - 10, 7, s_text, 1);
        }

        if (!IsOpen)
        {
            return;
        }

        var (left, top) = ((screenWidth - Width) / 2, (screenHeight - Height) / 2);
        hud.Rectangle(left, top, Width, Height, s_panel);
        hud.Text("Video", left + 28, top + 24, s_title, 4);
        (string Name, string Value, string Note)[] rows =
        [
            ("Quality", video.GetLevel(), "Light suits a small computer, and Beautiful a strong graphics card"),
            ("Picture size", $"{video.Picture}%", "The first to turn down for a slow game. A 4K screen gets 100% at most"),
            ("Smooth edges", video.Edges == 0 ? "Off" : $"{video.Edges}x", "Less stairs on the edges of things"),
            ("Shadows", video.Shadows switch { 0 => "Off", 1024 => "Plain", 2048 => "Fine", _ => "Finest" }, "How sharp the shadows are"),
            ("Soft shade", video.HasSoftShade ? "On" : "Off", "Darkens the corners and the gaps between things a little"),
            ("Glow", video.HasGlow ? "On" : "Off", "Bright things light the air around them"),
            ("Full screen", video.IsFullScreen ? "On" : "Off", "Fills the whole screen. F11 does it too"),
            ("Show the frame rate", video.ShowsRate ? "On" : "Off", "60 or more is smooth"),
            ("Back", string.Empty, string.Empty)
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

        hud.Text(rows[_row].Note, left + 28, top + 402, s_title);
        hud.Text(hasGamePad ? "Left stick: choose and change   B: back" : "Arrows: choose and change   Escape: back", left + 28, top + 440, s_text);
    }
}
