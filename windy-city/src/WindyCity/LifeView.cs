using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit;

namespace WindyCity;

/// <summary>
/// Draws the life of the city: cars, people, boats, birds, lights and steam.
/// </summary>
public sealed class LifeView(GraphicsDevice device, string assets) : IDisposable
{
    private const float FarthestParked = 170;
    private const float FarthestPerson = 130;

    private static readonly Matrix s_origin = Matrix.CreateTranslation(-Coachwork.Origin);

    private readonly VehicleView _vehicles = new(device, Path.Combine(assets, "Car"));
    private readonly PeopleView _people = new(device, Path.Combine(assets, "People"));
    private readonly List<Mesh> _boat = Coachwork.CreateBoat().Build(device);

    /// <summary>
    /// Draws the shadows close to the player.
    /// </summary>
    public void DrawDepth(Effect effect, CityLife life, Vector2 focus, BoundingFrustum frustum)
    {
        const float reach = 45 * 45;
        effect.CurrentTechnique = effect.Techniques["Depth"];
        foreach (var vehicle in life.Traffic.Vehicles.Where(vehicle => Vector2.DistanceSquared(vehicle.Position, focus) < reach && IsSeen(frustum, vehicle)))
        {
            _vehicles.DrawFar(effect, vehicle.Kind, vehicle.Paint, vehicle.Pose.World);
        }

        foreach (var car in life.FindParked(focus).Where(car => Vector2.DistanceSquared(car.Position, focus) < reach && IsSeen(frustum, car)))
        {
            _vehicles.DrawFar(effect, car.Kind, car.Paint, car.World);
        }

        effect.CurrentTechnique = effect.Techniques["PersonDepth"];
        DrawPeople(effect, life, focus, frustum, 35);
    }

    /// <summary>
    /// Draws all but the near cars, whose windows come last.
    /// </summary>
    public void Draw(Effect effect, CityLife life, Vector2 eye, BoundingFrustum frustum, Texture2D white)
    {
        effect.CurrentTechnique = effect.Techniques["Prop"];
        foreach (var vehicle in life.Traffic.Vehicles.Where(vehicle => !IsNear(vehicle, eye) && IsSeen(frustum, vehicle)))
        {
            _vehicles.DrawFar(effect, vehicle.Kind, vehicle.Paint, vehicle.Pose.Body);
        }

        foreach (var car in life.FindParked(eye).Where(car => Vector2.DistanceSquared(car.Position, eye) < FarthestParked * FarthestParked && IsSeen(frustum, car)))
        {
            _vehicles.DrawFar(effect, car.Kind, car.Paint, car.World);
        }

        effect.Parameters["ColorMap"].SetValue(white);
        foreach (var (place, heading) in life.Boats.All.Where(boat => frustum.Intersects(new BoundingSphere(MeshBuilder.At(boat.Position), 14))))
        {
            effect.Parameters["World"].SetValue(s_origin * Matrix.CreateRotationY(MathHelper.PiOver2 + heading) * Matrix.CreateTranslation(MeshBuilder.At(place, CityBuilder.WaterLevel)));
            effect.CurrentTechnique.Passes[0].Apply();
            _boat.ForEach(mesh => mesh.Draw());
        }

        effect.CurrentTechnique = effect.Techniques["Person"];
        DrawPeople(effect, life, eye, frustum, FarthestPerson);
    }

    public void DrawNear(Effect effect, CityLife life, Vector2 eye, BoundingFrustum frustum, bool hasLights)
    {
        foreach (var vehicle in life.Traffic.Vehicles.Where(vehicle => IsNear(vehicle, eye) && IsSeen(frustum, vehicle)).OrderByDescending(vehicle => Vector2.DistanceSquared(vehicle.Position, eye)))
        {
            _vehicles.DrawNear(effect, vehicle, hasLights);
        }
    }

    /// <summary>
    /// Draws the soft shade under everything, the lamps, the birds and the steam.
    /// </summary>
    public void DrawLights(Shapes shapes, CityLife life, Weather weather, Vector3 eye, BoundingFrustum frustum, float time)
    {
        var place = new Vector2(eye.X, eye.Z);
        foreach (var vehicle in life.Traffic.Vehicles.Where(vehicle => IsSeen(frustum, vehicle)))
        {
            Shade(vehicle.Position, vehicle.Body.Forward, vehicle.Kind.HalfLength, vehicle.Kind == VehicleKind.Bus ? 1.6f : 1.25f, 0);
            DrawLamps(vehicle, IsNear(vehicle, place));
        }

        foreach (var car in life.FindParked(place).Where(car => Vector2.DistanceSquared(car.Position, place) < FarthestParked * FarthestParked && IsSeen(frustum, car)))
        {
            Shade(car.Position, Car.GetForward(car.Heading), car.Kind.HalfLength, 1.25f, car.Height);
        }

        foreach (var person in life.Crowd.People.Where(person => Vector2.DistanceSquared(person.Position, place) < 60 * 60 && IsSeen(frustum, person)))
        {
            shapes.Disc(MeshBuilder.At(person.Position, life.GetHeight(person.Position) + 0.025f), 0.42f, Color.Black * 0.42f, Color.Transparent);
        }

        foreach (var (signal, junction) in life.FindSignals(place).Where(signal => frustum.Contains(signal.Signal.Top) != ContainmentType.Disjoint))
        {
            var color = life.GetLight(signal, junction);
            var right = MeshBuilder.At(new Vector2(-signal.Direction.Y, signal.Direction.X)) * 0.15f;
            var lamp = signal.Top - new Vector3(0, color == LightColor.Red ? 0 : color == LightColor.Yellow ? 0.37f : 0.74f, 0) - (MeshBuilder.At(signal.Direction) * 0.02f);
            var light = color switch { LightColor.Red => new Color(206, 62, 52), LightColor.Yellow => new Color(214, 160, 66), _ => new Color(86, 200, 146) };
            shapes.Disc(lamp, right, new Vector3(0, 0.15f, 0), light, light);
        }

        DrawBirds(shapes, weather, eye, time);
        DrawSteam(shapes, life, weather, eye, time);

        void Shade(Vector2 middle, Vector2 forward, float half, float width, float height)
        {
            var side = new Vector2(-forward.Y, forward.X);
            shapes.Disc(MeshBuilder.At(middle, height + 0.03f), MeshBuilder.At(side * width), MeshBuilder.At(forward * (half + 0.35f)), Color.Black * 0.8f, Color.Transparent);
        }

        void DrawLamps(Vehicle vehicle, bool isNear)
        {
            var (forward, half) = (vehicle.Pose.Forward, vehicle.Kind.HalfLength);
            var right = Vector3.Cross(forward, Vector3.Up);
            var isBig = vehicle.Kind == VehicleKind.Bus || vehicle.Kind == VehicleKind.Van;
            if (weather.HasLights)
            {
                // lies flat and soft on the road, so that a car that comes never dazzles
                shapes.Disc(vehicle.Pose.Place + (forward * (half + 5.5f)) + new Vector3(0, 0.035f, 0), right * 2.3f, forward * 5.5f, new Color(46, 42, 34, 0) * (weather.IsNight ? 1 : 0.35f), Color.Transparent);
            }

            if (isNear)
            {
                return;
            }

            foreach (var side in new[] { -1, 1 })
            {
                var aside = right * side * (isBig ? 0.85f : 0.68f);
                if (weather.HasLights)
                {
                    Glow(vehicle.Pose.Place + (forward * (half + 0.06f)) + aside, isBig ? 0.8f : 0.68f, new Color(226, 220, 200), 0.12f);
                }

                if (weather.HasLights || vehicle.Pose.IsBraking)
                {
                    Glow(vehicle.Pose.Place - (forward * (half + 0.03f)) + aside, isBig ? 0.98f : 0.8f, vehicle.Pose.IsBraking ? new Color(206, 48, 42) : new Color(128, 32, 28), 0.1f);
                }
            }

            void Glow(Vector3 lamp, float height, Color color, float size)
            {
                shapes.Disc(lamp + new Vector3(0, height, 0), right * size, new Vector3(0, size, 0), color, color);
            }
        }
    }

    public void Dispose()
    {
        _vehicles.Dispose();
        _people.Dispose();
        _boat.ForEach(mesh => mesh.Dispose());
    }

    /// <summary>
    /// Lets a few gulls circle over the streets. Each square of the city has its own ones.
    /// </summary>
    private static void DrawBirds(Shapes shapes, Weather weather, Vector3 eye, float time)
    {
        const float cell = 220;
        if (weather.IsNight || weather.Sky is Sky.Rain or Sky.Snow)
        {
            return;
        }

        var color = new Color(new Vector3(0.66f, 0.68f, 0.7f) * (0.4f + (0.6f * weather.Daylight)));
        for (var i = 0; i < 9; i++)
        {
            var (x, z) = (MathF.Floor(eye.X / cell) + (i % 3) - 1, MathF.Floor(eye.Z / cell) + (i / 3) - 1);
            var middle = new Vector3((x + 0.5f) * cell, 38 + (MathF.Abs((x * 7) + (z * 13)) % 5 * 6), (z + 0.5f) * cell);
            for (var bird = 0; bird < 4; bird++)
            {
                var angle = (time * 0.24f) + (bird * 0.5f) + x + (z * 2);
                var reach = 26 + (bird * 5);
                var place = middle + new Vector3(MathF.Cos(angle) * reach, (bird * 1.6f) + (MathF.Sin((time * 0.5f) + bird) * 2), MathF.Sin(angle) * reach);
                var forward = new Vector3(-MathF.Sin(angle), 0, MathF.Cos(angle));
                var side = Vector3.Cross(forward, Vector3.Up);
                // beats the wings for a while, then glides
                var beat = MathF.Sin((time * 7) + bird) * MathHelper.Clamp(MathF.Sin((time * 0.6f) + (bird * 2)) * 2, 0, 1) * 0.32f;
                foreach (var wing in new[] { -1, 1 })
                {
                    var tip = place + (side * wing * 0.75f) + new Vector3(0, 0.12f + beat, 0) - (forward * 0.12f);
                    shapes.Triangle(place + (forward * 0.2f), tip, place - (forward * 0.18f), color);
                }

                shapes.Triangle(place + (forward * 0.38f), place - (forward * 0.36f) + (side * 0.1f), place - (forward * 0.36f) - (side * 0.1f), color);
            }
        }
    }

    /// <summary>
    /// Lets steam rise from the covers in the road, as on a cold morning. It stays thin, so that it never hides a car.
    /// </summary>
    private static void DrawSteam(Shapes shapes, CityLife life, Weather weather, Vector3 eye, float time)
    {
        var light = 0.22f + (0.78f * weather.Daylight);
        var place = new Vector2(eye.X, eye.Z);
        foreach (var vent in life.FindVents(place).Where(vent => Vector2.DistanceSquared(vent, place) < 120 * 120).OrderByDescending(vent => Vector2.DistanceSquared(vent, place)))
        {
            var toEye = Vector3.Normalize(eye - MeshBuilder.At(vent, eye.Y));
            var right = Vector3.Cross(Vector3.Up, toEye);
            shapes.Disc(MeshBuilder.At(vent, 0.024f), 0.42f, new Color(new Vector3(0.17f, 0.165f, 0.16f) * light), new Color(new Vector3(0.12f, 0.118f, 0.115f) * light));
            for (var i = 0; i < 9; i++)
            {
                var age = ((time * 0.16f) + (i / 9f) + (vent.X * 0.1f)) % 1;
                age = age < 0 ? age + 1 : age;
                var sway = new Vector3(MathF.Sin((i * 2.4f) + (time * 0.3f)) * 0.25f, 0, 0) + (new Vector3(0.9f, 0, 0.4f) * age * age);
                var middle = MeshBuilder.At(vent, 0.15f + (age * 3.4f)) + sway;
                var size = 0.28f + (age * 1.15f);
                var strength = 0.34f * MathF.Min(1, age * 6) * (1 - age) * MathHelper.Clamp((Vector3.Distance(middle, eye) - 3) / 5, 0, 1);
                shapes.Disc(middle, right * size, Vector3.Up * size, new Color(new Vector3(0.74f, 0.76f, 0.78f) * light) * strength, Color.Transparent);
            }
        }
    }

    private static bool IsSeen(BoundingFrustum frustum, Vehicle vehicle)
    {
        return frustum.Intersects(new BoundingSphere(vehicle.Pose.Place + Vector3.Up, vehicle.Kind.HalfLength + 0.7f));
    }

    private static bool IsSeen(BoundingFrustum frustum, ParkedCar car)
    {
        return frustum.Intersects(new BoundingSphere(MeshBuilder.At(car.Position, 1), 3));
    }

    private static bool IsSeen(BoundingFrustum frustum, Person person)
    {
        return frustum.Intersects(new BoundingSphere(MeshBuilder.At(person.Position, 1), 1.1f));
    }

    private bool IsNear(Vehicle vehicle, Vector2 eye)
    {
        return _vehicles.HasWheels(vehicle.Kind) && Vector2.DistanceSquared(vehicle.Position, eye) < VehicleView.Near * VehicleView.Near;
    }

    private void DrawPeople(Effect effect, CityLife life, Vector2 center, BoundingFrustum frustum, float reach)
    {
        foreach (var person in life.Crowd.People.Where(person => Vector2.DistanceSquared(person.Position, center) < reach * reach && IsSeen(frustum, person)))
        {
            _people.Draw(effect, person, life.GetHeight(person.Position));
        }
    }
}
