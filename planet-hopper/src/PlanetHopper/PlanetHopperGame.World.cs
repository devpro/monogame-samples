using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit.Drawing;

namespace PlanetHopper;

/// <summary>
/// Draws what belongs to the worlds: the water, the light and the things that move by themselves.
/// </summary>
public sealed partial class PlanetHopperGame
{
    private static readonly Color s_amber = new(214, 156, 88);
    private static readonly Color s_blue = new(104, 144, 208);

    /// <summary>
    /// Tells if the ground must throw no shadow: the water spreads the light, so the cliffs give no hard border.
    /// </summary>
    private bool IsUnderCliffs => Stage.IsShadow && _adventure.Course.Gorge is not null;

    private Sky GetSky()
    {
        var planet = _adventure.Planet;
        if (IsUnderWater && planet.Water is { } water)
        {
            return new Sky(water, new Color(water.ToVector3() * 1.5f)) { SunWay = -s_sunWay, Time = _time };
        }

        return new Sky(planet.SkyLow, planet.SkyTop)
        {
            Light = new Color(96, 70, 62),
            SunWay = -s_sunWay,
            CloudColor = Color.Lerp(planet.SkyLow, new Color(210, 180, 200), 0.4f),
            Clouds = 0.3f,
            Stars = 0.8f,
            Mist = 0.35f,
            Time = _time
        };
    }

    private Fog GetFog()
    {
        if (!IsUnderWater || _adventure.Planet.Water is not { } water)
        {
            return new Fog(_adventure.Planet.SkyLow, FogStart, FogEnd);
        }

        // is darker where the lantern is the only light, but never black
        return _adventure.Level.Kind == LevelKind.DarkLantern
            ? new Fog(new Color(water.ToVector3() * 0.55f), 5, 50)
            : new Fog(water, 4, 66);
    }

    /// <summary>
    /// Makes the meshes of a new level, which need the graphics card.
    /// </summary>
    private void PrepareLevel()
    {
        _flora ??= new Flora(_adventure.Course, _adventure.Planet.Kind);
        if (_water is null && _adventure.Planet.Sea is { } sea)
        {
            _water = new WaterView(GraphicsDevice, _adventure.Course, sea);
        }
    }

    /// <summary>
    /// Tells if the mist does not hide a model, which saves the work of drawing it.
    /// </summary>
    private bool IsNear(Piece piece)
    {
        return Vector3.Distance(piece.Position, ViewPosition) < GetFog().End + 12;
    }

    private IEnumerable<Vector3> GetLamps()
    {
        return _adventure.Course.Pieces.Where(piece => piece.Model == "space/lights").Select(piece => piece.Position + new Vector3(0, 1.5f, 0));
    }

    private void DrawWater(Matrix view, Matrix projection, Sky sky, Fog fog)
    {
        if (_water is null)
        {
            return;
        }

        var course = _adventure.Course;
        if (course.Gorge is not null)
        {
            _water.DrawBed(view, projection, sky, fog, [.. GetLamps().OrderBy(lamp => Vector3.DistanceSquared(lamp, _adventure.Hero.Position)).Take(4)]);
        }

        // lets the light through, because the surface would throw a shadow on everything under it
        if (!Stage.IsShadow)
        {
            _water.DrawSurface(view, projection, sky, fog, course.Surface ?? course.SeaLevel + 0.1f);
        }
    }

    /// <summary>
    /// Draws the things that a level holds, such as geysers, bells and moon stones.
    /// </summary>
    private void DrawThings()
    {
        var course = _adventure.Course;
        foreach (var geyser in course.Geysers)
        {
            DrawGeyser(geyser);
        }

        foreach (var stone in course.MoonStones)
        {
            // stays as a thin frame while the other moon shines, so that the way is always seen
            var color = stone.IsAmber ? s_amber : s_blue;
            var center = stone.Top - new Vector3(0, MoonStone.Thickness / 2, 0);
            if (stone.IsSolid)
            {
                Shapes.Box(center, new Vector3(MoonStone.HalfWidth * 2, MoonStone.Thickness, MoonStone.HalfWidth * 2), color);
                Shapes.Box(center + new Vector3(0, 0.02f, 0), new Vector3(MoonStone.HalfWidth * 1.5f, MoonStone.Thickness, MoonStone.HalfWidth * 1.5f), Color.Lerp(color, Color.White, 0.18f));
                continue;
            }

            for (var side = -1; side <= 1; side += 2)
            {
                var edge = MoonStone.HalfWidth - 0.08f;
                Shapes.Box(center + new Vector3(side * edge, 0, 0), new Vector3(0.14f, 0.14f, edge * 2), color);
                Shapes.Box(center + new Vector3(0, 0, side * edge), new Vector3(edge * 2, 0.14f, 0.14f), color);
            }
        }

        foreach (var ball in course.Snowballs)
        {
            var world = Matrix.CreateScale(ball.Size) * Matrix.CreateRotationX(ball.Turn) * Matrix.CreateTranslation(ball.Position);
            _facets.Ball(world, Vector3.Zero, new Vector3(Snowball.Radius), new Color(196, 203, 218));
            _facets.Ball(world, new Vector3(0.2f, 0.5f, 0.3f), new Vector3(0.4f), new Color(176, 186, 206));
            _facets.Ball(world, new Vector3(-0.3f, -0.4f, -0.35f), new Vector3(0.42f), new Color(178, 188, 208));
        }

        foreach (var bell in course.Bells)
        {
            DrawBell(bell);
        }

        foreach (var gate in course.Gates)
        {
            // is a fence of shells, which lets the light of the next place through
            for (var i = 0; i < 6; i++)
            {
                var x = (i * 0.72f) - 1.8f;
                _facets.Bar(Matrix.CreateTranslation(gate.Top), new Vector3(x, -Gate.Height, 0), new Vector3(x, 0, 0), 0.26f, new Color(178, 138, 104));
                _facets.Ball(Matrix.CreateTranslation(gate.Top), new Vector3(x, -Gate.Height / 2, 0), new Vector3(0.27f, 0.36f, 0.27f), new Color(208, 176, 146));
            }

            Shapes.Box(gate.Top - new Vector3(0, 0.6f, 0), new Vector3(Gate.Width, 0.3f, 0.4f), new Color(150, 112, 92));
            Shapes.Box(gate.Top - new Vector3(0, Gate.Height - 0.6f, 0), new Vector3(Gate.Width, 0.3f, 0.4f), new Color(150, 112, 92));
        }
    }

    private void DrawGeyser(Geyser geyser)
    {
        var world = Matrix.CreateTranslation(geyser.Position);
        for (var i = 0; i < 10; i++)
        {
            var angle = i * MathHelper.TwoPi / 10;
            var place = new Vector3(MathF.Cos(angle), 0.05f, MathF.Sin(angle)) * new Vector3(1.35f, 1, 1.35f);
            _facets.Ball(world, place, new Vector3(0.38f, 0.22f, 0.38f), i % 2 == 0 ? new Color(150, 104, 78) : new Color(178, 134, 100));
        }

        // swells before it blows, which tells when to step in
        _facets.Ball(world, Vector3.Zero, new Vector3(1.05f, 0.08f + (geyser.Warning * 0.35f), 1.05f), new Color(98, 156, 164));
        for (var i = 0; i < 5 && geyser.Warning > 0; i++)
        {
            var angle = i * 2.4f;
            var rise = ((_time * 1.6f) + (i * 0.2f)) % 1;
            var place = new Vector3(MathF.Cos(angle) * 0.55f, 0.2f + (rise * 0.7f), MathF.Sin(angle) * 0.55f);
            _facets.Ball(world, place, new Vector3(0.14f * geyser.Warning), new Color(158, 202, 204));
        }
    }

    private void DrawBell(Bell bell)
    {
        var swing = bell.RungTime is { } time ? MathF.Sin(time * 7) * 0.5f * MathF.Exp(-time) : MathF.Sin(_time * 1.2f) * 0.05f;
        var gold = bell.IsRung ? new Color(228, 184, 104) : new Color(166, 148, 142);
        var world = Matrix.CreateRotationZ(swing) * Matrix.CreateTranslation(bell.Position + new Vector3(0, 0.8f, 0));
        _facets.Ball(world, new Vector3(0, -0.7f, 0), new Vector3(0.55f, 0.6f, 0.55f), gold, 2);
        _facets.Ball(world, new Vector3(0, -1.15f, 0), new Vector3(0.72f, 0.16f, 0.72f), new Color(gold.ToVector3() * 0.85f), 2);
        _facets.Ball(world, new Vector3(0, -1.38f, 0), new Vector3(0.16f), new Color(112, 88, 84));
        // hangs from a shell, so that it does not float alone
        _facets.Ball(Matrix.CreateTranslation(bell.Position), new Vector3(0, 1, 0), new Vector3(1, 0.32f, 0.8f), new Color(196, 138, 138), 2);
        for (var i = -2; i <= 2; i++)
        {
            _facets.Ball(Matrix.CreateTranslation(bell.Position), new Vector3(i * 0.36f, 1.14f, -0.05f), new Vector3(0.12f, 0.24f - (MathF.Abs(i) * 0.05f), 0.7f), new Color(222, 176, 164));
        }
    }

    /// <summary>
    /// Draws a wind that blows aside, or a current, as thin threads that fly along it.
    /// </summary>
    private void DrawStream(Stream stream)
    {
        var size = stream.Area.Max - stream.Area.Min;
        var speed = stream.Push.Length();
        var way = stream.Push / speed;
        var length = MathF.Abs(Vector3.Dot(size, way));
        var count = (int)MathHelper.Clamp(size.X * size.Y * size.Z / 60, 24, 90);
        var middle = (stream.Area.Min + stream.Area.Max) / 2;
        for (var i = 0; i < count; i++)
        {
            var (a, b, c) = (i * 0.618f % 1, i * 0.414f % 1, i * 0.732f % 1);
            var amount = ((_time * speed / length) + c) % 1;
            var spread = new Vector3(a - 0.5f, b - 0.5f, c - 0.5f) * size;
            spread -= way * Vector3.Dot(spread, way);
            var foot = middle + spread + (way * ((amount - 0.5f) * length));
            var tip = foot + (way * 3);
            var side = Vector3.Cross(way, ViewPosition - foot);
            if (side.LengthSquared() < 0.01f)
            {
                continue;
            }

            side = Vector3.Normalize(side) * 0.05f;
            var color = new Color(170, 210, 205) * (0.42f * MathF.Sin(amount * MathF.PI));
            Shapes.Triangle(foot, ((foot + tip) / 2) - side, ((foot + tip) / 2) + side, color);
            Shapes.Triangle(tip, ((foot + tip) / 2) - side, ((foot + tip) / 2) + side, color);
        }
    }

    /// <summary>
    /// Draws the lights of the sky, behind everything else.
    /// </summary>
    private void DrawFarLights(Matrix view, Matrix projection)
    {
        if (Stage.IsShadow || _adventure.Planet.Kind is not (PlanetKind.Moon or PlanetKind.Snow))
        {
            return;
        }

        _lights.Begin(view, projection);
        if (_adventure.Planet.Kind == PlanetKind.Moon)
        {
            _lights.Moons(_adventure.Course.MoonStones.Count > 0 ? _amberShare : 0.5f);
        }
        else
        {
            _lights.Aurora(_time);
        }

        _lights.End();
        // lets the far islands show in front of the lights
        GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1, 0);
    }

    private void DrawLights(Matrix view, Matrix projection)
    {
        if (Stage.IsShadow)
        {
            return;
        }

        var course = _adventure.Course;
        var hero = _adventure.Hero;
        _lights.Begin(view, projection);
        var lampColor = new Color(236, 178, 104);
        foreach (var lamp in GetLamps())
        {
            _lights.Halo(lamp, 1.5f, lampColor, 0.24f);
            _lights.Pool(lamp - new Vector3(0, 1.5f, 0), 3.4f, lampColor, 0.18f);
        }

        foreach (var (place, color) in _flora!.GetLights(ViewPosition))
        {
            _lights.Halo(place, 0.8f, color, 0.15f);
        }

        foreach (var coin in _adventure.Coins)
        {
            _lights.Halo(coin.Position, 0.6f, new Color(220, 164, 70), 0.14f);
        }

        // lights the way under the hero a little, as a lantern would
        var glow = _adventure.Planet.Kind == PlanetKind.Deep ? 0.2f : 0.07f;
        _lights.Halo(hero.Position + new Vector3(0, 0.9f, 0), hero.IsGliding ? 2.6f : 2, new Color(170, 190, 180), glow);
        foreach (var bubble in _adventure.Wildlife.Bubbles)
        {
            _lights.Halo(bubble.Position, 0.9f, new Color(110, 190, 200), 0.3f);
        }

        foreach (var spore in _adventure.Wildlife.Spores)
        {
            _lights.Halo(spore.Position, 0.9f, new Color(170, 110, 190), 0.3f);
        }

        foreach (var shade in _adventure.Wildlife.Creatures.Where(creature => creature.Kind == CreatureKind.Shade))
        {
            _lights.Halo(shade.Center + new Vector3(0, 0.4f, 0), 1.5f, new Color(100, 140, 210), 0.12f + (shade.Breath * 0.2f));
        }

        foreach (var stone in course.MoonStones)
        {
            var color = stone.IsAmber ? s_amber : s_blue;
            var share = stone.IsAmber ? _amberShare : 1 - _amberShare;
            _lights.Pool(stone.Top + new Vector3(0, 0.02f, 0), 2.6f, color, 0.06f + (share * 0.22f));
        }

        foreach (var geyser in course.Geysers)
        {
            DrawSteam(geyser);
        }

        foreach (var bell in course.Bells)
        {
            _lights.Halo(bell.Position, 2.2f, bell.IsRung ? new Color(230, 180, 90) : new Color(110, 160, 170), bell.IsRung ? 0.34f : 0.2f);
        }

        // shows the ship from far away
        _lights.Halo(course.Goal + new Vector3(0, 1.6f, 0), 4, new Color(130, 190, 200), 0.14f + (0.04f * MathF.Sin(_time * 0.9f)));
        DrawBossLights();
        DrawAir();
        _lights.End();
    }

    /// <summary>
    /// Draws the water of a geyser as a soft column that fades at its top.
    /// </summary>
    private void DrawSteam(Geyser geyser)
    {
        _lights.Pool(geyser.Position + new Vector3(0, 0.1f, 0), 2, new Color(110, 190, 200), 0.1f + (geyser.Warning * 0.12f) + (geyser.Strength * 0.08f));
        for (var i = 0; i < 22 && geyser.Strength > 0.03f; i++)
        {
            var amount = ((_time * 1.7f) + (i * 0.618f)) % 1;
            var angle = i * 2.4f;
            var radius = 0.3f + (amount * 0.5f);
            var place = geyser.Position + new Vector3(MathF.Cos(angle) * radius, amount * Geyser.Height * geyser.Strength, MathF.Sin(angle) * radius);
            _lights.Halo(place, 0.6f + (amount * 0.8f), new Color(130, 170, 176), 0.13f * geyser.Strength * MathF.Sin(((amount * 0.85f) + 0.15f) * MathF.PI));
        }
    }

    private void DrawBossLights()
    {
        switch (_adventure.Boss)
        {
            case Lanternmaw boss:
                var lantern = BossView.GetLantern(boss, _time);
                _lights.Halo(lantern, 7, new Color(236, 190, 116), 0.12f);
                _lights.Halo(lantern, 1.8f, new Color(240, 200, 140), 0.14f);
                if (_adventure.FindGround(lantern) is { } ground)
                {
                    _lights.Pool(lantern with { Y = ground }, 9, new Color(220, 170, 100), 0.08f);
                }

                if (boss.Opening > 0)
                {
                    // shows the place that a bubble must reach
                    _lights.Halo(boss.Mouth, 1.9f, new Color(190, 90, 130), 0.34f * boss.Opening);
                }

                break;
            case Hornhush boss:
                foreach (var crystal in boss.Crystals)
                {
                    _lights.Halo(crystal.Foot + new Vector3(0, 1.6f, 0), 2.6f, new Color(100, 160, 210), 0.3f * crystal.Growth);
                    _lights.Pool(crystal.Foot, 3.6f, new Color(90, 150, 200), 0.2f * crystal.Growth);
                }

                if (boss.State == HornhushState.Dazed)
                {
                    _lights.Halo(boss.Position + new Vector3(0, 1.3f, 0), 3, new Color(230, 170, 100), 0.3f);
                }

                break;
            case OldRime boss:
                foreach (var ball in boss.Balls)
                {
                    _lights.Halo(ball.Position, 1.8f, ball.IsIce ? new Color(70, 130, 230) : new Color(190, 196, 210), 0.3f);
                }

                break;
            case BaronPinch { State: BaronPinchState.Stuck } boss:
                _lights.Halo(boss.Claw + new Vector3(0, 0.7f, 0), 2.2f, new Color(236, 180, 100), 0.34f);
                break;
            case Duskwing { IsAwake: true } boss:
                _lights.Halo(boss.Position + new Vector3(0, 0.7f, 0), 2.4f, new Color(226, 180, 130), 0.24f);
                break;
        }
    }

    /// <summary>
    /// Lights the air of each planet in its own way.
    /// </summary>
    private void DrawAir()
    {
        switch (_adventure.Planet.Kind)
        {
            case PlanetKind.Gale:
                _lights.Wanderers(_time, 46, new Color(196, 214, 110), 0.3f);
                break;
            case PlanetKind.Moon:
                _lights.Wanderers(_time, 30, new Color(130, 150, 230), 0.22f);
                break;
            case PlanetKind.Deep when IsUnderWater:
                _lights.Wanderers(_time, 60, new Color(90, 200, 190), 0.26f);
                DrawRays();
                break;
        }
    }

    /// <summary>
    /// Draws the light that falls through the surface, and its slow net on the ground.
    /// </summary>
    private void DrawRays()
    {
        if (_adventure.Course is not { Gorge: { } gorge, Surface: { } surface })
        {
            return;
        }

        var strength = _adventure.Level.Kind == LevelKind.DarkLantern ? 0.05f : 0.15f;
        const float gap = 5;
        var first = MathF.Floor((ViewPosition.Z - 45) / gap);
        for (var i = 0; i < 20; i++)
        {
            var row = first + i;
            // gives each ray numbers that look random, but stay with its place
            var (a, b) = (Fraction(row * 0.618f), Fraction(row * 0.414f));
            var top = new Vector3(MathHelper.Lerp(gorge.Min.X + 2, gorge.Max.X, a), surface, (row + b) * gap);
            var foot = top + (s_sunWay * 13) + new Vector3(MathF.Sin((_time * 0.2f) + row), 0, 0);
            _lights.Ray(top, foot, 1.8f + (b * 2.2f), new Color(150, 210, 200), strength * (0.7f + (0.3f * MathF.Sin((_time * 0.35f) + (row * 1.3f)))));
        }

        for (var i = 0; i < 70; i++)
        {
            var (a, b) = (Fraction(i * 0.618f), Fraction(i * 0.414f));
            var z = ViewPosition.Z - 22 + (Fraction(b - (ViewPosition.Z / 44)) * 44);
            var place = new Vector3(
                MathHelper.Lerp(gorge.Min.X, gorge.Max.X, a) + MathF.Sin((_time * 0.4f) + i), gorge.Min.Y + 0.04f, z + MathF.Cos((_time * 0.33f) + (i * 2)));
            _lights.Pool(place, 1 + b, new Color(130, 200, 190), strength * 0.55f * (0.6f + (0.4f * MathF.Sin((_time * 0.6f) + (i * 1.9f)))));
        }

        static float Fraction(float value)
        {
            return value - MathF.Floor(value);
        }
    }

    /// <summary>
    /// Finds the closed gate that is next to the hero, if there is one.
    /// </summary>
    private Gate? FindGate()
    {
        return _adventure.Course.Gates.FirstOrDefault(gate => !gate.IsOpen && _adventure.Hero.Position.Z > gate.Top.Z && _adventure.Hero.Position.Z < gate.Top.Z + 30);
    }
}
