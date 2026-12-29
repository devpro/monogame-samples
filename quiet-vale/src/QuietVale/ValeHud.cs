using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit;

namespace QuietVale;

/// <summary>
/// Draws what the player reads: the health, the compass, the orders, the talks and the map.
/// </summary>
public sealed class ValeHud : IDisposable
{
    public const int MapSize = 440;

    private const int MapStep = 2;

    public static readonly Color Gold = new(232, 196, 120);

    /// <summary>
    /// Marks the shrines everywhere, and nothing else, so that they are found at first sight.
    /// </summary>
    public static readonly Color ShrineLight = new(120, 222, 176);

    private static readonly Color s_paper = new(232, 226, 212);
    private static readonly Color s_dim = new(150, 150, 160);
    private static readonly Color s_window = new(24, 32, 66);

    private readonly Hud _hud;
    private readonly Texture2D _map;

    public ValeHud(GraphicsDevice device, Hud hud, Land land)
    {
        _hud = hud;
        const int size = MapSize / MapStep;
        var pixels = new Color[size * size];
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var place = FromMap(new Vector2(x, y) * MapStep);
                var height = land.GetHeight(place);
                // shades the snow, because a white map tires the eyes
                var light = (land.IsSnowy ? 0.42f : 0.75f) + (0.35f * MathHelper.Clamp(height - land.GetHeight(place + new Vector2(1.5f, 1.5f)) + 0.5f, 0, 1));
                pixels[(y * size) + x] = height < Land.WaterLevel && !land.IsSnowy ? new Color(70, 104, 124) : new Color(land.GetGroundColor(place).ToVector3() * light);
            }
        }

        _map = new Texture2D(device, size, size);
        _map.SetData(pixels);
    }

    public static Color GetColor(StoneKind stone)
    {
        return stone switch
        {
            StoneKind.Ember => new Color(226, 132, 78),
            StoneKind.Frost => new Color(122, 180, 214),
            StoneKind.Gale => new Color(186, 190, 226),
            StoneKind.Chime => new Color(196, 140, 214),
            StoneKind.Tide => new Color(74, 134, 196),
            _ => new Color(150, 200, 140)
        };
    }

    public static Vector2 ToMap(Vector2 place)
    {
        const float span = Land.South - Land.North;
        return new Vector2(place.X + (span / 2), place.Y - Land.North) / span * MapSize;
    }

    public void Dispose()
    {
        _map.Dispose();
    }

    /// <summary>
    /// Draws a window with the blue of the old tales, in a single color behind the text.
    /// </summary>
    public void Panel(float x, float y, float width, float height, float strength = 0.92f)
    {
        _hud.Rectangle(x - 3, y - 3, width + 6, height + 6, new Color(12, 12, 24) * strength);
        _hud.Rectangle(x - 2, y - 2, width + 4, height + 4, new Color(170, 176, 196) * strength);
        _hud.Rectangle(x, y, width, height, s_window);
    }

    public void DrawState(Tale tale, int screenHeight)
    {
        const int width = 250;
        var hero = tale.Hero;
        var top = screenHeight - 104;
        _hud.Rectangle(16, top - 12, width + 24, 104, new Color(12, 14, 28) * 0.55f);
        _hud.Text($"Level {tale.Level}", 28, top - 4, s_paper);
        DrawStone(tale.SwordStone, 262, top + 2, 1);
        _hud.Text($"Potions {tale.Potions}", 136, top - 4, tale.Potions > 0 ? s_paper : s_dim);
        _hud.Bar(28, top + 18, width, 18, hero.Health / (float)hero.MaxHealth, hero.Health < hero.MaxHealth * 0.3f ? new Color(190, 84, 62) : new Color(112, 156, 92));
        _hud.Text($"{hero.Health}/{hero.MaxHealth}", 34, top + 20, Color.White);
        if (tale.Shield > 0)
        {
            _hud.Rectangle(28, top + 14, width * MathF.Min(1, tale.Shield / 70f), 3, new Color(190, 196, 230));
        }

        _hud.Bar(28, top + 44, width, 10, tale.Breath / Tale.MaxBreath, new Color(98, 138, 196));
        var isFull = tale.Crescendo >= Tale.MaxCrescendo;
        _hud.Bar(28, top + 62, width, 6, tale.Crescendo / Tale.MaxCrescendo, isFull ? Gold : new Color(150, 116, 74));
        _hud.Rectangle(28, top + 78, width, 2, Color.Black * 0.5f);
        _hud.Rectangle(28, top + 78, width * tale.Experience / (float)tale.NextLevel, 2, new Color(170, 170, 190));
    }

    /// <summary>
    /// Draws the spell that is ready, with its button, and the Crescendo when it is full.
    /// </summary>
    public void DrawSpell(Tale tale, string spellKey, string crescendoKey, int screenHeight)
    {
        var top = screenHeight - 156f;
        var obstacle = tale.GetObstacle((Command)tale.Spell);
        _hud.Rectangle(16, top, 274, 34, new Color(12, 14, 28) * 0.55f);
        _hud.Text(spellKey, 28, top + 10, obstacle is null ? Gold : s_dim);
        DrawStone(tale.Spell, 62, top + 17, 1);
        _hud.Text($"{tale.Spell}", 78, top + 10, obstacle is null ? s_paper : s_dim);
        if (obstacle is not null)
        {
            _hud.Text(obstacle == "Breath" ? "Low breath" : obstacle, 148, top + 10, s_dim);
        }

        if (tale.Crescendo >= Tale.MaxCrescendo)
        {
            _hud.Rectangle(16, top - 40, 274, 34, new Color(12, 14, 28) * 0.55f);
            _hud.Text($"{crescendoKey}  Crescendo", 28, top - 30, Gold);
        }
    }

    public void DrawStone(StoneKind stone, float x, float y, int size)
    {
        var color = GetColor(stone);
        for (var i = 0; i < 6 * size; i++)
        {
            var half = 6 * size;
            _hud.Rectangle(x - half + i, y - i, 2 * (half - i), 1, Color.Lerp(color, Color.White, 0.35f));
            _hud.Rectangle(x - half + i, y + i, 2 * (half - i), 1, color);
        }
    }

    /// <summary>
    /// Draws the directions, the goal and the places that are known.
    /// </summary>
    public void DrawCompass(Tale tale, float yaw, int screenWidth)
    {
        const int width = 520;
        var left = (screenWidth - width) / 2f;
        _hud.Rectangle(left, 14, width, 30, new Color(12, 14, 28) * 0.55f);
        foreach (var (name, angle) in new[] { ("N", 0f), ("E", MathHelper.PiOver2), ("S", MathHelper.Pi), ("W", -MathHelper.PiOver2) })
        {
            if (GetX(angle) is { } x)
            {
                _hud.CenteredText(name, x, 21, s_dim);
            }
        }

        foreach (var shrine in tale.Land.Marks.Where(mark => mark.Kind == LandmarkKind.Shrine && (tale.Has(mark.Name) || Vector2.Distance(mark.Position, tale.Hero.Position) < 45)))
        {
            if (GetX(GetAngle(shrine.Position)) is { } x)
            {
                DrawCrystal(x, 29);
            }
        }

        foreach (var grave in tale.Land.Marks.Where(mark => mark.Kind == LandmarkKind.Grave && tale.IsThere(mark) && Vector2.Distance(mark.Position, tale.Hero.Position) < 45))
        {
            if (GetX(GetAngle(grave.Position)) is { } x)
            {
                DrawCandle(x, 30);
            }
        }

        var (goal, targets) = tale.GetGoal();
        var shown = new List<float>();
        foreach (var target in targets.OrderBy(target => Vector2.Distance(target, tale.Hero.Position)))
        {
            // keeps the mark at the end of the band when the goal is behind
            var x = GetX(GetAngle(target)) ?? (MathHelper.WrapAngle(GetAngle(target) + yaw) > 0 ? left + width - 12 : left + 12);
            for (var i = 0; i < 8; i++)
            {
                _hud.Rectangle(x - 8 + i, 21 + i, 2 * (8 - i), 1, Gold);
            }

            // leaves out the distance of a mark that is too near another one
            if (!shown.Exists(other => MathF.Abs(x - other) < 40))
            {
                shown.Add(x);
                _hud.CenteredText($"{(int)Vector2.Distance(target, tale.Hero.Position)}", x, 50, Gold);
            }
        }

        if (tale.Boss is not { IsAngry: true })
        {
            _hud.CenteredText(goal, screenWidth / 2f, targets.Count > 0 ? 70 : 50, s_paper);
        }
        else if (tale.IsDark || tale.IsSplit)
        {
            _hud.CenteredText(goal, screenWidth / 2f, 114, Gold);
        }

        float? GetX(float angle)
        {
            var turn = MathHelper.WrapAngle(angle + yaw);
            return MathF.Abs(turn) < 1.1f ? left + (width / 2f) + (turn / 1.1f * ((width / 2f) - 14)) : null;
        }

        float GetAngle(Vector2 place)
        {
            var way = place - tale.Hero.Position;
            return MathF.Atan2(way.X, -way.Y);
        }
    }

    /// <summary>
    /// Draws the orders of the fight, while the time almost stops.
    /// </summary>
    public void DrawCommands(Tale tale, int choice, string confirm, int screenHeight)
    {
        var top = screenHeight - 518f;
        Panel(24, top, 404, 354);
        foreach (var command in Enum.GetValues<Command>())
        {
            var index = (int)command;
            var y = top + 14 + (index * 34);
            var obstacle = tale.GetObstacle(command);
            var stone = command <= Command.Tide ? tale.FindStone((StoneKind)command) : null;
            if (index == choice)
            {
                _hud.Rectangle(30, y - 6, 392, 30, new Color(92, 112, 170));
                _hud.Text(">", 36, y, Gold);
            }

            var color = obstacle is null ? s_paper : s_dim;
            _hud.Text(command == Command.Shield ? "Neve: shield" : $"{command}", 58, y, color);
            if (stone is not null)
            {
                DrawStone(stone.Kind, 226, y + 7, 1);
            }

            var note = obstacle ?? (stone is not null ? $"{stone.Cost} breath" : command == Command.Potion ? $"x {tale.Potions}" : "Ready");
            _hud.Text(note, 414 - _hud.Measure(note, 2), y, obstacle is null ? new Color(170, 190, 226) : s_dim);
        }

        var help = (Command)choice switch
        {
            Command.Crescendo => "Hurts everybody around",
            Command.Potion => "Gives health back",
            Command.Shield => "Stops the next blows",
            var command => new Stone((StoneKind)command).Spell
        };
        _hud.Text(help, 36, top + 324, Gold);
        _hud.Rectangle(24, top + 364, _hud.Measure(confirm, 2) + 20, 24, new Color(12, 14, 28) * 0.7f);
        _hud.Text(confirm, 34, top + 369, s_paper);
    }

    public void DrawTalk(Line line, float letters, string next, int screenWidth, int screenHeight)
    {
        var width = Math.Min(1120, screenWidth - 80);
        var left = (screenWidth - width) / 2f;
        var top = screenHeight - 190f;
        Panel(left, top, width, 156);
        var y = top + 18;
        if (line.Speaker.Length > 0)
        {
            _hud.Prose(line.Speaker, left + 24, y, Gold);
        }

        var count = (int)letters;
        // cuts the lines from the whole text, so that a word never jumps to the next line while it is written
        var lines = _hud.Wrap(line.Text, width - 48, 3);
        y += line.Speaker.Length > 0 ? 34 : 12;
        foreach (var text in lines)
        {
            _hud.Prose(count >= text.Length ? text : text[..Math.Max(0, count)], left + 24, y, s_paper);
            count -= text.Length + 1;
            y += 30;
        }

        if (count >= 0)
        {
            _hud.Text(next, left + width - _hud.Measure(next, 2) - 14, top + 134, Gold);
        }
    }

    public void DrawSubtitle(Line line, int screenWidth, int screenHeight)
    {
        var text = $"{line.Speaker}: {line.Text}";
        var lines = _hud.Wrap(text, screenWidth - 720, 3);
        var y = screenHeight - 50f - (lines.Count * 28);
        var box = lines.Max(part => _hud.Measure(part, 3)) + 28;
        _hud.Rectangle((screenWidth - box) / 2f, y - 10, box, (lines.Count * 28) + 14, new Color(12, 14, 28) * 0.6f);
        foreach (var part in lines)
        {
            _hud.Prose(part, (screenWidth - _hud.Measure(part, 3)) / 2f, y, s_paper);
            y += 28;
        }
    }

    /// <summary>
    /// Draws the notes of a bell: the ones that were heard while it plays, and the ones that were found after it.
    /// </summary>
    public void DrawTune(Tale tale, int screenWidth)
    {
        if (tale.Bell is not { } bell)
        {
            return;
        }

        var notes = Tunes.Get(bell.Name);
        var left = (screenWidth - (notes.Count * 54)) / 2f;
        _hud.Rectangle(left - 10, 196, (notes.Count * 54) + 20, 62, new Color(12, 14, 28) * 0.72f);
        for (var i = 0; i < notes.Count; i++)
        {
            var isKnown = i < (tale.IsBellPlaying ? tale.HeardNotes : tale.FoundNotes);
            // shows the whole tune after a mistake, because the game is about the song, and not about the memory
            var color = isKnown || tale.HasMissed ? new Color(Tunes.Colors[notes[i]]) : new Color(70, 76, 104);
            const int half = 18;
            for (var row = -half; row <= half; row++)
            {
                var width = half - Math.Abs(row);
                _hud.Rectangle(left + 27 + (i * 54) - width, 227 + row, 2 * width, 1, isKnown ? color : color * 0.55f);
            }
        }
    }

    public void DrawPrompt(string text, float y, int screenWidth, Color color)
    {
        var width = _hud.Measure(text, 2) + 28;
        _hud.Rectangle((screenWidth - width) / 2f, y, width, 30, new Color(12, 14, 28) * 0.72f);
        _hud.CenteredText(text, screenWidth / 2f, y + 8, color);
    }

    public void DrawBoss(Fighter boss, int screenWidth)
    {
        var left = (screenWidth - 560) / 2f;
        var name = boss.Kind switch
        {
            FighterKind.Lampwarden => Story.Warden,
            FighterKind.Listener => Story.Listener,
            FighterKind.Solenne => Story.Solenne,
            FighterKind.Captain => Story.Captain,
            _ => Story.Aldous
        };
        _hud.CenteredText(name, screenWidth / 2f, 72, s_paper);
        _hud.Bar(left, 94, 560, 10, boss.Health / (float)boss.MaxHealth, new Color(136, 100, 160));
    }

    /// <summary>
    /// Shows the moves that the Listener is about to repeat, so that the player knows what comes.
    /// </summary>
    public void DrawHeard(Tale tale, int screenWidth)
    {
        if (tale.Heard.Count == 0)
        {
            return;
        }

        var names = tale.Heard.Select(move => move switch
        {
            FoeMove.Strike => "Strike",
            FoeMove.Sweep => "Spin",
            FoeMove.Charge => "Dash",
            _ => "Spell"
        });
        _hud.CenteredText($"It repeats: {string.Join(" > ", names)}", screenWidth / 2f, tale.IsSplit ? 138 : 114, s_paper);
    }

    /// <summary>
    /// Draws the valley from above, with what the hero knows of it.
    /// </summary>
    public void DrawMap(Tale tale, float yaw, float left, float top)
    {
        Panel(left - 6, top - 6, MapSize + 12, MapSize + 12);
        _hud.Picture(_map, left, top, MapStep);

        foreach (var area in tale.Land.Areas)
        {
            var isKnown = tale.Has(area.Name);
            var place = ToMap(area.Center);
            var name = isKnown ? area.Name.Replace("The ", "") : "?";
            var x = MathHelper.Clamp(left + place.X, left + (_hud.Measure(name, 2) / 2f) + 6, left + MapSize - (_hud.Measure(name, 2) / 2f) - 6);
            _hud.CenteredText(name, x, top + place.Y - 24, isKnown ? s_paper : s_dim);
        }

        foreach (var shrine in tale.Land.Marks.Where(mark => mark.Kind == LandmarkKind.Shrine))
        {
            var place = ToMap(shrine.Position);
            DrawCrystal(left + place.X, top + place.Y);
        }

        foreach (var grave in tale.Land.Marks.Where(mark => mark.Kind == LandmarkKind.Grave && tale.IsThere(mark)))
        {
            var place = ToMap(grave.Position);
            DrawCandle(left + place.X, top + place.Y);
        }

        foreach (var target in tale.GetGoal().Targets)
        {
            var place = ToMap(target);
            for (var i = 0; i < 8; i++)
            {
                _hud.Rectangle(left + place.X - 8 + i, top + place.Y - 8 + i, 2 * (8 - i), 1, Gold);
            }
        }

        var hero = ToMap(tale.Hero.Position);
        var nose = hero + (new Vector2(MathF.Sin(-yaw), -MathF.Cos(-yaw)) * 9);
        _hud.Rectangle(left + hero.X - 4, top + hero.Y - 4, 8, 8, Color.White);
        _hud.Rectangle(left + nose.X - 2, top + nose.Y - 2, 4, 4, Color.White);
    }

    private void DrawCandle(float x, float y)
    {
        (x, y) = (MathF.Round(x), MathF.Round(y));
        _hud.Rectangle(x - 4, y - 10, 8, 19, new Color(12, 14, 28));
        _hud.Rectangle(x - 3, y - 2, 6, 10, s_paper);
        _hud.Rectangle(x - 1, y - 9, 2, 6, Gold);
    }

    private void DrawCrystal(float x, float y)
    {
        (x, y) = (MathF.Round(x), MathF.Round(y));
        for (var i = -10; i <= 10; i++)
        {
            var half = 6 - (Math.Abs(i) * 6 / 10);
            _hud.Rectangle(x - half - 1, y + i, (2 * half) + 2, 1, new Color(12, 14, 28));
            _hud.Rectangle(x - half, y + i, 2 * half, 1, i < 0 ? Color.Lerp(ShrineLight, Color.White, 0.4f) : ShrineLight);
        }
    }

    private static Vector2 FromMap(Vector2 point)
    {
        const float span = Land.South - Land.North;
        return new Vector2((point.X / MapSize * span) - (span / 2), (point.Y / MapSize * span) + Land.North);
    }
}
