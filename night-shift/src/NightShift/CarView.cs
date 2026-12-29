using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit;
using SampleKit.Drawing;
using SampleKit.Models;

namespace NightShift;

/// <summary>
/// Draws the cars, each with its own paint, wheels that turn and a body that leans on its springs.
/// </summary>
public sealed class CarView(GraphicsDevice device, ModelRenderer models, Func<string, GltfModel> load) : IDisposable
{
    public const float Scale = 4.7f;

    public static readonly IReadOnlyList<(string Name, Color Color)> Paints =
    [
        ("Brick", new Color(196, 74, 66)), ("Night", new Color(60, 92, 156)), ("Pine", new Color(52, 124, 96)), ("Honey", new Color(222, 164, 66)),
        ("Pearl", new Color(214, 212, 206)), ("Coal", new Color(66, 68, 78)), ("Plum", new Color(128, 76, 138)), ("Copper", new Color(190, 112, 70))
    ];

    private readonly Dictionary<(string Model, Color Paint), Texture2D> _paints = [];
    private readonly Dictionary<string, float> _heights = [];
    private readonly Dictionary<string, Vector3> _backs = [];
    private readonly Dictionary<Car, Pose> _poses = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Follows the movement of the wheels and of the brake lights.
    /// </summary>
    public void Update(Car car, float elapsed)
    {
        var pose = GetPose(car);
        pose.Spin = (pose.Spin + (car.Speed / CarSetup.WheelRadius * elapsed)) % MathHelper.TwoPi;
        // goes on and off softly, because a red light that jumps is hard on the eyes
        pose.Brake = MathHelper.Lerp(pose.Brake, car.IsBraking ? 1 : 0, 1 - MathF.Exp(-12 * elapsed));
    }

    public void Forget()
    {
        _poses.Clear();
    }

    public void Draw(Car car, Color paint)
    {
        var pose = GetPose(car);
        Draw(car.Setup.Spec.Model, paint, GetWorld(car), pose.Spin, -car.WheelAngle);
    }

    /// <summary>
    /// Draws a car that no physics moves, for the garage and for the ghost.
    /// </summary>
    public void Draw(string name, Color paint, Matrix world, float spin = 0, float steering = 0)
    {
        var model = load(name);
        var matrices = (Matrix[])model.RestMatrices.Clone();
        for (var i = 0; i < model.Nodes.Count; i++)
        {
            if (model.Nodes[i].Name.Contains("_wheel_"))
            {
                var turn = model.Nodes[i].Name.Contains("_front_") ? steering : 0;
                matrices[i] = Matrix.CreateRotationX(spin) * Matrix.CreateRotationY(turn) * matrices[i];
            }
        }

        // keeps the taxi yellow, whoever drives it
        models.Replacement = name == CarSpec.Cab.Model ? null : GetPaint(model, name, paint);
        models.Draw(model, matrices, Matrix.CreateScale(Scale) * Matrix.CreateTranslation(0, GetHeight(model, name), 0) * world);
        models.Replacement = null;
    }

    /// <summary>
    /// Gets a matrix that turns the front of the model, which is +Z, to the front of a car.
    /// </summary>
    public static Matrix GetPlace(Vector2 position, float heading)
    {
        return Matrix.CreateRotationY(heading + MathHelper.Pi) * Matrix.CreateTranslation(position.X, 0, position.Y);
    }

    public static void DrawShadow(Shapes shapes, Vector2 position, float heading)
    {
        var world = GetPlace(position, heading);
        var (dark, clear) = (Color.Black * (0.42f * (Stage.Current?.SpotShare ?? 1)), Color.Transparent);
        var (inner, outer) = (new Vector2(0.75f, 1.95f), new Vector2(1.3f, 2.5f));
        for (var i = 0; i < 4; i++)
        {
            var (a, b) = (GetCorner(inner, i), GetCorner(inner, i + 1));
            var (c, d) = (GetCorner(outer, i + 1), GetCorner(outer, i));
            shapes.Triangle(a, b, c, dark, dark, clear);
            shapes.Triangle(a, c, d, dark, clear, clear);
        }

        shapes.Quad(GetCorner(inner, 0), GetCorner(inner, 1), GetCorner(inner, 2), GetCorner(inner, 3), dark);

        Vector3 GetCorner(Vector2 size, int corner)
        {
            var place = (corner % 4) switch { 0 => new Vector2(1, 1), 1 => new Vector2(-1, 1), 2 => new Vector2(-1, -1), _ => new Vector2(1, -1) } * size;
            return Vector3.Transform(new Vector3(place.X, 0.03f, place.Y), world);
        }
    }

    /// <summary>
    /// Adds the light of the head lamps on the road, which grows and fades without an edge.
    /// </summary>
    public static void DrawHeadlights(Shapes shapes, Car car)
    {
        var world = GetPlace(car.Position, car.Heading);
        const int rows = 7;
        const int columns = 6;
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var (a, b, c, d) = (Get(row, column), Get(row, column + 1), Get(row + 1, column + 1), Get(row + 1, column));
                shapes.Triangle(a.Place, b.Place, c.Place, a.Color, b.Color, c.Color);
                shapes.Triangle(a.Place, c.Place, d.Place, a.Color, c.Color, d.Color);
            }
        }

        (Vector3 Place, Color Color) Get(int row, int column)
        {
            var (far, side) = (row / (float)rows, (column / (float)columns * 2) - 1);
            var place = new Vector3(side * (0.9f + (far * 5)), 0.04f, 2.1f + (far * 24));
            var strength = MathF.Min(1, far * 5) * MathF.Pow(1 - far, 1.4f) * (1 - (side * side));
            return (Vector3.Transform(place, world), new Color(new Vector3(0.30f, 0.27f, 0.20f) * strength));
        }
    }

    public void DrawLamps(Shapes shapes, Car car)
    {
        var world = GetWorld(car);
        var red = Color.Lerp(new Color(112, 24, 28), new Color(226, 54, 46), GetPose(car).Brake);
        var back = GetBack(car.Setup.Spec.Model) * Scale;
        foreach (var side in new[] { 0.66f, -0.66f })
        {
            Lamp(side, back.Y, back.Z - 0.03f, red);
        }

        void Lamp(float x, float y, float z, Color color)
        {
            Vector3 Get(float right, float up) => Vector3.Transform(new Vector3(x + right, y + up, z), world);
            shapes.Quad(Get(-0.17f, -0.07f), Get(0.17f, -0.07f), Get(0.17f, 0.07f), Get(-0.17f, 0.07f), color);
        }
    }

    public void Dispose()
    {
        foreach (var texture in _paints.Values)
        {
            texture.Dispose();
        }
    }

    private static Matrix GetWorld(Car car)
    {
        // leans out of a corner and dives under the brakes, by a few degrees
        var (roll, dive) = (car.Lean.X * 0.0045f, car.Lean.Y * 0.0035f);
        return Matrix.CreateRotationZ(-roll) * Matrix.CreateRotationX(-dive) * GetPlace(car.Position, car.Heading);
    }

    private Vector3 GetBack(string name)
    {
        if (!_backs.TryGetValue(name, out var back))
        {
            var body = load(name).Parts.Where(part => !part.Name.Contains("_wheel_")).SelectMany(part => part.Vertices);
            _backs[name] = back = new Vector3(0, 0.16f, body.Min(vertex => vertex.Position.Z));
        }

        return back;
    }

    private Pose GetPose(Car car)
    {
        if (!_poses.TryGetValue(car, out var pose))
        {
            _poses[car] = pose = new Pose();
        }

        return pose;
    }

    private float GetHeight(GltfModel model, string name)
    {
        if (!_heights.TryGetValue(name, out var height))
        {
            _heights[name] = height = -Scale * model.Parts.Min(part => part.Vertices.Min(vertex => Vector3.Transform(vertex.Position, model.RestMatrices[part.Node]).Y));
        }

        return height;
    }

    /// <summary>
    /// Paints the body of a car, which is one tile in the image of the pack. The tile keeps its shades.
    /// </summary>
    private Texture2D GetPaint(GltfModel model, string name, Color paint)
    {
        if (_paints.TryGetValue((name, paint), out var texture))
        {
            return texture;
        }

        var source = models.GetTexture(model.Parts[0].Image);
        var pixels = new Color[source.Width * source.Height];
        source.GetData(pixels);
        var (left, top) = name switch { "car_hatchback" => (512, 256), "car_sedan" => (256, 256), _ => (256, 512) };
        for (var y = 0; y < 256; y++)
        {
            var shade = 1.22f - (0.62f * y / 256);
            for (var x = 0; x < 128; x++)
            {
                pixels[((top + y) * source.Width) + left + x] = new Color(paint.ToVector3() * shade);
            }
        }

        texture = new Texture2D(device, source.Width, source.Height);
        texture.SetData(pixels);
        _paints[(name, paint)] = texture;
        return texture;
    }

    private sealed class Pose
    {
        public float Spin { get; set; }

        public float Brake { get; set; }
    }
}
