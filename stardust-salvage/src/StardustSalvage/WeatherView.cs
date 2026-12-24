using Microsoft.Xna.Framework;
using SampleKit;

namespace StardustSalvage;

/// <summary>
/// Draws the weather of a world: the water, the rain, the snow, the wind and the glow of a storm.
/// Each part moves slowly and stays faint, because strong light and flicker are hard on the eyes.
/// </summary>
public sealed class WeatherView(Zone zone, Shapes shapes)
{
    private const float GlowPause = 11;

    private readonly (Vector3 Place, Color Color)[,] _water = new (Vector3, Color)[61, 61];

    /// <summary>
    /// Draws the water, which must come before the other soft lights.
    /// </summary>
    public void DrawWater(Vector3 camera, float time)
    {
        if (zone.Water is not { } water)
        {
            return;
        }

        const float cell = 9;
        var look = zone.Look;
        // ends where the fog hides the water
        var half = Math.Min(30, (int)(look.FogEnd / cell) + 2);
        var first = new Vector2(MathF.Floor(camera.X / cell), MathF.Floor(camera.Z / cell));
        // computes each point once, because four squares share it
        for (var x = -half; x <= half; x++)
        {
            for (var z = -half; z <= half; z++)
            {
                var point = GetPoint(x, z);
                _water[x + half, z + half] = (point, GetColor(point));
            }
        }

        for (var x = 0; x < half * 2; x++)
        {
            for (var z = 0; z < half * 2; z++)
            {
                var (a, b, c, d) = (_water[x, z], _water[x + 1, z], _water[x + 1, z + 1], _water[x, z + 1]);
                shapes.Triangle(a.Place, b.Place, c.Place, a.Color, b.Color, c.Color);
                shapes.Triangle(a.Place, c.Place, d.Place, a.Color, c.Color, d.Color);
            }
        }

        Vector3 GetPoint(int x, int z)
        {
            var place = (first + new Vector2(x, z)) * cell;
            return new Vector3(place.X, zone.WaterLevel + (0.07f * MathF.Sin((time * 0.8f) + (place.X * 0.31f) + (place.Y * 0.23f))), place.Y);
        }

        Color GetColor(Vector3 point)
        {
            var distance = Vector3.Distance(point, camera);
            var away = MathHelper.Clamp((distance - look.FogStart) / (MathF.Min(look.FogEnd, half * cell) - look.FogStart), 0, 1);
            var wave = 1 + (0.09f * MathF.Sin((point.X * 0.19f) + (time * 0.5f)) * MathF.Sin((point.Z * 0.23f) - (time * 0.4f)));
            var tint = Vector3.Lerp(water.Color.ToVector3() * wave, look.Horizon.ToVector3(), away);
            // hides the ground more when the eye is low, as real water does
            var strength = MathHelper.Lerp(0.72f, 1, MathF.Max(away, MathHelper.Clamp(distance / 90, 0, 0.85f)));
            return new Color(tint) * strength;
        }
    }

    public void Draw(Vector3 camera, Matrix view, float time)
    {
        var right = new Vector3(view.M11, view.M21, view.M31);
        var up = new Vector3(view.M12, view.M22, view.M32);
        DrawWinds(right, time);
        switch (zone.Weather)
        {
            case Weather.Rain:
                DrawRain(camera, right, time, 460, new Vector3(0.6f, -15, 0.4f), 0.4f);
                break;
            case Weather.Storm:
                DrawRain(camera, right, time, 340, new Vector3(6, -15, 1.5f), 0.3f);
                DrawGlow(camera, right, up, time);
                break;
            case Weather.Snow:
                DrawFlakes(camera, right, up, time);
                break;
            case Weather.Night:
                DrawFireflies(camera, right, up, time);
                break;
            case Weather.Lanterns:
                DrawLanterns(camera, right, up, time);
                break;
            case Weather.Embers:
                DrawEmbers(camera, right, up, time);
                break;
        }
    }

    private static Vector3 GetSeed(int index)
    {
        return new Vector3(Get(12.9898f), Get(78.233f), Get(37.719f));

        float Get(float factor)
        {
            var value = MathF.Sin((index + 1) * factor) * 4375.85f;
            return value - MathF.Floor(value);
        }
    }

    /// <summary>
    /// Keeps a thing that moves inside a box around the camera. It stays in its place when only the camera moves.
    /// </summary>
    private static Vector3 Wrap(Vector3 place, Vector3 camera, float size)
    {
        return new Vector3(Keep(place.X, camera.X), Keep(place.Y, camera.Y), Keep(place.Z, camera.Z));

        float Keep(float value, float center)
        {
            var from = value - center + (size / 2);
            return center - (size / 2) + (from - (MathF.Floor(from / size) * size));
        }
    }

    private void DrawRain(Vector3 camera, Vector3 right, float time, int count, Vector3 speed, float strength)
    {
        const float size = 34;
        var color = Color.Lerp(zone.Look.Horizon, new Color(206, 216, 224), 0.5f);
        var tail = speed * 0.055f;
        for (var i = 0; i < count; i++)
        {
            var seed = GetSeed(i);
            var place = Wrap((seed * size) + (speed * (time * (0.85f + (0.3f * seed.X)))), camera, size);
            // leaves out the drops right before the eye, which would look like bars
            var distance = Vector3.Distance(place, camera);
            if (distance < 2.5f || place.Y < zone.GetFloor(place + new Vector3(0, 0.4f, 0)))
            {
                continue;
            }

            var side = right * (0.008f + (distance * 0.0009f));
            var tint = color * (strength * (1 - (distance / size)));
            shapes.Triangle(place - side, place + side, place - tail, tint, tint, Color.Transparent);
        }
    }

    private void DrawFlakes(Vector3 camera, Vector3 right, Vector3 up, float time)
    {
        const float size = 36;
        for (var i = 0; i < 420; i++)
        {
            var seed = GetSeed(i);
            var swing = new Vector3(MathF.Sin((time * 0.7f) + (seed.X * 9)), 0, MathF.Cos((time * 0.6f) + (seed.Y * 9))) * 0.8f;
            var place = Wrap((seed * size) + (new Vector3(0.9f, -1.6f - seed.Z, 0.3f) * time) + swing, camera, size);
            var distance = Vector3.Distance(place, camera);
            if (distance > 2 && distance < size / 2)
            {
                var width = 0.035f + (0.035f * seed.Y);
                shapes.Disc(place, right * width, up * width, new Color(226, 230, 238) * (0.75f * (1 - (distance / size * 1.6f))), Color.Transparent);
            }
        }
    }

    private void DrawFireflies(Vector3 camera, Vector3 right, Vector3 up, float time)
    {
        const float size = 44;
        for (var i = 0; i < 90; i++)
        {
            var seed = GetSeed(i);
            var place = seed * size;
            place += new Vector3(MathF.Sin((time * 0.3f) + (seed.Y * 20)), 0, MathF.Cos((time * 0.27f) + (seed.X * 20))) * 2.4f;
            place = Wrap(place, camera, size);
            var ground = zone.GetGround(place.X, place.Z);
            if (float.IsInfinity(ground))
            {
                continue;
            }

            place.Y = ground + 0.6f + (seed.Y * 2.6f) + (0.4f * MathF.Sin((time * 0.5f) + (seed.Z * 12)));
            // fades a firefly near the eye, where it would look like a lamp
            var near = MathHelper.Clamp((Vector3.Distance(place, camera) - 5) / 4, 0, 1);
            var strength = near * (0.4f + (0.25f * MathF.Sin((time * 0.8f) + (seed.Z * 20))));
            shapes.Disc(place, right * 0.2f, up * 0.2f, new Color(216, 220, 130) * (strength * 0.5f), Color.Transparent);
            shapes.Disc(place, right * 0.05f, up * 0.05f, new Color(232, 230, 170) * strength, new Color(216, 220, 130) * (strength * 0.4f));
        }
    }

    /// <summary>
    /// Lets paper lanterns float over the fair. They move slowly, and their light never changes.
    /// </summary>
    private void DrawLanterns(Vector3 camera, Vector3 right, Vector3 up, float time)
    {
        const float size = 90;
        for (var i = 0; i < 46; i++)
        {
            var seed = GetSeed(i);
            var place = Wrap((seed * size) + new Vector3(time * 0.35f, 0, MathF.Sin((time * 0.1f) + (seed.X * 9)) * 2), camera, size);
            place.Y = camera.Y + 5 + (seed.Y * 20) + (0.6f * MathF.Sin((time * 0.3f) + (seed.Z * 12)));
            // fades at the border of the box, where a lantern comes and goes
            var away = Vector2.Distance(new Vector2(place.X, place.Z), new Vector2(camera.X, camera.Z));
            var strength = MathHelper.Clamp((44 - away) / 12, 0, 1) * MathHelper.Clamp((away - 6) / 4, 0, 1);
            var color = i % 3 == 0 ? new Color(226, 140, 120) : new Color(236, 184, 112);
            shapes.Disc(place, right * 1.3f, up * 1.3f, color * (strength * 0.22f), Color.Transparent);
            shapes.Disc(place, right * 0.26f, up * 0.36f, color * (strength * 0.9f), color * (strength * 0.65f));
        }
    }

    /// <summary>
    /// Lets small embers rise from the lava, faint and slow.
    /// </summary>
    private void DrawEmbers(Vector3 camera, Vector3 right, Vector3 up, float time)
    {
        const float size = 40;
        for (var i = 0; i < 170; i++)
        {
            var seed = GetSeed(i);
            var swing = new Vector3(MathF.Sin((time * 0.5f) + (seed.X * 9)), 0, MathF.Cos((time * 0.4f) + (seed.Y * 9))) * 1.1f;
            var place = Wrap((seed * size) + (new Vector3(0.5f, 0.7f + (seed.Z * 0.6f), 0.2f) * time) + swing, camera, size);
            var distance = Vector3.Distance(place, camera);
            if (distance > 3 && distance < size / 2)
            {
                var strength = 0.6f * (1 - (distance / size * 2));
                shapes.Disc(place, right * 0.12f, up * 0.12f, new Color(226, 134, 74) * (strength * 0.4f), Color.Transparent);
                shapes.Disc(place, right * 0.035f, up * 0.035f, new Color(238, 176, 116) * strength, new Color(226, 134, 74) * (strength * 0.5f));
            }
        }
    }

    /// <summary>
    /// Lets a far cloud glow and fade over several seconds. A real lightning would flash, which must never happen here.
    /// </summary>
    private void DrawGlow(Vector3 camera, Vector3 right, Vector3 up, float time)
    {
        for (var i = 0; i < 2; i++)
        {
            var now = (time / GlowPause) + (i * 0.5f);
            var amount = now - MathF.Floor(now);
            var strength = MathF.Pow(MathF.Sin(amount * MathHelper.Pi), 2) * 0.2f;
            var seed = GetSeed((int)MathF.Floor(now) + (i * 40));
            var angle = seed.X * MathHelper.TwoPi;
            var place = camera + (new Vector3(MathF.Sin(angle), 0.08f + (0.2f * seed.Y), MathF.Cos(angle)) * 230);
            shapes.Disc(place, right * 90, up * 50, new Color(150, 160, 206) * strength, Color.Transparent);
        }
    }

    private void DrawWinds(Vector3 right, float time)
    {
        var color = Color.Lerp(zone.Look.Accent, new Color(224, 230, 238), 0.5f);
        foreach (var wind in zone.Winds)
        {
            var (min, max) = (wind.Box.Min, wind.Box.Max);
            var height = max.Y - min.Y;
            for (var i = 0; i < 46; i++)
            {
                var seed = GetSeed(i);
                var rise = (seed.Y + (time * wind.Speed * (0.5f + (0.3f * seed.X)) / height)) % 1;
                // turns slowly around the middle, like a real column of air
                var angle = (seed.X * MathHelper.TwoPi) + (time * 0.5f) + (rise * 1.5f);
                var radius = MathF.Sqrt(seed.Z);
                var place = new Vector3(
                    ((min.X + max.X) / 2) + (MathF.Cos(angle) * radius * (max.X - min.X) / 2), min.Y + (rise * height), ((min.Z + max.Z) / 2) + (MathF.Sin(angle) * radius * (max.Z - min.Z) / 2));
                var tint = color * (0.42f * MathF.Sin(rise * MathHelper.Pi));
                var tail = new Vector3(0, 1.9f, 0);
                shapes.Triangle(place - (right * 0.05f), place + (right * 0.05f), place - tail, tint, tint, Color.Transparent);
                shapes.Triangle(place - (right * 0.05f), place + (right * 0.05f), place + (tail * 0.4f), tint, tint, Color.Transparent);
            }
        }
    }
}
