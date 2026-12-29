using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SampleKit.Drawing;

/// <summary>
/// What is drawn at the moment.
/// </summary>
public enum StagePass
{
    /// <summary>The texts and the panels, straight on the screen.</summary>
    Screen,

    /// <summary>The distance to the sun, for the shadows.</summary>
    Shadow,

    /// <summary>The world, in its own picture.</summary>
    World
}

/// <summary>
/// Draws the world into a fine picture with shadows, then adds the soft shade and the glow on the way to the screen.
/// A game draws its world twice in one frame, once as the sun sees it, so its drawing must not change the game.
/// </summary>
public sealed class Stage : IDisposable
{
    private const int GlowCount = 5;

    private static readonly VertexPositionTexture[] s_corners =
        [new(new(-1, 1, 0), new(0, 0)), new(new(1, 1, 0), new(1, 0)), new(new(-1, -1, 0), new(0, 1)), new(new(1, -1, 0), new(1, 1))];

    private readonly GraphicsDevice _device;
    private readonly Effect _effect;
    private readonly Texture2D _white;
    private readonly Texture2D _black;
    private RenderTarget2D? _shadows;
    private RenderTarget2D? _picture;
    private RenderTarget2D? _distance;
    private RenderTarget2D? _grain;
    private RenderTarget2D? _shade;
    private RenderTarget2D[] _glows = [];
    private (int Width, int Height, VideoSettings Video)? _wish;
    private Matrix _shadowView;
    private Sun? _sun;
    private Vector2 _lens = Vector2.One;
    private bool _hasLens;

    public Stage(GraphicsDevice device)
    {
        _device = device;
        _effect = new Effect(device, Code);
        _white = CreatePlain(Color.White);
        _black = CreatePlain(Color.Black);
        Current = this;
    }

    /// <summary>
    /// Gets the stage of the running game, or nothing in a program that draws without one.
    /// </summary>
    public static Stage? Current { get; private set; }

    public StagePass Pass { get; private set; }

    /// <summary>
    /// Gets if the world is drawn for its shadows only, where a sky and a light have no use.
    /// </summary>
    public bool IsShadow => Pass == StagePass.Shadow;

    /// <summary>
    /// Gets or sets how far a thing darkens what is beside it, in units of the world.
    /// </summary>
    public float ShadeReach { get; set; } = 1.1f;

    /// <summary>
    /// Gets or sets the strength of the soft shade, or zero for a game that needs none.
    /// </summary>
    public float ShadeStrength { get; set; } = 1;

    /// <summary>
    /// Gets or sets the distance at which the soft shade ends, which is before the fog.
    /// </summary>
    public float ShadeEnd { get; set; } = 110;

    public float Glow { get; set; } = 0.5f;

    /// <summary>
    /// Gets or sets how bright a thing must be to glow. A game in the dark can start lower than one under a bright sky.
    /// </summary>
    public float GlowStart { get; set; } = 0.94f;

    /// <summary>
    /// Gets how strong a drawn spot of shadow is under a thing. It only softens the foot of the real shadow when there is one.
    /// </summary>
    public float SpotShare => _sun is null ? 1 : 0.35f;

    internal static byte[] Code { get; } = Resources.Read("Scene.mgfxo");

    internal Matrix ShadowView => _shadowView;

    internal Texture2D ShadowMap => (Texture2D?)_shadows ?? _white;

    /// <summary>
    /// Gets the share of the light that a shadow takes, the size of the map, the size of its pixel in the world, and the bias.
    /// </summary>
    internal Vector4 ShadowForm => Pass == StagePass.World && _sun is { } sun && _shadows is not null
        ? new Vector4(sun.Share, _shadows.Width, 2 * sun.Reach / _shadows.Width, 0.0006f)
        : Vector4.Zero;

    /// <summary>
    /// Finds what is seen: by the camera, or by the sun while the shadows are drawn, because a thing behind the camera throws a shadow too.
    /// </summary>
    public static BoundingFrustum GetFrustum(Matrix view, Matrix projection)
    {
        return new BoundingFrustum(Current is { IsShadow: true } stage ? stage._shadowView : view * projection);
    }

    public void DrawWorld(VideoSettings video, Color background, Sun? sun, Action draw)
    {
        PrepareTargets(video);
        _sun = _shadows is null ? null : sun;
        if (_sun is { } light)
        {
            _shadowView = light.GetView(_shadows!.Width);
            Pass = StagePass.Shadow;
            _device.SetRenderTarget(_shadows);
            _device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Vector4.One, 1, 0);
            draw();
        }

        Pass = StagePass.World;
        _hasLens = false;
        _device.SetRenderTargets(_picture, _distance);
        // stands for an endless distance, because the second picture holds one over the distance
        _device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer | ClearOptions.Stencil, Vector4.Zero, 1, 0);
        DrawSky(new Sky(background, background), Matrix.Identity, Matrix.CreatePerspectiveFieldOfView(1, 1, 1, 2));
        draw();
        Pass = StagePass.Screen;
        Finish(video);
    }

    /// <summary>
    /// Fills the picture with a sky. It comes before everything else.
    /// </summary>
    public void DrawSky(Sky sky, Matrix view, Matrix projection)
    {
        if (IsShadow)
        {
            return;
        }

        var camera = Matrix.Invert(view);
        var right = camera.Right / projection.M11;
        var up = camera.Up / projection.M22;
        Set("CornerA", camera.Forward - right + up);
        Set("CornerB", camera.Forward + right + up);
        Set("CornerC", camera.Forward - right - up);
        Set("CornerD", camera.Forward + right - up);
        Set("SkyLow", sky.Low.ToVector3());
        Set("SkyHigh", sky.High.ToVector3());
        Set("SkyLight", sky.Light.ToVector3());
        Set("SkyWay", Vector3.Normalize(sky.SunWay));
        Set("CloudColor", sky.CloudColor.ToVector3());
        _effect.Parameters["SkyForm"].SetValue(new Vector4(sky.Clouds, sky.Stars, sky.Mist, sky.Time));
        DrawScreen("Sky", BlendState.Opaque);
    }

    public void Dispose()
    {
        Release();
        _effect.Dispose();
        _white.Dispose();
        _black.Dispose();
        Current = Current == this ? null : Current;
    }

    /// <summary>
    /// Remembers how wide the view is, with which the soft shade finds the place of each pixel.
    /// </summary>
    internal void SetLens(Matrix projection)
    {
        // keeps the first view of a frame, because a later one can be a small extra
        if (Pass == StagePass.World && !_hasLens && projection.M34 != 0)
        {
            (_lens, _hasLens) = (new Vector2(1 / projection.M11, 1 / projection.M22), true);
        }
    }

    private void Finish(VideoSettings video)
    {
        var picture = _picture!;
        var hasShade = video.HasSoftShade && ShadeStrength > 0 && _hasLens;
        _effect.Parameters["Lens"].SetValue(_lens);
        _effect.Parameters["DistanceMap"].SetValue(_distance);
        _effect.Parameters["GlowForm"].SetValue(new Vector2(GlowStart, video.HasGlow ? Glow : 0));
        Set("Shade", new Vector3(ShadeReach, hasShade ? ShadeStrength : 0, ShadeEnd));
        if (hasShade)
        {
            Copy("Shade", picture, _grain, _grain!.Bounds);
            _effect.Parameters["OtherMap"].SetValue(_grain);
            Copy("Smooth", picture, _shade, _grain.Bounds);
        }

        if (video.HasGlow)
        {
            Copy("Bright", picture, _glows[0], picture.Bounds);
            for (var i = 1; i < _glows.Length; i++)
            {
                Copy("Shrink", _glows[i - 1], _glows[i], _glows[i - 1].Bounds);
            }

            // goes back up, so that a lamp has a bright and small glow, and a weak and wide one
            for (var i = _glows.Length - 1; i > 0; i--)
            {
                Copy("Grow", _glows[i], _glows[i - 1], _glows[i].Bounds, BlendState.AlphaBlend);
            }
        }

        _effect.Parameters["OtherMap"].SetValue(hasShade ? _shade : _white);
        _effect.Parameters["SecondMap"].SetValue(video.HasGlow ? _glows[0] : _black);
        Copy("Finish", picture, null, picture.Bounds);
        // lets go of the pictures, because the next frame draws into them
        for (var i = 0; i < 4; i++)
        {
            _device.Textures[i] = null;
        }
    }

    private void Copy(string technique, Texture2D from, RenderTarget2D? to, Rectangle size, BlendState? blend = null)
    {
        _device.SetRenderTarget(to);
        _effect.Parameters["ScreenMap"].SetValue(from);
        _effect.Parameters["Texel"].SetValue(new Vector2(1f / size.Width, 1f / size.Height));
        DrawScreen(technique, blend ?? BlendState.Opaque);
    }

    private void DrawScreen(string technique, BlendState blend)
    {
        _device.BlendState = blend;
        _device.DepthStencilState = DepthStencilState.None;
        _device.RasterizerState = RasterizerState.CullNone;
        _effect.CurrentTechnique = _effect.Techniques[technique];
        _effect.CurrentTechnique.Passes[0].Apply();
        _device.DrawUserPrimitives(PrimitiveType.TriangleStrip, s_corners, 0, 2);
    }

    private void Set(string name, Vector3 value)
    {
        _effect.Parameters[name].SetValue(value);
    }

    /// <summary>
    /// Makes the pictures again when the settings or the size of the screen change.
    /// </summary>
    private void PrepareTargets(VideoSettings video)
    {
        var (width, height) = video.GetSize(_device.PresentationParameters.BackBufferWidth, _device.PresentationParameters.BackBufferHeight);
        // compares with the wish, because a graphics card may give fewer samples than asked for
        var wish = (width, height, video);
        if (_wish == wish)
        {
            return;
        }

        Release();
        _wish = wish;
        _shadows = video.Shadows > 0 ? new RenderTarget2D(_device, video.Shadows, video.Shadows, false, SurfaceFormat.Single, DepthFormat.Depth24) : null;
        _picture = new RenderTarget2D(_device, width, height, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8, video.Edges, RenderTargetUsage.DiscardContents);
        _distance = new RenderTarget2D(_device, width, height, false, SurfaceFormat.Color, DepthFormat.None, video.Edges, RenderTargetUsage.DiscardContents);
        var (halfWidth, halfHeight) = (Math.Max(1, width / 2), Math.Max(1, height / 2));
        (_grain, _shade) = video.HasSoftShade
            ? (CreateTarget(halfWidth, halfHeight, SurfaceFormat.Color), CreateTarget(halfWidth, halfHeight, SurfaceFormat.Color))
            : (null, null);
        _glows = video.HasGlow
            ? [.. Enumerable.Range(1, GlowCount).Select(i => CreateTarget(Math.Max(1, width >> i), Math.Max(1, height >> i), SurfaceFormat.HalfVector4))]
            : [];
    }

    private RenderTarget2D CreateTarget(int width, int height, SurfaceFormat format)
    {
        // keeps what was drawn before, because a glow is added to it
        return new RenderTarget2D(_device, width, height, false, format, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
    }

    private Texture2D CreatePlain(Color color)
    {
        var texture = new Texture2D(_device, 1, 1);
        texture.SetData([color]);
        return texture;
    }

    private void Release()
    {
        foreach (var target in _glows.Append(_shadows).Append(_picture).Append(_distance).Append(_grain).Append(_shade))
        {
            target?.Dispose();
        }

        (_shadows, _picture, _distance, _grain, _shade, _glows, _wish) = (null, null, null, null, null, [], null);
    }
}
