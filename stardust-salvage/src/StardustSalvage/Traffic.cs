using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StardustSalvage;

/// <summary>
/// Draws the ships that cross the sky, far from the hero.
/// </summary>
public sealed class Traffic : IDisposable
{
    private const float Reach = 190;

    private static readonly string[] s_models = ["spaceCraft1", "spaceCraft3", "spaceCraft5", "spaceCraft6"];

    private readonly List<ColorMesh> _ships = [];
    private readonly List<(int Ship, float Angle, float Side, float Height, float Speed, float Start, float Size)> _lanes = [];

    public Traffic(GraphicsDevice device, Zone zone, string folder, int seed)
    {
        var toSun = -Vector3.Normalize(zone.Look.SunWay);
        foreach (var name in s_models)
        {
            var mesh = new ColorMesh(device);
            foreach (var face in PropModel.Load(folder, name).Faces)
            {
                var normal = Vector3.Normalize(Vector3.Cross(face.B - face.A, face.C - face.A));
                var light = zone.Look.Ambient + (zone.Look.Sun * MathF.Max(0, Vector3.Dot(normal, toSun)));
                mesh.Add(face.A, face.B, face.C, new Color(Vector3.Lerp(face.Color, zone.Look.Horizon.ToVector3(), 0.25f) * light));
            }

            mesh.Close();
            mesh.SetFog(zone.Look.Horizon, zone.Look.FogStart * 1.4f, MathF.Max(260, zone.Look.FogEnd * 1.5f));
            _ships.Add(mesh);
        }

        var random = new Random(seed);
        for (var i = 0; i < 9; i++)
        {
            // uses few directions, so that the ships look like traffic
            _lanes.Add((random.Next(s_models.Length), (i % 3 * 1.9f) + 0.4f, ((random.NextSingle() * 2) - 1) * 90, 34 + (34 * random.NextSingle()), 9 + (9 * random.NextSingle()), random.NextSingle() * Reach * 2, 0.35f + (0.3f * random.NextSingle())));
        }
    }

    public void Draw(Matrix view, Matrix projection, Vector3 camera, float time)
    {
        foreach (var (ship, angle, side, height, speed, start, size) in _lanes)
        {
            var way = new Vector3(-MathF.Sin(angle), 0, -MathF.Cos(angle));
            var along = ((start + (time * speed)) % (Reach * 2)) - Reach;
            var place = new Vector3(camera.X, 0, camera.Z) + (way * along) + (new Vector3(way.Z, 0, -way.X) * side) + new Vector3(0, height + MathF.Max(0, camera.Y * 0.8f), 0);
            // grows from nothing at the end of its lane, where the fog is not thick enough to hide it
            var shown = MathHelper.Clamp((Reach - MathF.Abs(along)) / 30, 0, 1);
            _ships[ship].Draw(Matrix.CreateScale(size * shown) * Matrix.CreateRotationY(angle) * Matrix.CreateTranslation(place), view, projection, DepthStencilState.Default);
        }
    }

    public void Dispose()
    {
        foreach (var ship in _ships)
        {
            ship.Dispose();
        }
    }
}
