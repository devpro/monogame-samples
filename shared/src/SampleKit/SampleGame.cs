using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace SampleKit;

public abstract class SampleGame : Game
{
    private const int WindowWidth = 1280;
    private const int WindowHeight = 720;

    // slows the game down under 30 frames per second, because a long step would let things pass through each other
    private const float LongestStep = 1 / 30f;

    private readonly SampleOptions _options;
    private readonly GraphicsDeviceManager _graphics;
    private int _updates;
    private int _windowWidth = WindowWidth;
    private int _windowHeight = WindowHeight;

    protected SampleGame(string title, SampleOptions options)
    {
        _options = options;
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = WindowWidth,
            PreferredBackBufferHeight = WindowHeight,
            // keeps the resolution and the refresh rate of the desktop in full screen
            HardwareModeSwitch = false,
            SynchronizeWithVerticalRetrace = true,
            GraphicsProfile = GraphicsProfile.HiDef,
            PreferMultiSampling = true,
            // has a stencil too, with which a game cuts a shape out of another, such as a river out of the ground
            PreferredDepthStencilFormat = DepthFormat.Depth24Stencil8
        };
        // asks for four samples, because the default number can be zero, which gives jagged edges
        _graphics.PreparingDeviceSettings += (_, args) =>
            args.GraphicsDeviceInformation.PresentationParameters.MultiSampleCount = 4;
        // draws at the pace of the screen, but keeps a fixed step for a script, so that it gives the same picture everywhere
        IsFixedTimeStep = options.IsScripted;
        Window.Title = title;
        IsMouseVisible = true;
        Input = new InputReader(options);
        Random = new Random(options.Seed);
    }

    protected InputReader Input { get; }

    /// <summary>
    /// Gets the name of the key or button that starts a new game.
    /// </summary>
    protected string StartName => Input.HasGamePad ? "Start" : "Enter";

    protected Random Random { get; }

    protected Shapes Shapes { get; private set; } = null!;

    protected Hud Hud { get; private set; } = null!;

    /// <summary>
    /// Gets or sets if the mouse turns the view, in which case it is hidden and kept in the window.
    /// </summary>
    protected bool HoldsMouse { get; set; }

    /// <summary>
    /// Gets or sets if Escape closes the game at once. A game with a menu reads the key by itself.
    /// </summary>
    protected bool LeavesOnEscape { get; set; } = true;

    /// <summary>
    /// Gets or sets if the keyboard, the mouse and the game pad are read. The launcher stops it while another game uses them.
    /// </summary>
    protected bool ReadsInput { get; set; } = true;

    protected bool IsFullScreen => _graphics.IsFullScreen;

    protected Color Background { get; set; } = Color.Black;

    /// <summary>
    /// Gets the width of the screen in the units of the HUD.
    /// </summary>
    protected int ScreenWidth => GraphicsDevice.Viewport.Width / Hud.Scale;

    protected int ScreenHeight => GraphicsDevice.Viewport.Height / Hud.Scale;

    protected override void LoadContent()
    {
        Shapes = new Shapes(GraphicsDevice);
        Hud = new Hud(GraphicsDevice);
        base.LoadContent();
    }

    protected override void UnloadContent()
    {
        // stops the pad, which would shake on after the game
        Input.Vibrate(0, 0);
        Shapes.Dispose();
        Hud.Dispose();
        base.UnloadContent();
    }

    protected sealed override void Update(GameTime gameTime)
    {
        var elapsed = MathF.Min((float)gameTime.ElapsedGameTime.TotalSeconds, LongestStep);
        if (ReadsInput)
        {
            Input.Update(elapsed);
            if (LeavesOnEscape && Input.IsDown(Keys.Escape))
            {
                Exit();
            }

            if (Input.IsPressed(Keys.F11))
            {
                ToggleFullScreen();
            }
        }

        // stops at the requested frame, because a slow draw is followed by several updates
        if (!_options.IsScripted || _updates < _options.Frames)
        {
            Step(elapsed);
            _updates++;
        }

        // frees the mouse when another window is used
        var isHeld = HoldsMouse && IsActive;
        IsMouseVisible = !isHeld;
        Input.HoldMouse(isHeld ? new Point(Window.ClientBounds.Width / 2, Window.ClientBounds.Height / 2) : null);
        base.Update(gameTime);
    }

    protected sealed override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Background);
        DrawWorld();
        Hud.Begin();
        DrawHud();
        Hud.End();
        base.Draw(gameTime);

        if (_options.ScreenshotPath is not null && _updates >= _options.Frames)
        {
            SaveScreenshot(_options.ScreenshotPath);
            Exit();
        }
    }

    protected abstract void Step(float elapsed);

    protected abstract void DrawWorld();

    protected abstract void DrawHud();

    protected Matrix CreateProjection(float fieldOfView, float near, float far)
    {
        return Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(fieldOfView), GraphicsDevice.Viewport.AspectRatio, near, far);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _graphics.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>
    /// Changes the size of the window, now or on the way back from the full screen.
    /// </summary>
    protected void SetWindowSize(int width, int height)
    {
        (_windowWidth, _windowHeight) = (width, height);
        if (!_graphics.IsFullScreen)
        {
            (_graphics.PreferredBackBufferWidth, _graphics.PreferredBackBufferHeight) = (width, height);
            _graphics.ApplyChanges();
        }
    }

    protected void ToggleFullScreen()
    {
        var isFullScreen = !_graphics.IsFullScreen;
        var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        _graphics.PreferredBackBufferWidth = isFullScreen ? display.Width : _windowWidth;
        _graphics.PreferredBackBufferHeight = isFullScreen ? display.Height : _windowHeight;
        _graphics.IsFullScreen = isFullScreen;
        _graphics.ApplyChanges();
    }

    private void SaveScreenshot(string path)
    {
        var width = GraphicsDevice.PresentationParameters.BackBufferWidth;
        var height = GraphicsDevice.PresentationParameters.BackBufferHeight;
        var pixels = new Color[width * height];
        GraphicsDevice.GetBackBufferData(pixels);
        using var texture = new Texture2D(GraphicsDevice, width, height);
        texture.SetData(pixels);
        using var stream = File.Create(path);
        texture.SaveAsPng(stream, width, height);
    }
}
