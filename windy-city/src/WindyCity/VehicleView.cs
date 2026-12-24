using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;

namespace WindyCity;

/// <summary>
/// A car that stands beside the road.
/// </summary>
public sealed record ParkedCar(VehicleKind Kind, int Paint, Vector2 Position, float Heading, float Height)
{
    public Matrix World { get; } = Matrix.CreateRotationY(MathHelper.PiOver2 + Heading) * Matrix.CreateTranslation(MeshBuilder.At(Position, Height));
}

/// <summary>
/// Draws the traffic: a near car with wheels that turn, and a far one as a single block, which costs little.
/// </summary>
public sealed class VehicleView : IDisposable
{
    /// <summary>
    /// Is how far a car shows its wheels and its brake lamps, in meters.
    /// </summary>
    public const float Near = 38;

    public static readonly Vector3[] Paints =
    [
        new(0.02f, 0.02f, 0.022f), new(0.35f, 0.35f, 0.34f), new(0.03f, 0.05f, 0.08f), new(0.16f, 0.02f, 0.02f), new(0.12f, 0.13f, 0.13f), new(0.22f, 0.2f, 0.16f), new(0.03f, 0.07f, 0.05f)
    ];

    private static readonly Matrix s_origin = Matrix.CreateTranslation(-Coachwork.Origin);

    private readonly Dictionary<VehicleKind, CarView> _views = [];
    private readonly Dictionary<(VehicleKind Kind, int Paint), (Texture2D Image, List<Mesh> Meshes)[]> _blocks = [];
    private readonly Texture2D _white;

    public VehicleView(GraphicsDevice device, string folder)
    {
        _white = new Texture2D(device, 1, 1);
        _white.SetData([Color.White]);
        foreach (var (kind, file) in new[]
                 {
                     (VehicleKind.Taxi, "canyon_75_taxi"), (VehicleKind.Coupe, "exterminator_00"), (VehicleKind.Sedan, "kiri_94_racemod"), (VehicleKind.Police, "exterminator_00_interceptor")
                 })
        {
            var model = GltfModel.Load(Path.Combine(folder, $"{file}_-_low_poly_model.glb"));
            _views[kind] = new CarView(device, model);
            for (var paint = 0; paint < CountPaints(kind); paint++)
            {
                var builder = new PropBuilder();
                // looks to +X, as the pose expects
                builder.AddCar(file, model, new Vector2(Coachwork.Origin.X, Coachwork.Origin.Z), 0, -MathHelper.PiOver2, Paints[paint]);
                _blocks[(kind, paint)] = [.. builder.Groups.Select(group => (group.Image is null ? _white : Images.Load(device, group.Image), group.Mesh.Build(device)))];
            }
        }

        _blocks[(VehicleKind.Bus, 0)] = [(_white, Coachwork.CreateBus().Build(device))];
        for (var paint = 0; paint < Coachwork.Vans.Length; paint++)
        {
            _blocks[(VehicleKind.Van, paint)] = [(_white, Coachwork.CreateVan(Coachwork.Vans[paint]).Build(device))];
        }
    }

    public void DrawNear(Effect effect, Vehicle vehicle, bool hasLights)
    {
        vehicle.Pose.Paint = Paints[vehicle.Paint % Paints.Length];
        _views[vehicle.Kind].Draw(effect, vehicle.Pose, hasLights);
    }

    /// <summary>
    /// Tells if a kind of car has wheels of its own, which turn.
    /// </summary>
    public bool HasWheels(VehicleKind kind)
    {
        return _views.ContainsKey(kind);
    }

    /// <summary>
    /// Draws a car as one block, with the technique that the effect has now.
    /// </summary>
    public void DrawFar(Effect effect, VehicleKind kind, int paint, Matrix world)
    {
        effect.Parameters["World"].SetValue(s_origin * world);
        foreach (var (image, meshes) in _blocks[(kind, paint % CountPaints(kind))])
        {
            effect.Parameters["ColorMap"].SetValue(image);
            effect.CurrentTechnique.Passes[0].Apply();
            foreach (var mesh in meshes)
            {
                mesh.Draw();
            }
        }
    }

    public void Dispose()
    {
        foreach (var view in _views.Values)
        {
            view.Dispose();
        }

        foreach (var mesh in _blocks.Values.SelectMany(block => block).SelectMany(part => part.Meshes))
        {
            mesh.Dispose();
        }

        _white.Dispose();
    }

    private static int CountPaints(VehicleKind kind)
    {
        return kind == VehicleKind.Van ? Coachwork.Vans.Length : kind == VehicleKind.Coupe || kind == VehicleKind.Sedan ? Paints.Length : 1;
    }
}
