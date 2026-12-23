using Microsoft.Xna.Framework;
using SampleKit;
using SampleKit.Models;

namespace CometKarts;

/// <summary>
/// Shows a kart and its driver: the lean, the wheels and the spin, which the rules do not know.
/// </summary>
public sealed class KartView(Racer racer, GltfModel driver)
{
    private const float DriverScale = 0.66f;
    private const float WheelRadius = 0.36f;

    private static readonly HashSet<string> s_hiddenParts =
    [
        "1H_Sword_Offhand", "Badge_Shield", "Rectangle_Shield", "Round_Shield", "Spike_Shield", "1H_Sword", "2H_Sword",
        "Knife_Offhand", "1H_Crossbow", "2H_Crossbow", "Knife", "Throwable", "Knight_Cape", "Rogue_Cape"
    ];

    private readonly Animator _animator = new(driver, "Sit_Chair_Idle");
    private float _pitch;
    private float _roll;
    private float _drift;
    private float _wheels;

    public Racer Racer { get; } = racer;

    public Matrix World { get; private set; }

    public void Update(Track track, float elapsed)
    {
        var kart = Racer.Kart;
        _animator.Update(elapsed);
        _wheels += kart.Speed * elapsed / WheelRadius;
        var (front, back) = (track.GetGround(kart.Position + kart.Forward), track.GetGround(kart.Position - kart.Forward));
        var (right, left) = (track.GetGround(kart.Position + kart.Right), track.GetGround(kart.Position - kart.Right));
        var pitch = kart.IsAirborne ? MathHelper.Clamp(kart.VerticalSpeed * 0.03f, -0.25f, 0.25f) : MathF.Atan2(front - back, 2);
        var roll = (kart.IsAirborne ? 0 : MathF.Atan2(right - left, 2)) + (kart.Steering * kart.Speed * 0.0025f);
        var ease = 1 - MathF.Exp(-12 * elapsed);
        _pitch = MathHelper.Lerp(_pitch, pitch, ease);
        _roll = MathHelper.Lerp(_roll, roll, ease);
        _drift = MathHelper.Lerp(_drift, kart.Drift * 0.22f, 1 - MathF.Exp(-8 * elapsed));
        // turns around twice, slower at the end
        var spin = kart.SpinTime * kart.SpinTime * 10.4f;
        World = Matrix.CreateRotationZ(_roll) * Matrix.CreateRotationX(_pitch) * Matrix.CreateRotationY(kart.Heading - _drift + spin)
            * Matrix.CreateTranslation(kart.Position.X, kart.Height, kart.Position.Y);
    }

    public void DrawDriver(ModelRenderer renderer)
    {
        // turns the model around, because it looks at +Z and a kart at -Z
        var seat = Matrix.CreateScale(DriverScale) * Matrix.CreateRotationY(MathHelper.Pi) * Matrix.CreateTranslation(0, 0.14f, 0.24f);
        renderer.Draw(_animator.Model, _animator.Matrices, seat * World, s_hiddenParts);
    }

    public void DrawKart(Shapes shapes)
    {
        var kart = Racer.Kart;
        var color = kart.Driver.Color;
        var (dark, light, metal) = (new Color(52, 50, 58), Color.Lerp(color, Color.White, 0.35f), new Color(124, 124, 134));
        Box(0, 0.32f, 0, 1.15f, 0.16f, 2.5f, dark);
        Box(0, 0.5f, -1.02f, 0.86f, 0.28f, 0.8f, color);
        Box(0, 0.65f, -1.02f, 0.3f, 0.06f, 0.78f, light);
        Box(0, 0.36f, -1.52f, 1.5f, 0.16f, 0.2f, light);
        foreach (var side in (float[])[-1, 1])
        {
            Box(side * 0.68f, 0.46f, 0.08f, 0.3f, 0.3f, 1.15f, color);
            Box(side * 0.68f, 0.62f, 0.08f, 0.12f, 0.04f, 1.1f, light);
            var pipe = Matrix.CreateRotationX(MathHelper.PiOver2 - 0.2f) * Matrix.CreateTranslation(side * 0.3f, 0.62f, 1.2f) * World;
            Solids.Column(shapes.Triangle, pipe, 0.1f, 0.13f, 0.5f, 8, metal);
            Wheel(side * 0.82f, -0.95f, 0.31f, -kart.Steering * 0.4f, 0.26f);
            Wheel(side * 0.86f, 0.9f, WheelRadius, 0, 0.36f);
        }

        Box(0, 0.74f, 0.88f, 0.78f, 0.66f, 0.12f, dark);
        Box(0, 0.56f, 1.13f, 0.8f, 0.34f, 0.38f, metal);
        var wheel = Matrix.CreateRotationX(0.8f) * Matrix.CreateTranslation(0, 0.78f, -0.5f) * World;
        Solids.Column(shapes.Triangle, wheel, 0.18f, 0.18f, 0.05f, 10, metal);
        if (kart.BoostTime > 0)
        {
            // stays steady, because a flame that flickers is hard on the eyes
            var length = 0.5f + (0.5f * MathF.Min(1, kart.BoostTime * 2));
            foreach (var side in (float[])[-1, 1])
            {
                var flame = Matrix.CreateRotationX(MathHelper.PiOver2 - 0.2f) * Matrix.CreateTranslation(side * 0.3f, 0.72f, 1.67f) * World;
                Solids.Column(shapes.Triangle, flame, 0.13f, 0, length, 8, new Color(214, 142, 84));
            }
        }

        void Box(float x, float y, float z, float width, float height, float depth, Color boxColor)
        {
            shapes.Box(Matrix.CreateTranslation(x, y, z) * World, new Vector3(width, height, depth), boxColor);
        }

        void Wheel(float x, float z, float radius, float turn, float width)
        {
            // lies on its side, centered on the axle
            var place = Matrix.CreateTranslation(0, -width / 2, 0) * Matrix.CreateRotationZ(MathHelper.PiOver2) * Matrix.CreateRotationX(-_wheels)
                * Matrix.CreateRotationY(turn) * Matrix.CreateTranslation(x, radius, z) * World;
            Solids.Column(shapes.Triangle, place, radius, radius, width, 10, dark);
            Solids.Column(shapes.Triangle, Matrix.CreateTranslation(0, -0.02f, 0) * place, radius * 0.5f, radius * 0.5f, width + 0.04f, 6, metal);
        }
    }
}
