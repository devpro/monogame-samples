using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Models;

namespace WindyCity;

/// <summary>
/// Draws the cars of one model: their wheels turn, their bodies lean, and their brake lights work. The model looks to +X.
/// </summary>
public sealed class CarView : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly List<Piece> _pieces = [];
    private readonly Dictionary<string, Texture2D> _images = [];

    public CarView(GraphicsDevice device, GltfModel model)
    {
        _device = device;
        // finds the axle in the middle of each tyre
        var boxes = model.Parts.Where(part => part.Name.Contains("_Wheel", StringComparison.Ordinal) && PropBuilder.FindWheel(part, model) is not null)
            .ToDictionary(part => PropBuilder.FindWheel(part, model)!, part => PropBuilder.GetBox(part, model));
        var centers = boxes.ToDictionary(box => box.Key, box => (box.Value.Min + box.Value.Max) / 2);
        WheelRadius = boxes.Values.Average(box => box.Max.Y - box.Min.Y) / 2;
        foreach (var part in model.Parts)
        {
            var vertices = new VertexBuffer(device, typeof(ModelVertex), part.Vertices.Length, BufferUsage.WriteOnly);
            var indices = new IndexBuffer(device, IndexElementSize.SixteenBits, part.Indices.Length, BufferUsage.WriteOnly);
            vertices.SetData(part.Vertices);
            indices.SetData(part.Indices);
            var wheel = PropBuilder.FindWheel(part, model);
            _pieces.Add(new Piece(
                part, new Mesh(vertices, indices, default), model.RestMatrices[part.Node], wheel, wheel is null ? Vector3.Zero : centers[wheel],
                GetImage(part.Material, part.Image),
                // leaves out the shine of the paint, which is only a fine grain
                part.Coat > 0 ? null : GetImage($"{part.Material} shine", part.Shine)));
        }

        Texture2D? GetImage(string name, byte[]? image)
        {
            return image is null ? null : _images.TryGetValue(name, out var found) ? found : _images[name] = Images.Load(device, image);
        }
    }

    public float WheelRadius { get; }

    public void DrawDepth(Effect effect, CarPose pose)
    {
        foreach (var piece in _pieces.Where(piece => !PropBuilder.IsGlass(piece.Part) && !PropBuilder.IsSticker(piece.Part)))
        {
            effect.Parameters["World"].SetValue(GetWorld(piece, pose));
            effect.CurrentTechnique.Passes[0].Apply();
            piece.Mesh.Draw();
        }
    }

    /// <param name="hasLights">Tells if the car drives with its lamps on.</param>
    public void Draw(Effect effect, CarPose pose, bool hasLights)
    {
        effect.CurrentTechnique = effect.Techniques["Car"];
        _device.BlendState = BlendState.Opaque;
        foreach (var piece in _pieces.Where(piece => !PropBuilder.IsGlass(piece.Part) && !PropBuilder.IsSticker(piece.Part)))
        {
            Draw(effect, piece, pose, hasLights);
        }

        // draws the windows and the badges last, because something is seen through both
        _device.BlendState = BlendState.AlphaBlend;
        _device.DepthStencilState = DepthStencilState.DepthRead;
        foreach (var piece in _pieces.Where(piece => PropBuilder.IsSticker(piece.Part)).Concat(_pieces.Where(piece => PropBuilder.IsGlass(piece.Part))))
        {
            Draw(effect, piece, pose, hasLights);
        }

        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
    }

    public void Dispose()
    {
        foreach (var piece in _pieces)
        {
            piece.Mesh.Dispose();
        }
    }

    private static Matrix GetWorld(Piece piece, CarPose pose)
    {
        if (piece.Wheel is null)
        {
            return piece.Rest * pose.Body;
        }

        // rolls the tyre around its axle, but not the brake that holds it
        var roll = piece.Part.Name.Contains("_Wheel", StringComparison.Ordinal) ? Matrix.CreateRotationZ(piece.Wheel[0] == 'F' ? -pose.FrontRoll : -pose.RearRoll) : Matrix.Identity;
        var steer = piece.Wheel[0] == 'F' ? Matrix.CreateRotationY(-pose.WheelAngle) : Matrix.Identity;
        return piece.Rest * Matrix.CreateTranslation(-piece.Center) * roll * steer * Matrix.CreateTranslation(piece.Center) * pose.World;
    }

    private static void Draw(Effect effect, Piece piece, CarPose pose, bool hasLights)
    {
        var part = piece.Part;
        var isGlass = PropBuilder.IsGlass(part);
        var isPaint = part.Coat > 0 && piece.Image is null;
        var isBrakeLight = part.Name.Contains("Brakelights", StringComparison.OrdinalIgnoreCase) || part.Name.Contains("Taillights", StringComparison.OrdinalIgnoreCase);
        var isLamp = part.Name.Contains("Headlights", StringComparison.OrdinalIgnoreCase);
        // makes the windows darker than the covers of the lamps
        var color = isPaint ? new Vector4(pose.Paint, 1) : isGlass ? isBrakeLight || isLamp ? new Vector4(1, 1, 1, 0.45f) : new Vector4(0.02f, 0.024f, 0.028f, 0.72f) : Vector4.One;
        effect.Parameters["World"].SetValue(GetWorld(piece, pose));
        effect.Parameters["BaseColor"].SetValue(color);
        effect.Parameters["Metallic"].SetValue(isPaint ? 0.35f : piece.Shine is null ? 0 : part.Metallic);
        effect.Parameters["Roughness"].SetValue(isPaint ? 0.32f : piece.Shine is null ? isGlass ? 0.06f : 0.35f : MathF.Max(part.Roughness, 0.06f));
        effect.Parameters["Coat"].SetValue(part.Coat > 0 ? 1 : 0);
        effect.Parameters["Glow"].SetValue(isGlass ? Vector3.Zero : isBrakeLight ? new Vector3(0.7f, 0.05f, 0.04f) * (pose.IsBraking ? 1 : hasLights ? 0.4f : 0.22f) : isLamp ? new Vector3(hasLights ? 0.7f : 0.25f) : Vector3.Zero);
        effect.Parameters["HasMap"].SetValue(piece.Image is null || (isGlass && !isBrakeLight && !isLamp) ? 0f : 1f);
        effect.Parameters["HasShine"].SetValue(piece.Shine is null ? 0f : 1f);
        if (piece.Image is not null)
        {
            effect.Parameters["ColorMap"].SetValue(piece.Image);
        }

        if (piece.Shine is not null)
        {
            effect.Parameters["RoughMap"].SetValue(piece.Shine);
        }

        effect.CurrentTechnique.Passes[0].Apply();
        piece.Mesh.Draw();
    }

    private sealed record Piece(ModelPart Part, Mesh Mesh, Matrix Rest, string? Wheel, Vector3 Center, Texture2D? Image, Texture2D? Shine);
}
