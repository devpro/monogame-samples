using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;

namespace Launcher;

/// <summary>
/// Shows the samples, starts the chosen one in its own window, and waits for its end.
/// </summary>
public sealed class LauncherGame : SampleGame
{
    private const int PageWidth = 1280;
    private const int PageHeight = 720;
    private const int ListLeft = 50;
    private const int ListTop = 115;
    private const int ListWidth = 440;
    private const int RowHeight = 40;
    private const int PictureLeft = 540;
    private const int PictureWidth = 640;
    private const int PictureHeight = 360;

    private static readonly Color s_background = new(24, 29, 40);
    private static readonly Color s_panel = new(36, 43, 58);
    private static readonly Color s_chosen = new(62, 84, 112);
    private static readonly Color s_text = new(206, 212, 220);
    private static readonly Color s_title = new(236, 214, 160);
    private static readonly Color s_hint = new(150, 162, 178);
    private static readonly Color s_error = new(232, 160, 140);

    private readonly SampleList _list = new(Sample.All);
    private readonly SampleFolders _folders = SampleFolders.FromProgram(AppContext.BaseDirectory);
    private readonly Dictionary<(Sample Sample, bool IsHalf), Texture2D?> _pictures = [];
    private Process? _process;
    private Point? _mouse;
    private string? _error;
    private bool _isBack;

    public LauncherGame(SampleOptions options)
        : base("MonoGame samples", options)
    {
        LeavesOnEscape = false;
        Background = s_background;
        Input.MapStickToArrows();
        Input.Map(Buttons.A, Keys.Enter);
        // leads to the settings of all the samples, most of which have no page of their own for a game pad
        Input.Map(Buttons.Start, Keys.F10);
    }

    private int PageLeft => (ScreenWidth - PageWidth) / 2;

    private int PageTop => (ScreenHeight - PageHeight) / 2;

    protected override void UnloadContent()
    {
        foreach (var picture in _pictures.Values)
        {
            picture?.Dispose();
        }

        _process?.Dispose();
        base.UnloadContent();
    }

    protected override void Step(float elapsed)
    {
        if (_process is not null)
        {
            WaitForSample(_process);
            return;
        }

        if (_isBack)
        {
            // skips one step, because the key that closed the sample can still be down
            _isBack = false;
            return;
        }

        if (Input.IsPressed(Keys.Escape))
        {
            Exit();
            return;
        }

        var index = _list.Index;
        if (Input.IsRepeated(Keys.Up, Keys.W))
        {
            _list.Move(-1);
        }
        else if (Input.IsRepeated(Keys.Down, Keys.S))
        {
            _list.Move(1);
        }

        var isClicked = PointWithMouse();
        if (_list.Index != index)
        {
            _error = null;
        }

        if (isClicked || Input.IsPressed(Keys.Enter, Keys.Space))
        {
            Play();
        }
    }

    protected override void DrawWorld()
    {
    }

    protected override void DrawHud()
    {
        var (left, top) = (PageLeft, PageTop);
        Hud.Prose("MonoGame samples", left + ListLeft, top + 40, s_title, 5);

        Hud.Rectangle(left + ListLeft, top + ListTop, ListWidth, RowHeight * _list.Samples.Count, s_panel);
        for (var i = 0; i < _list.Samples.Count; i++)
        {
            var y = top + ListTop + (i * RowHeight);
            var isChosen = i == _list.Index;
            if (isChosen)
            {
                Hud.Rectangle(left + ListLeft, y, ListWidth, RowHeight, s_chosen);
            }

            Hud.Prose(_list.Samples[i].Title, left + ListLeft + 20, y + 9, isChosen ? Color.White : s_text);
        }

        DrawSample(_list.Current, left + PictureLeft, top + ListTop);

        var hint = Input.HasGamePad
            ? "Stick or D-pad: choose   A: play   Start: video and full screen   Back: quit"
            : "Up, Down: choose   Enter: play   Escape: quit   F10: video   F11: full screen";
        Hud.Prose(_process is null ? hint : "Close the game to come back here", left + ListLeft, top + 665, s_hint, 2);
    }

    private void DrawSample(Sample sample, int x, int y)
    {
        Hud.Rectangle(x, y, PictureWidth, PictureHeight, s_panel);
        if (GetPicture(sample) is { } picture)
        {
            Hud.Picture(picture, x, y, PictureWidth / (float)picture.Width);
        }

        y += PictureHeight + 25;
        Hud.Prose(sample.Title, x, y, s_title, 4);
        y += 45;
        var (text, color) = _process is not null ? ("The game is open in its own window.", s_text)
            : _error is not null ? (_error, s_error)
            : (sample.Description, s_text);
        foreach (var line in Hud.Wrap(text, PictureWidth, 3))
        {
            Hud.Prose(line, x, y, color);
            y += 32;
        }
    }

    /// <summary>
    /// Follows the mouse after a move only, so that a still mouse does not fight with the keys. Tells if a sample is clicked.
    /// </summary>
    private bool PointWithMouse()
    {
        var mouse = Input.MousePosition;
        var isMoved = _mouse is not null && mouse != _mouse;
        _mouse = mouse;
        if (!isMoved && !Input.IsClicked)
        {
            return false;
        }

        var x = (mouse.X / Hud.Scale) - PageLeft - ListLeft;
        var y = (mouse.Y / Hud.Scale) - PageTop - ListTop;
        return x is >= 0 and < ListWidth && _list.Point(y, RowHeight) && Input.IsClicked;
    }

    private void Play()
    {
        var sample = _list.Current;
        if (_folders.FindProgram(sample) is not { } program)
        {
            _error = "This game is not built. Run \"dotnet build\" first.";
            return;
        }

        try
        {
            _process = Process.Start(new ProcessStartInfo(program) { WorkingDirectory = Path.GetDirectoryName(program), UseShellExecute = false });
        }
        catch (Win32Exception exception)
        {
            _error = $"The game does not start: {exception.Message}";
            return;
        }

        _error = null;
        // leaves the game pad to the sample, because a pad is read without the focus of the window
        ReadsInput = false;
    }

    private void WaitForSample(Process process)
    {
        // leaves the processor and the graphics card to the sample, but still answers to the system
        if (!process.WaitForExit(50))
        {
            SuppressDraw();
            return;
        }

        _error = process.ExitCode == 0 ? null : $"The game stopped with the error {process.ExitCode}.";
        process.Dispose();
        _process = null;
        _isBack = true;
        ReadsInput = true;
    }

    /// <summary>
    /// Gets the picture of a sample, cut to half its size for a small window, because the HUD would skip half of the pixels.
    /// </summary>
    private Texture2D? GetPicture(Sample sample)
    {
        var isHalf = Hud.Scale < 1.5f;
        if (!_pictures.TryGetValue((sample, isHalf), out var picture))
        {
            picture = _folders.FindPicture(sample) is { } path ? Texture2D.FromFile(GraphicsDevice, path) : null;
            if (isHalf && picture is not null)
            {
                using var whole = picture;
                picture = Halve(whole);
            }

            _pictures[(sample, isHalf)] = picture;
        }

        return picture;
    }

    private Texture2D Halve(Texture2D whole)
    {
        var source = new Color[whole.Width * whole.Height];
        whole.GetData(source);
        var (width, height) = (whole.Width / 2, whole.Height / 2);
        var pixels = new Color[width * height];
        for (var i = 0; i < pixels.Length; i++)
        {
            var first = (i / width * 2 * whole.Width) + (i % width * 2);
            var (a, b, c, d) = (source[first], source[first + 1], source[first + whole.Width], source[first + whole.Width + 1]);
            pixels[i] = new Color((a.R + b.R + c.R + d.R) / 4, (a.G + b.G + c.G + d.G) / 4, (a.B + b.B + c.B + d.B) / 4);
        }

        var half = new Texture2D(GraphicsDevice, width, height);
        half.SetData(pixels);
        return half;
    }
}
