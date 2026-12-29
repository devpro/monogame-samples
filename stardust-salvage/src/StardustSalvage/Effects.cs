using Microsoft.Xna.Framework;
using SampleKit;
using SampleKit.Drawing;

namespace StardustSalvage;

/// <summary>
/// Draws what flies, shines and breaks: the shots, the loot, the crates, the waves and the sparks.
/// </summary>
public sealed class Effects(Shapes shapes)
{
    private static readonly Color s_cog = new(214, 172, 96);
    private static readonly Color s_glass = new(120, 206, 214);
    private static readonly Color s_hearth = new(244, 186, 110);
    private static readonly Color s_flame = new(240, 190, 112);

    public Sparks Sparks { get; } = new();

    /// <summary>
    /// Answers to what happens in the mission.
    /// </summary>
    public void Show(MissionEvent happening)
    {
        var place = happening.Place;
        switch (happening.Kind)
        {
            case EventKind.FoeHit:
                Sparks.Burst(place, 3, 5, new Color(244, 206, 140), 0.1f, 0.35f);
                if (happening.Value >= 1)
                {
                    Sparks.Show($"{happening.Value:0}", place + new Vector3(0, 0.9f, 0), new Color(244, 232, 208));
                }

                break;
            case EventKind.StrikeHit:
                Sparks.Burst(place, 14, 8, new Color(240, 214, 160), 0.15f, 0.4f);
                Sparks.Burst(place, 6, 2.5f, new Color(190, 178, 176), 0.32f, 0.5f, -1);
                break;
            case EventKind.FoeDown:
                Sparks.Burst(place, 18, 7, new Color(236, 160, 90), 0.2f, 0.7f);
                Sparks.Burst(place, 10, 3, new Color(110, 106, 126), 0.4f, 0.9f, -1);
                break;
            case EventKind.Burst:
                if (happening.Value > 2.5f)
                {
                    Sparks.Explode(place, happening.Value);
                }

                Sparks.Burst(place, 26, happening.Value * 2.2f, new Color(240, 158, 84), 0.26f, 0.6f);
                Sparks.Ring(place, happening.Value * 2.4f, new Color(240, 186, 120), 0.4f);
                break;
            case EventKind.Fire:
                Sparks.Burn(place, 2.6f);
                break;
            case EventKind.CrateBroken:
                Sparks.Burst(place, 14, 5, new Color(176, 128, 82), 0.18f, 0.6f, 12);
                break;
            case EventKind.Land when happening.Value > 9:
                Sparks.Burst(place, 8, 2.6f, new Color(180, 166, 156), 0.2f, 0.4f, 2);
                break;
            case EventKind.Dash:
                Sparks.Burst(place, 8, 2, new Color(150, 196, 214), 0.2f, 0.35f, 0);
                break;
            case EventKind.Star or EventKind.Cell or EventKind.LevelUp or EventKind.GoalDone or EventKind.QuestStep or EventKind.QuestDone:
                Sparks.Ring(place, 6, s_glass, 0.8f);
                Sparks.Burst(place, 20, 5, new Color(220, 226, 190), 0.15f, 0.9f, 1);
                break;
            case EventKind.Spring:
                Sparks.Burst(place, 14, 5, new Color(232, 150, 140), 0.18f, 0.6f, 3);
                break;
            case EventKind.Splash:
                Sparks.Burst(place, 30, 7, new Color(150, 200, 210), 0.24f, 0.8f, 11);
                break;
            case EventKind.LampLit:
                Sparks.Burst(place, 20, 4, s_flame, 0.16f, 1, -1);
                Sparks.Ring(place, 4, s_flame, 0.8f);
                break;
            case EventKind.LampOut:
                Sparks.Burst(place, 14, 3, new Color(120, 124, 150), 0.3f, 0.9f, -1);
                break;
            case EventKind.Treasure or EventKind.Saved:
                Sparks.Ring(place, 7, s_flame, 1);
                Sparks.Burst(place, 40, 6, new Color(236, 200, 120), 0.2f, 1.3f, 1);
                break;
            case EventKind.Coil:
                Sparks.Ring(place, happening.Value * 2.2f, new Color(126, 170, 214), 0.45f);
                break;
            case EventKind.Return:
                Sparks.Burst(place, 22, 8, new Color(206, 216, 228), 0.2f, 0.6f, 6);
                break;
            case EventKind.Sand:
                Sparks.Burst(place, 24, 7, new Color(206, 168, 124), 0.4f, 0.8f, 9);
                break;
            case EventKind.HammerSlam:
                Sparks.Ring(place + new Vector3(0, 0.2f, 0), 8, new Color(196, 176, 156), 0.4f);
                Sparks.Burst(place, 22, 6, new Color(184, 156, 134), 0.3f, 0.6f, 9);
                break;
            case EventKind.Slam or EventKind.Crash:
                Sparks.Burst(place, 34, 10, new Color(184, 156, 134), 0.42f, 0.9f, 9);
                break;
            case EventKind.BossDown:
                Sparks.Burst(place, 90, 13, new Color(240, 178, 104), 0.35f, 1.6f, 4);
                break;
            case EventKind.HeroHurt:
                Sparks.Burst(place, 10, 5, new Color(214, 110, 96), 0.16f, 0.45f);
                break;
        }
    }

    /// <summary>
    /// Draws the things with a solid body.
    /// </summary>
    public void DrawSolid(Mission mission, float time)
    {
        foreach (var crate in mission.Crates.Where(crate => crate.IsAlive))
        {
            var yaw = crate.Position.X * 1.7f;
            shapes.Box(crate.Center, new Vector3(1.02f), new Color(146, 104, 70), yaw);
            foreach (var height in new[] { 0.12f, 0.98f })
            {
                shapes.Box(crate.Position + new Vector3(0, height, 0), new Vector3(1.12f, 0.14f, 1.12f), new Color(102, 92, 104), yaw);
            }

            shapes.Box(crate.Center, new Vector3(0.34f, 0.34f, 1.08f), s_cog, yaw);
            shapes.Box(crate.Center, new Vector3(1.08f, 0.34f, 0.34f), s_cog, yaw);
        }

        DrawQuest(mission, time);
        foreach (var foe in mission.Foes.Where(foe => foe is { Kind: FoeKind.Target, IsAlive: true }))
        {
            if (foe.Group == Quest.Group)
            {
                DrawBalloon(foe.Center, (int)MathF.Abs(foe.Position.X), time);
                continue;
            }

            Plate(foe.Center, 0.8f, 0.16f, new Color(196, 96, 82));
            Plate(foe.Center, 0.52f, 0.2f, new Color(222, 208, 186));
            Plate(foe.Center, 0.24f, 0.24f, new Color(196, 96, 82));
            shapes.Box(foe.Center + new Vector3(0, 1, 0), new Vector3(0.5f, 0.2f, 0.5f), new Color(110, 112, 136), time * 4);
        }

        foreach (var loot in mission.Loots)
        {
            DrawLoot(loot, time);
        }

        foreach (var box in mission.Jukeboxes)
        {
            var bounce = MathF.Abs(MathF.Sin(time * 6)) * 0.12f;
            shapes.Box(box.Place + new Vector3(0, 0.75f + bounce, 0), new Vector3(1, 1.5f, 0.7f), new Color(150, 78, 134), time);
            shapes.Box(box.Place + new Vector3(0, 1 + bounce, 0), new Vector3(0.7f, 0.5f, 0.8f), new Color(230, 190, 120), time);
        }

        DrawShots(mission, false, time);
        for (var i = 0; i < mission.Zone.Stars.Count; i++)
        {
            if (!mission.Profile.Found.Contains($"{mission.Chapter}-{i}"))
            {
                Diamond(mission.Zone.Stars[i] + new Vector3(0, 0.9f + (0.12f * MathF.Sin(time * 2)), 0), 0.42f, 0.62f, new Color(226, 206, 120), time);
                Diamond(mission.Zone.Stars[i] + new Vector3(0, 0.9f + (0.12f * MathF.Sin(time * 2)), 0), 0.62f, 0.3f, new Color(236, 218, 150), -time);
            }
        }

        if (mission.Goal.Kind == GoalKind.Cells)
        {
            for (var i = 0; i < mission.Zone.Cells.Count; i++)
            {
                if (!mission.TakenCells.Contains(i))
                {
                    var place = mission.Zone.Cells[i] + new Vector3(0, 1, 0);
                    shapes.Box(place, new Vector3(0.5f, 1, 0.5f), s_glass, time);
                    shapes.Box(place + new Vector3(0, 0.55f, 0), new Vector3(0.66f, 0.18f, 0.66f), new Color(84, 88, 110), time);
                    shapes.Box(place - new Vector3(0, 0.55f, 0), new Vector3(0.66f, 0.18f, 0.66f), new Color(84, 88, 110), time);
                }
            }
        }

        foreach (var stall in mission.Zone.Stalls)
        {
            DrawStall(stall, time);
        }

        foreach (var spring in mission.Zone.Springs)
        {
            DrawFlower(spring.Place, time);
        }

        foreach (var lamp in mission.Lamps)
        {
            DrawLamp(lamp.Position, lamp.IsLit);
        }

        if (!mission.HasTreasure && mission.Zone.Treasure != Vector3.Zero)
        {
            DrawChest(mission.Zone.Treasure, time);
        }

        if (mission.Boss is NightOwl owl)
        {
            foreach (var beacon in owl.Parts.Cast<NightOwl.Beacon>())
            {
                DrawLamp(beacon.Position, beacon.IsLit);
            }
        }

        if (mission.Boss is Saucer saucer)
        {
            foreach (var pylon in saucer.Parts)
            {
                var height = pylon.IsAlive ? 2.6f : 0.7f;
                shapes.Box(pylon.Position + new Vector3(0, 0.3f, 0), new Vector3(2, 0.6f, 2), new Color(84, 80, 106));
                shapes.Box(pylon.Position + new Vector3(0, height / 2, 0), new Vector3(0.9f, height, 0.9f), new Color(120, 112, 144), 0.78f);
                if (pylon.IsAlive)
                {
                    Diamond(pylon.Position + new Vector3(0, 3.3f, 0), 0.55f, 0.8f, new Color(110, 200, 170), time * 2);
                }
            }
        }
    }

    /// <summary>
    /// Draws the lights and the shadows, which let see through them.
    /// </summary>
    public void DrawSoft(Mission mission, Matrix view, float time, bool hasHearth)
    {
        var (right, up) = (new Vector3(view.M11, view.M21, view.M31), new Vector3(view.M12, view.M22, view.M32));
        DrawShadow(mission, mission.Hero.Position, 0.55f);
        foreach (var foe in mission.Foes.Where(foe => foe.IsAlive))
        {
            DrawShadow(mission, foe.Position, foe.Radius);
        }

        foreach (var crate in mission.Crates.Where(crate => crate.IsAlive))
        {
            DrawShadow(mission, crate.Position, 0.85f);
        }

        foreach (var wave in mission.Waves)
        {
            DrawWave(wave);
        }

        foreach (var lamp in mission.Lamps.Where(lamp => lamp.IsLit))
        {
            DrawGlow(mission, lamp.Position, right, up, time);
        }

        if (!mission.HasTreasure && mission.Zone.Treasure != Vector3.Zero)
        {
            shapes.Disc(mission.Zone.Treasure + new Vector3(0, 1, 0), right * 2, up * 2, s_flame * 0.3f, Color.Transparent);
        }

        if (mission.Boss is { } boss)
        {
            DrawBossLights(mission, boss, right, up, time);
        }

        DrawQuestLights(mission, right, up, time);
        DrawShots(mission, true, time, right, up);
        DrawRibbon(mission, up, time);
        foreach (var box in mission.Jukeboxes)
        {
            for (var i = 0; i < 7; i++)
            {
                var angle = (time * 0.9f) + (i * MathHelper.TwoPi / 7);
                var place = box.Place + new Vector3(MathF.Cos(angle) * 5, 1.2f + (MathF.Sin((time * 2) + i) * 0.5f), MathF.Sin(angle) * 5);
                shapes.Disc(place, right * 0.5f, up * 0.5f, new Color(210, 130, 190) * 0.5f, Color.Transparent);
            }
        }

        if (hasHearth && mission.Zone.Arena != Vector3.Zero)
        {
            DrawHearthLight(mission.Zone.Arena, right, up, time);
        }

        Sparks.Draw(shapes, right, up);
    }

    /// <summary>
    /// Draws the lost things of a quest, each kind with its own shape, and the sign over a friend who asks for help.
    /// </summary>
    private void DrawQuest(Mission mission, float time)
    {
        var errand = mission.Errand;
        if (errand.IsOffered)
        {
            Diamond(errand.Quest.Place + new Vector3(0, 2.75f + (0.1f * MathF.Sin(time * 2)), 0), 0.24f, 0.4f, s_cog, time);
        }

        if (!errand.IsActive || errand.Quest.Kind != QuestKind.Find)
        {
            return;
        }

        for (var i = 0; i < errand.Total; i++)
        {
            if (errand.IsTaken(i))
            {
                continue;
            }

            var place = errand.Quest.Places[i] + new Vector3(0, 0.9f + (0.1f * MathF.Sin((time * 2) + i)), 0);
            switch (mission.Chapter)
            {
                case 0:
                    Plate(place, 0.42f, 0.14f, new Color(196, 112, 84));
                    Plate(place, 0.26f, 0.18f, new Color(230, 180, 120));
                    break;
                case 4:
                    shapes.Pyramid(place, new Vector3(0.8f, 0.7f, 0.5f), new Color(228, 166, 150), time);
                    shapes.Box(place - new Vector3(0, 0.36f, 0), new Vector3(0.36f, 0.16f, 0.3f), new Color(240, 208, 180), time);
                    break;
                case 7:
                    shapes.Box(place, new Vector3(0.18f, 0.9f, 0.14f), new Color(150, 156, 176), time);
                    shapes.Box(place + new Vector3(0, 0.5f, 0), new Vector3(0.5f, 0.24f, 0.18f), new Color(176, 182, 200), time);
                    shapes.Box(place - new Vector3(0, 0.3f, 0), new Vector3(0.24f, 0.4f, 0.2f), new Color(206, 120, 80), time);
                    break;
                default:
                    shapes.Pyramid(Matrix.CreateScale(1, -1, 1) * Matrix.CreateRotationY(time) * Matrix.CreateTranslation(place), new Vector3(0.42f, 0.95f, 0.42f),
                        new Color(232, 148, 82));
                    shapes.Box(place + new Vector3(0, 0.6f, 0), new Vector3(0.16f, 0.3f, 0.16f), new Color(120, 186, 120), time);
                    break;
            }
        }
    }

    /// <summary>
    /// Draws a balloon with a basket, in one of three soft colors.
    /// </summary>
    private void DrawBalloon(Vector3 center, int index, float time)
    {
        const int sides = 10;
        const int rows = 7;
        var color = (index % 3) switch { 0 => new Vector3(0.8f, 0.44f, 0.4f), 1 => new Vector3(0.88f, 0.68f, 0.4f), _ => new Vector3(0.44f, 0.64f, 0.74f) };
        center += new Vector3(0, 0.3f + (0.15f * MathF.Sin((time * 1.2f) + index)), 0);
        for (var row = 0; row < rows; row++)
        {
            for (var side = 0; side < sides; side++)
            {
                // paints every second stripe lighter
                var tint = side % 2 == 0 ? color : Vector3.Lerp(color, new Vector3(0.92f, 0.86f, 0.78f), 0.6f);
                var (low, high) = (new Color(tint * (0.62f + (0.4f * row / rows))), new Color(tint * (0.62f + (0.4f * (row + 1) / rows))));
                var (a, b, c, d) = (GetPoint(side, row), GetPoint(side + 1, row), GetPoint(side + 1, row + 1), GetPoint(side, row + 1));
                shapes.Triangle(a, b, c, low, low, high);
                shapes.Triangle(a, c, d, low, high, high);
            }
        }

        shapes.Box(center - new Vector3(0, 1.55f, 0), new Vector3(0.36f, 0.3f, 0.36f), new Color(140, 104, 78));
        foreach (var (x, z) in new[] { (-0.15f, -0.15f), (0.15f, -0.15f), (-0.15f, 0.15f), (0.15f, 0.15f) })
        {
            shapes.Box(center + new Vector3(x, -1.15f, z), new Vector3(0.03f, 0.6f, 0.03f), new Color(120, 100, 92));
        }

        Vector3 GetPoint(int side, int row)
        {
            var (angle, height) = (side * MathHelper.TwoPi / sides, (row / (float)rows * MathHelper.Pi) - MathHelper.PiOver2);
            // is thinner below, like a real balloon
            var wide = 0.85f * MathF.Cos(height) * (height < 0 ? 1 + (0.25f * MathF.Sin(height)) : 1);
            return center + new Vector3(MathF.Cos(angle) * wide, MathF.Sin(height) * 0.95f, MathF.Sin(angle) * wide);
        }
    }

    /// <summary>
    /// Draws the rings of a race. The next one is clear, and the two after it are faint, so that the way is known.
    /// </summary>
    private void DrawQuestLights(Mission mission, Vector3 right, Vector3 up, float time)
    {
        var errand = mission.Errand;
        var places = errand.Quest.Places;
        if (!errand.IsActive)
        {
            return;
        }

        if (errand.Quest.Kind == QuestKind.Find)
        {
            for (var i = 0; i < errand.Total; i++)
            {
                if (!errand.IsTaken(i))
                {
                    shapes.Disc(places[i] + new Vector3(0, 0.9f, 0), right * 1.3f, up * 1.3f, s_cog * 0.28f, Color.Transparent);
                }
            }
        }

        for (var i = errand.Count; errand.Quest.Kind == QuestKind.Race && i < Math.Min(errand.Total, errand.Count + 3); i++)
        {
            var way = (places[i] - (i > 0 ? places[i - 1] : errand.Quest.Place)) with { Y = 0 };
            var side = Vector3.Normalize(Vector3.Cross(way, Vector3.Up));
            var strength = i == errand.Count ? 0.85f : 0.28f;
            const int parts = 30;
            for (var part = 0; part < parts; part++)
            {
                var (from, to) = (GetWay(part), GetWay(part + 1));
                var tint = (part % 5 < 4 ? s_cog : Color.White) * strength;
                AddBand(from, to, 1.95f, 2.2f, tint, tint);
                AddBand(from, to, 2.2f, 2.65f, tint * 0.4f, Color.Transparent);
                AddBand(from, to, 1.55f, 1.95f, Color.Transparent, tint * 0.4f);
            }

            Vector3 GetWay(int part)
            {
                var angle = (part * MathHelper.TwoPi / parts) + (time * 0.4f);
                return (side * MathF.Cos(angle)) + (Vector3.Up * MathF.Sin(angle));
            }

            void AddBand(Vector3 from, Vector3 to, float near, float far, Color inside, Color outside)
            {
                var (a, b, c, d) = (places[i] + (from * near), places[i] + (to * near), places[i] + (to * far), places[i] + (from * far));
                shapes.Triangle(a, b, c, inside, inside, outside);
                shapes.Triangle(a, c, d, inside, outside, outside);
            }
        }
    }

    public void DrawHearth(Vector3 foot, float time)
    {
        shapes.Box(foot + new Vector3(0, 0.25f, 0), new Vector3(2.4f, 0.5f, 2.4f), new Color(96, 90, 112));
        shapes.Box(foot + new Vector3(0, 0.6f, 0), new Vector3(1.5f, 0.3f, 1.5f), new Color(132, 118, 130));
        Diamond(foot + new Vector3(0, 2.2f + (0.12f * MathF.Sin(time * 1.4f)), 0), 0.75f, 1.05f, s_hearth, time * 0.7f);
    }

    public void DrawHearthLight(Vector3 foot, Vector3 right, Vector3 up, float time)
    {
        var place = foot + new Vector3(0, 2.2f, 0);
        var size = 3 + (0.15f * MathF.Sin(time * 1.1f));
        shapes.Disc(place, right * size, up * size, s_hearth * 0.4f, Color.Transparent);
    }

    /// <summary>
    /// Shows the place of the goal with a thin and calm beam.
    /// </summary>
    public void DrawMarker(Vector3 place, Color color, float time)
    {
        var strength = 0.26f + (0.05f * MathF.Sin(time * 2));
        for (var i = 0; i < 3; i++)
        {
            var angle = (i * MathHelper.Pi / 3) + (time * 0.3f);
            var side = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle)) * 0.5f;
            var top = new Vector3(0, 13, 0);
            shapes.Triangle(place - side, place + side, place + top + side, color * strength, color * strength, Color.Transparent);
            shapes.Triangle(place - side, place + top + side, place + top - side, color * strength, Color.Transparent, Color.Transparent);
        }
    }

    /// <summary>
    /// Draws a lamp on a post. Only the color of its glass tells if it burns, and a soft light around it.
    /// </summary>
    private void DrawLamp(Vector3 foot, bool isLit)
    {
        var (iron, glass) = (new Color(78, 74, 98), isLit ? s_flame : new Color(98, 108, 142));
        shapes.Box(foot + new Vector3(0, 0.15f, 0), new Vector3(0.9f, 0.3f, 0.9f), iron);
        shapes.Box(foot + new Vector3(0, 0.7f, 0), new Vector3(0.22f, 1.2f, 0.22f), iron);
        shapes.Box(foot + new Vector3(0, 1.3f, 0), new Vector3(0.8f, 0.14f, 0.8f), iron);
        shapes.Box(foot + new Vector3(0, 1.7f, 0), new Vector3(0.52f, 0.66f, 0.52f), glass);
        foreach (var (x, z) in new[] { (-0.32f, -0.32f), (0.32f, -0.32f), (-0.32f, 0.32f), (0.32f, 0.32f) })
        {
            shapes.Box(foot + new Vector3(x, 1.7f, z), new Vector3(0.09f, 0.7f, 0.09f), iron);
        }

        shapes.Pyramid(foot + new Vector3(0, 2.05f, 0), new Vector3(1, 0.5f, 1), iron);
    }

    private void DrawGlow(Mission mission, Vector3 foot, Vector3 right, Vector3 up, float time)
    {
        var size = 2.4f + (0.1f * MathF.Sin((time * 1.3f) + foot.X));
        shapes.Disc(foot + new Vector3(0, 1.7f, 0), right * size, up * size, s_flame * 0.34f, Color.Transparent);
        var floor = mission.Zone.GetFloor(foot + new Vector3(0, 0.2f, 0));
        if (!float.IsInfinity(floor))
        {
            shapes.Disc(new Vector3(foot.X, floor + 0.06f, foot.Z), 3.4f, s_flame * 0.24f, Color.Transparent);
        }
    }

    /// <summary>
    /// Draws the flower that throws the hero up.
    /// </summary>
    private void DrawFlower(Vector3 foot, float time)
    {
        var breath = 1 + (0.05f * MathF.Sin(time * 2));
        shapes.Box(foot + new Vector3(0, 0.12f, 0), new Vector3(0.9f, 0.24f, 0.9f), new Color(96, 150, 92));
        for (var i = 0; i < 8; i++)
        {
            var world = Matrix.CreateTranslation(0, 0, 0.95f * breath) * Matrix.CreateRotationX(-0.22f) * Matrix.CreateRotationY(i * MathHelper.TwoPi / 8) * Matrix.CreateTranslation(foot + new Vector3(0, 0.3f, 0));
            shapes.Box(world, new Vector3(0.62f, 0.12f, 1.15f), i % 2 == 0 ? new Color(222, 112, 122) : new Color(232, 146, 130));
        }

        shapes.Box(foot + new Vector3(0, 0.42f, 0), new Vector3(0.85f, 0.26f * breath, 0.85f), new Color(236, 196, 108));
        shapes.Box(foot + new Vector3(0, 0.42f, 0), new Vector3(0.85f, 0.26f * breath, 0.85f), new Color(236, 196, 108), MathHelper.PiOver4);
    }

    private void DrawChest(Vector3 foot, float time)
    {
        var (wood, gold) = (new Color(120, 70, 96), new Color(232, 188, 98));
        shapes.Box(foot + new Vector3(0, 0.34f, 0), new Vector3(1.3f, 0.68f, 0.86f), wood);
        shapes.Box(foot + new Vector3(0, 0.82f, 0), new Vector3(1.36f, 0.3f, 0.92f), new Color(148, 88, 112));
        foreach (var x in new[] { -0.5f, 0.5f })
        {
            shapes.Box(foot + new Vector3(x, 0.5f, 0), new Vector3(0.16f, 1.02f, 0.96f), gold);
        }

        shapes.Box(foot + new Vector3(0, 0.66f, 0), new Vector3(0.3f, 0.3f, 1), gold);
        Diamond(foot + new Vector3(0, 1.75f + (0.1f * MathF.Sin(time * 1.6f)), 0), 0.28f, 0.42f, gold, time);
    }

    private void DrawStall(Vector3 foot, float time)
    {
        var teal = new Color(82, 150, 142);
        shapes.Box(foot + new Vector3(0, 0.55f, 0), new Vector3(2.4f, 1.1f, 1), new Color(112, 92, 104));
        shapes.Box(foot + new Vector3(0, 1.14f, 0), new Vector3(2.6f, 0.12f, 1.2f), new Color(150, 128, 122));
        shapes.Box(foot + new Vector3(-1.15f, 1.6f, -0.4f), new Vector3(0.14f, 3.2f, 0.14f), new Color(84, 80, 100));
        shapes.Box(foot + new Vector3(1.15f, 1.6f, -0.4f), new Vector3(0.14f, 3.2f, 0.14f), new Color(84, 80, 100));
        for (var i = 0; i < 6; i++)
        {
            shapes.Box(foot + new Vector3(-1.25f + (i * 0.5f), 3.1f, 0.1f), new Vector3(0.5f, 0.12f, 1.9f), i % 2 == 0 ? teal : new Color(206, 192, 170));
        }

        // turns the sign of the stall over the roof, which tells it from the other blocks
        Diamond(foot + new Vector3(0, 4.1f, 0), 0.45f, 0.6f, teal, time);
        shapes.Box(foot + new Vector3(0.6f, 1.4f, 0), new Vector3(0.4f, 0.4f, 0.4f), new Color(214, 122, 84), 0.4f);
        shapes.Box(foot + new Vector3(-0.5f, 1.35f, 0.1f), new Vector3(0.7f, 0.25f, 0.25f), new Color(150, 142, 210), 0.2f);
    }

    private void DrawLoot(Loot loot, float time)
    {
        var turn = (time * 4) + loot.Place.X;
        switch (loot.Kind)
        {
            case LootKind.Cog:
                var world = Matrix.CreateRotationY(turn) * Matrix.CreateTranslation(loot.Place);
                shapes.Box(world, new Vector3(0.3f, 0.3f, 0.08f), s_cog);
                shapes.Box(Matrix.CreateRotationZ(MathHelper.PiOver4) * world, new Vector3(0.3f, 0.3f, 0.08f), s_cog);
                shapes.Box(world, new Vector3(0.12f, 0.12f, 0.12f), new Color(120, 92, 60));
                break;
            case LootKind.Health:
                shapes.Box(loot.Place, new Vector3(0.56f, 0.2f, 0.2f), new Color(112, 190, 126), turn);
                shapes.Box(loot.Place, new Vector3(0.2f, 0.56f, 0.2f), new Color(112, 190, 126), turn);
                break;
            case LootKind.Ammo:
                shapes.Box(loot.Place, new Vector3(0.42f, 0.3f, 0.3f), new Color(196, 112, 86), turn);
                shapes.Box(loot.Place + new Vector3(0, 0.18f, 0), new Vector3(0.46f, 0.08f, 0.34f), new Color(226, 206, 160), turn);
                break;
            default:
                Diamond(loot.Place, 0.26f, 0.42f, s_glass, turn);
                break;
        }
    }

    private void DrawShots(Mission mission, bool isSoft, float time, Vector3 right = default, Vector3 up = default)
    {
        foreach (var shot in mission.Shots)
        {
            var way = Vector3.Normalize(shot.Speed);
            var (color, size, tail) = shot.Kind switch
            {
                ShotKind.Bolt => (new Color(246, 200, 110), 0.16f, 1.5f),
                ShotKind.Bomb => (new Color(214, 112, 76), 0.3f, 0),
                ShotKind.Crumb => (new Color(226, 142, 88), 0.18f, 0),
                ShotKind.Record => (new Color(196, 106, 180), 0.34f, 0),
                ShotKind.Bee => (new Color(232, 204, 92), 0.17f, 0.7f),
                ShotKind.Comet => (new Color(160, 152, 240), 0.5f, 3.4f),
                ShotKind.Dart => (new Color(232, 108, 96), 0.2f, 0.9f),
                ShotKind.Orb => (new Color(126, 206, 160), 0.42f, 0),
                ShotKind.Mud => (new Color(128, 94, 66), 0.5f, 0),
                ShotKind.Snowball => (new Color(204, 214, 228), SnowBear.BallRadius, 0),
                _ => (new Color(226, 128, 84), 0.26f, 1.4f)
            };
            if (!isSoft)
            {
                if (shot.Kind == ShotKind.Snowball)
                {
                    // turns three boxes together, which look like a round ball
                    var roll = Matrix.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(Vector3.Up, way) + new Vector3(0.001f, 0, 0)), time * 9);
                    for (var i = 0; i < 3; i++)
                    {
                        shapes.Box(Matrix.CreateRotationX(i * 0.8f) * Matrix.CreateRotationZ(i * 0.8f) * roll * Matrix.CreateTranslation(shot.Place), new Vector3(size * 1.5f), color);
                    }
                }
                else if (shot.Kind is not ShotKind.Bolt and not ShotKind.Orb and not ShotKind.Comet)
                {
                    shapes.Box(Matrix.CreateRotationX(time * 6) * Matrix.CreateRotationY(time * 5) * Matrix.CreateTranslation(shot.Place), new Vector3(size * 1.3f), color);
                }

                continue;
            }

            if (shot.Kind is ShotKind.Snowball or ShotKind.Mud)
            {
                DrawShadow(mission, shot.Place, size);
                continue;
            }

            shapes.Disc(shot.Place, right * size * 2.6f, up * size * 2.6f, color * 0.55f, Color.Transparent);
            shapes.Disc(shot.Place, right * size, up * size, Color.Lerp(color, new Color(250, 240, 220), 0.5f) * 0.95f, color * 0.5f);
            if (tail > 0)
            {
                var side = Vector3.Normalize(Vector3.Cross(way, Vector3.Cross(right, up))) * size;
                shapes.Triangle(shot.Place - side, shot.Place + side, shot.Place - (way * tail), color * 0.7f, color * 0.7f, Color.Transparent);
            }
        }
    }

    private void DrawRibbon(Mission mission, Vector3 up, float time)
    {
        const int pieces = 14;
        var color = new Color(118, 204, 216);
        for (var i = 0; i + 1 < mission.Ribbon.Count; i++)
        {
            var (from, to) = (mission.Ribbon[i], mission.Ribbon[i + 1]);
            var side = Vector3.Normalize(Vector3.Cross(to - from, up) + new Vector3(0.001f, 0, 0));
            for (var piece = 0; piece < pieces; piece++)
            {
                var (a, b) = (GetPoint(piece), GetPoint(piece + 1));
                shapes.Quad(a - (up * 0.24f), b - (up * 0.24f), b + (up * 0.24f), a + (up * 0.24f), color * 0.28f);
                shapes.Quad(a - (up * 0.08f), b - (up * 0.08f), b + (up * 0.08f), a + (up * 0.08f), new Color(206, 236, 236) * 0.75f);
            }

            Vector3 GetPoint(int index)
            {
                var amount = index / (float)pieces;
                // swings slowly like cloth, and does not flicker like lightning
                var wave = MathF.Sin((amount * 9) - (time * 7)) * 0.28f * MathF.Sin(amount * MathHelper.Pi);
                return Vector3.Lerp(from, to, amount) + (side * wave) + (up * wave * 0.6f);
            }
        }
    }

    private void DrawShadow(Mission mission, Vector3 place, float radius)
    {
        var floor = mission.Zone.GetFloor(place);
        if (float.IsInfinity(floor) || place.Y - floor > 16)
        {
            return;
        }

        var strength = 0.42f * (1 - ((place.Y - floor) / 17)) * (Stage.Current?.SpotShare ?? 1);
        shapes.Disc(new Vector3(place.X, floor + 0.05f, place.Z), radius * 1.3f, Color.Black * strength, Color.Transparent);
    }

    private void DrawWave(Wave wave)
    {
        const int sides = 48;
        var strength = 0.75f * (1 - MathF.Pow(wave.Radius / wave.Reach, 3));
        var (low, high) = (new Color(232, 168, 108) * strength, new Color(240, 200, 150) * (strength * 0.25f));
        for (var i = 0; i < sides; i++)
        {
            var (from, to) = (GetWay(i), GetWay(i + 1));
            var (a, b) = (wave.Center + (from * wave.Radius), wave.Center + (to * wave.Radius));
            var top = new Vector3(0, Wave.Height, 0);
            shapes.Triangle(a, b, b + top, low, low, high);
            shapes.Triangle(a, b + top, a + top, low, high, high);
            var (c, d) = (wave.Center + (from * MathF.Max(0, wave.Radius - 1.6f)), wave.Center + (to * MathF.Max(0, wave.Radius - 1.6f)));
            shapes.Triangle(a, b, d, low, low, Color.Transparent);
            shapes.Triangle(a, d, c, low, Color.Transparent, Color.Transparent);
        }

        static Vector3 GetWay(int index)
        {
            var angle = index * MathHelper.TwoPi / sides;
            return new Vector3(MathF.Cos(angle), 0.02f, MathF.Sin(angle));
        }
    }

    private void DrawBossLights(Mission mission, Boss boss, Vector3 right, Vector3 up, float time)
    {
        switch (boss)
        {
            case Saucer saucer when saucer.IsAlive:
                DrawShadow(mission, saucer.Position, 3.6f);
                var teal = new Color(110, 200, 170);
                if (saucer.HasShield)
                {
                    shapes.Disc(saucer.Center, right * 5.6f, up * 3.4f, Color.Transparent, teal * 0.28f);
                    foreach (var pylon in saucer.Parts.Where(pylon => pylon.IsAlive))
                    {
                        var from = pylon.Position + new Vector3(0, 3.3f, 0);
                        var side = right * 0.09f;
                        shapes.Quad(from - side, from + side, saucer.Center + side, saucer.Center - side, teal * 0.4f);
                    }
                }

                if (saucer.State == Saucer.Mode.Beam)
                {
                    // shows a thin beam first, so that the hero has the time to leave
                    var width = saucer.IsBeamHot ? 2.1f : 0.5f;
                    var strength = saucer.IsBeamHot ? 0.42f : 0.25f;
                    var (top, foot) = (saucer.Position, saucer.Position with { Y = saucer.Deck });
                    var side = right * width;
                    shapes.Triangle(top - (side * 0.4f), top + (side * 0.4f), foot + side, teal * strength, teal * strength, teal * strength);
                    shapes.Triangle(top - (side * 0.4f), foot + side, foot - side, teal * strength, teal * strength, teal * strength);
                }

                break;
            case Titan titan:
                DrawShadow(mission, titan.Position, 4);
                break;
            case StormDragon { IsAlive: true } dragon:
                DrawShadow(mission, dragon.Position, 3);
                if (dragon.State == StormDragon.Mode.Drink)
                {
                    // fills the rod and the dragon with light, slowly, so that the player sees the time that is left
                    var blue = new Color(142, 176, 226);
                    var size = 1.5f + (4 * dragon.Charge);
                    shapes.Disc(dragon.Center, right * size, up * size, blue * (0.18f + (0.25f * dragon.Charge)), Color.Transparent);
                    shapes.Disc(dragon.Rod + new Vector3(0, 2.4f, 0), right * 1.6f, up * 3, blue * 0.3f, Color.Transparent);
                }

                break;
            case NightOwl owl:
                DrawShadow(mission, owl.Position, 2.4f);
                foreach (var beacon in owl.Parts.Cast<NightOwl.Beacon>().Where(beacon => beacon.IsLit))
                {
                    DrawGlow(mission, beacon.Position, right, up, time);
                }

                if (owl.IsAlive)
                {
                    // is the only thing that shows the owl in the dark
                    var eye = owl.Center + (owl.GetForward() * 2.8f);
                    var wide = owl.State == NightOwl.Mode.Stare ? 1.7f : 0.9f;
                    shapes.Disc(eye, right * wide, up * wide, new Color(232, 116, 128) * 0.5f, Color.Transparent);
                }

                break;
            case Guardian guardian:
                DrawShadow(mission, guardian.Position, 3.2f);
                break;
            case SandShark { IsAlive: true, State: SandShark.Mode.Rush or SandShark.Mode.Circle } shark:
                // lets the sand rise at both sides of the fin
                for (var i = 0; i < 8; i++)
                {
                    var back = shark.Position - (shark.GetForward() * (i * 0.9f)) + (Vector3.Cross(shark.GetForward(), Vector3.Up) * ((i % 2 == 0 ? 1 : -1) * (0.5f + (i * 0.16f))));
                    shapes.Disc(back + new Vector3(0, 0.25f + (0.1f * MathF.Sin((time * 9) + i)), 0), right * 0.8f, up * 0.5f, new Color(222, 186, 142) * 0.6f, Color.Transparent);
                }

                break;
        }
    }

    private void Plate(Vector3 center, float radius, float depth, Color color)
    {
        for (var i = 0; i < 3; i++)
        {
            shapes.Box(Matrix.CreateRotationZ(i * MathHelper.Pi / 6) * Matrix.CreateRotationY(-0.9f) * Matrix.CreateTranslation(center), new Vector3(radius * 1.7f, radius * 1.7f, depth), color);
        }
    }

    private void Diamond(Vector3 center, float width, float height, Color color, float turn)
    {
        var world = Matrix.CreateRotationY(turn) * Matrix.CreateTranslation(center);
        shapes.Pyramid(world, new Vector3(width * 2, height, width * 2), color);
        shapes.Pyramid(Matrix.CreateScale(1, -1, 1) * world, new Vector3(width * 2, height, width * 2), color);
    }
}
