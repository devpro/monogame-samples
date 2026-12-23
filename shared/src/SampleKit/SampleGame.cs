using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace SampleKit;

public abstract class SampleGame : Game
{
    private readonly SampleOptions _options;
    private readonly GraphicsDeviceManager _graphics;
    private int _updates;

    protected SampleGame(string title, SampleOptions options)
    {
        _options = options;
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 720,
            GraphicsProfile = GraphicsProfile.HiDef,
            PreferMultiSampling = true
        };
        // asks for four samples, because the default number can be zero, which gives jagged edges
        _graphics.PreparingDeviceSettings += (_, args) =>
            args.GraphicsDeviceInformation.PresentationParameters.MultiSampleCount = 4;
        Window.Title = title;
        IsMouseVisible = true;
        Input = new InputReader(options);
        Random = new Random(options.Seed);
    }

    protected InputReader Input { get; }

    protected Random Random { get; }

    protected Shapes Shapes { get; private set; } = null!;

    protected Hud Hud { get; private set; } = null!;

    protected Color Background { get; set; } = Color.Black;

    protected int ScreenWidth => GraphicsDevice.Viewport.Width;

    protected int ScreenHeight => GraphicsDevice.Viewport.Height;

    protected override void LoadContent()
    {
        Shapes = new Shapes(GraphicsDevice);
        Hud = new Hud(GraphicsDevice);
        base.LoadContent();
    }

    protected override void UnloadContent()
    {
        Shapes.Dispose();
        Hud.Dispose();
        base.UnloadContent();
    }

    protected sealed override void Update(GameTime gameTime)
    {
        var elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
        Input.Update(elapsed);
        if (Input.IsDown(Keys.Escape))
        {
            Exit();
        }

        // stops at the requested frame, because a slow draw is followed by several updates
        if (!_options.IsScripted || _updates < _options.Frames)
        {
            Step(elapsed);
            _updates++;
        }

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
