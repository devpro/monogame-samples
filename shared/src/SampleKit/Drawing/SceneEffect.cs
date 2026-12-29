using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SampleKit.Drawing;

/// <summary>
/// What the vertices of a mesh hold.
/// </summary>
public enum MeshKind
{
    /// <summary>A color that holds its light already.</summary>
    Color,

    /// <summary>A color that holds its light already, with a place on an image.</summary>
    ColorTexture,

    /// <summary>A color that holds its light already, with a place on two images.</summary>
    ColorDual,

    /// <summary>A normal and a place on an image.</summary>
    Lit,

    /// <summary>A normal, a place on an image and up to four joints.</summary>
    Skinned,

    /// <summary>A normal and a color, whose alpha is the share of the sun that reaches the place. It is made for a wide land.</summary>
    Ground,

    /// <summary>A normal and a color, whose alpha tells how close the shore is.</summary>
    Water,

    /// <summary>The same as water, for lava. The emissive color is the one of its heat.</summary>
    Lava
}

/// <summary>
/// Takes the place of the effects of MonoGame, such as <see cref="BasicEffect"/>, with their names, so that a mesh gets the shadows of the stage.
/// It chooses by itself what to draw in each pass of the <see cref="Stage"/>.
/// </summary>
public sealed class SceneEffect : Effect
{
    public const int MaxBones = 72;

    private readonly EffectTechnique _drawing;
    private readonly EffectTechnique _depth;
    private readonly EffectTechnique _nowhere;
    private readonly Matrix[] _bones = new Matrix[MaxBones];
    private readonly bool _isLit;
    private readonly EffectParameter _world;
    private readonly EffectParameter _viewProjection;
    private readonly EffectParameter _diffuse;
    private readonly EffectParameter _emissive;
    private readonly EffectParameter _ambient;
    private readonly EffectParameter _light;
    private readonly EffectParameter _lightWay;
    private readonly EffectParameter _eye;
    private readonly EffectParameter _fogColor;
    private readonly EffectParameter _fogRange;
    private readonly EffectParameter _shine;
    private readonly EffectParameter _grain;
    private readonly EffectParameter _holdsDistance;
    private readonly EffectParameter _shadowSide;
    private readonly EffectParameter _shadowUp;
    private readonly EffectParameter _shadowDeep;
    private readonly EffectParameter _shadowForm;
    private readonly EffectParameter _shadowMap;
    private readonly EffectParameter _colorMap;
    private readonly EffectParameter _secondMap;
    private readonly EffectParameter _boneList;
    private Matrix _view = Matrix.Identity;
    private Vector3 _place;

    public SceneEffect(GraphicsDevice device, MeshKind kind)
        : base(device, Stage.Code)
    {
        _isLit = kind is not (MeshKind.Color or MeshKind.ColorTexture or MeshKind.ColorDual);
        _drawing = Techniques[kind switch { MeshKind.Color => "Color", MeshKind.ColorTexture => "Texture", MeshKind.ColorDual => "Dual", MeshKind.Lit => "Lit", MeshKind.Skinned => "Skin", _ => kind.ToString() }];
        _depth = Techniques[kind switch { MeshKind.Lit => "DepthLit", MeshKind.Skinned => "DepthSkin", _ => "DepthPlain" }];
        _nowhere = Techniques["Nowhere"];
        CurrentTechnique = _drawing;
        (_world, _viewProjection) = (Parameters["World"], Parameters["ViewProjection"]);
        (_diffuse, _emissive, _ambient) = (Parameters["DiffuseColor"], Parameters["EmissiveColor"], Parameters["AmbientColor"]);
        (_light, _lightWay, _eye) = (Parameters["LightColor"], Parameters["LightWay"], Parameters["Eye"]);
        (_fogColor, _fogRange, _shine) = (Parameters["FogColor"], Parameters["FogRange"], Parameters["Shine"]);
        (_grain, _holdsDistance) = (Parameters["Grain"], Parameters["HoldsDistance"]);
        (_shadowSide, _shadowUp, _shadowDeep) = (Parameters["ShadowSide"], Parameters["ShadowUp"], Parameters["ShadowDeep"]);
        (_shadowForm, _shadowMap) = (Parameters["ShadowForm"], Parameters["ShadowMap"]);
        (_colorMap, _secondMap, _boneList) = (Parameters["ColorMap"], Parameters["SecondMap"], Parameters["Bones"]);
        Array.Fill(_bones, Matrix.Identity);
    }

    public Matrix World { get; set; } = Matrix.Identity;

    public Matrix View
    {
        get => _view;
        set
        {
            _view = value;
            _place = Matrix.Invert(value).Translation;
        }
    }

    public Matrix Projection { get; set; } = Matrix.Identity;

    public Vector3 DiffuseColor { get; set; } = Vector3.One;

    public float Alpha { get; set; } = 1;

    public Vector3 EmissiveColor { get; set; }

    public Vector3 AmbientLightColor { get; set; }

    public Vector3 LightColor { get; set; } = Vector3.One;

    /// <summary>
    /// Gets or sets the way of the light, from the sun to the ground.
    /// </summary>
    public Vector3 LightDirection { get; set; } = Vector3.Down;

    /// <summary>
    /// Gets or sets the strength of the highlight.
    /// </summary>
    public float Shine { get; set; }

    public float ShinePower { get; set; } = 24;

    /// <summary>
    /// Gets or sets how uneven the tones of a flat ground are. Zero leaves the colors as they are.
    /// </summary>
    public float Grain { get; set; }

    /// <summary>
    /// Gets or sets if the mesh is a sky around the camera, on which nothing throws a soft shade.
    /// </summary>
    public bool IsSky { get; set; }

    /// <summary>
    /// Gets or sets the sky that a wide land fades into and that water mirrors.
    /// </summary>
    public Sky? Sky { get; set; }

    /// <summary>
    /// Gets the lamps that light a wide land: the place of each one, and how far it goes, or zero.
    /// </summary>
    public Vector4[] Lamps { get; } = new Vector4[4];

    public Vector3 LampColor { get; set; }

    /// <summary>
    /// Gets or sets how much a wide land mirrors the sky after the rain, from 0 to 1.
    /// </summary>
    public float Wet { get; set; }

    public bool FogEnabled { get; set; }

    public Vector3 FogColor { get; set; }

    public float FogStart { get; set; }

    public float FogEnd { get; set; } = 1;

    public Texture2D? Texture { get; set; }

    public Texture2D? Texture2 { get; set; }

    public void SetBoneTransforms(Matrix[] bones)
    {
        Array.Copy(bones, _bones, bones.Length);
    }

    protected override void OnApply()
    {
        var stage = Stage.Current;
        var pass = stage?.Pass ?? StagePass.Screen;
        var isSolid = GraphicsDevice.BlendState == BlendState.Opaque;
        _world.SetValue(World);
        if (pass == StagePass.Shadow)
        {
            // lets smoke, glass and the sky throw no shadow
            CurrentTechnique = isSolid && GraphicsDevice.DepthStencilState.DepthBufferWriteEnable ? _depth : _nowhere;
            _viewProjection.SetValue(stage!.ShadowView);
            SetBones();
            return;
        }

        CurrentTechnique = _drawing;
        _viewProjection.SetValue(View * Projection);
        SetBones();
        _diffuse.SetValue(new Vector4(DiffuseColor * (_isLit ? 1 : Alpha), Alpha));
        _eye.SetValue(_place);
        _fogColor.SetValue(FogColor);
        _fogRange.SetValue(FogEnabled ? new Vector2(FogStart, 1 / MathF.Max(0.001f, FogEnd - FogStart)) : new Vector2(1, 0));
        var way = LightDirection;
        way.Normalize();
        _lightWay.SetValue(-way);
        if (_isLit)
        {
            _emissive.SetValue(EmissiveColor);
            _ambient.SetValue(AmbientLightColor);
            _light.SetValue(LightColor);
            _shine.SetValue(new Vector2(Shine, ShinePower));
        }

        if (Sky is { } sky)
        {
            Parameters["SkyLow"].SetValue(sky.Low.ToVector3());
            Parameters["SkyHigh"].SetValue(sky.High.ToVector3());
            Parameters["SkyLight"].SetValue(sky.Light.ToVector3());
            Parameters["SkyWay"].SetValue(Vector3.Normalize(sky.SunWay));
            Parameters["SkyForm"].SetValue(new Vector4(sky.Clouds, sky.Stars, sky.Mist, sky.Time));
            Parameters["Lamps"].SetValue(Lamps);
            Parameters["LampColor"].SetValue(LampColor);
            Parameters["Wet"].SetValue(Wet);
        }

        _grain.SetValue(Grain);
        _colorMap.SetValue(Texture);
        _secondMap.SetValue(Texture2);
        _shadowForm.SetValue(stage?.ShadowForm ?? Vector4.Zero);
        if (pass == StagePass.World)
        {
            stage!.SetLens(Projection);
            _holdsDistance.SetValue(isSolid && !IsSky ? 1f : 0f);
            var shadow = stage.ShadowView;
            _shadowSide.SetValue(new Vector4(shadow.M11, shadow.M21, shadow.M31, shadow.M41));
            _shadowUp.SetValue(new Vector4(shadow.M12, shadow.M22, shadow.M32, shadow.M42));
            _shadowDeep.SetValue(new Vector4(shadow.M13, shadow.M23, shadow.M33, shadow.M43));
            _shadowMap.SetValue(stage.ShadowMap);
        }
        else
        {
            _holdsDistance.SetValue(0f);
        }

        Sharpen(0);
        Sharpen(1);
    }

    /// <summary>
    /// Reads an image finely at a flat angle, such as a road that goes away.
    /// </summary>
    private void Sharpen(int slot)
    {
        var state = GraphicsDevice.SamplerStates[slot];
        if (state == SamplerState.LinearWrap)
        {
            GraphicsDevice.SamplerStates[slot] = SamplerState.AnisotropicWrap;
        }
        else if (state == SamplerState.LinearClamp)
        {
            GraphicsDevice.SamplerStates[slot] = SamplerState.AnisotropicClamp;
        }
    }

    private void SetBones()
    {
        if (_depth.Name == "DepthSkin")
        {
            _boneList.SetValue(_bones);
        }
    }
}
