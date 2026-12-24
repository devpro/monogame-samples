using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SampleKit;

namespace StardustSalvage;

/// <summary>
/// Draws the health, the weapons, the goal, the talks and the shop.
/// </summary>
public sealed class SalvageHud(Canvas hud, GraphicsDevice device) : IDisposable
{
    public static readonly Color Text = new(232, 224, 210);
    public static readonly Color Soft = new(168, 162, 172);
    public static readonly Color Gold = new(226, 182, 104);
    public static readonly Color Teal = new(118, 200, 190);
    public static readonly Color Panel = new(30, 28, 44);
    public static readonly Color Chosen = new(66, 62, 92);

    private static readonly Color s_health = new(122, 190, 120);
    private static readonly Color s_low = new(206, 104, 90);

    // draws each weapon with 14 signs in a row: a dark line, the color of the weapon, and a light part
    private static readonly string[][] s_icons =
    [
        ["              ", "  ##########  ", " #++++++++++##", " #+**++++++++#", "  ####++######", "    #++#      ", "    #++#      ", "    ####      "],
        ["       **     ", "      *       ", "    ####      ", "   #++++#     ", "  #+**+++#    ", "  #+*++++#    ", "  #++++++#    ", "   ######     "],
        ["   ########   ", "  #++++++++#  ", "  #+******+#  ", "  #+*#**#*+#  ", "  #+******+#  ", "  #++++++++#  ", "  #+##++##+#  ", "   ########   "],
        ["    ######    ", "   #******#   ", "   #+#++#+#   ", "  #++++++++#  ", "  #+#++++#+#  ", "  #+++##+++#  ", "  #++++++++#  ", "   ########   "],
        [" ##           ", "#++##     ### ", " ##++#   #++##", "   #*+###+*#  ", "    #*+++*#   ", "     #****#   ", "      ####    ", "              "],
        ["         #### ", "       ##+**# ", "  *   #+++*+# ", "    *#++++++# ", " *  *#+++++#  ", "   * *#+++#   ", " *  *  ###    ", "   *          "]
    ];

    // draws the treasures in the same way
    private static readonly (Color Color, string[] Rows)[] s_treasures =
    [
        (new(214, 110, 96), ["     ####     ", "   ##****##   ", "  #***+****#  ", " #****++****# ", " #***++*****# ", "  #***+****#  ", "   ##****##   ", "     ####     "]),
        (new(206, 92, 92), ["  ###    ###  ", " #***#  #***# ", " #+++#  #+++# ", " #+++#  #+++# ", " #+++#  #+++# ", " #++++##++++# ", "  #++++++++#  ", "   ########   "]),
        (new(134, 178, 220), ["    #####     ", "  ##*****##   ", " #*********## ", "#************#", "  ##########  ", "    #++++#    ", "     #++++#   ", "    ########  "]),
        (new(230, 184, 88), ["   **    **   ", "  #**####**#  ", " #++++++++++# ", " #+*++++++++##", " #+*++++++++##", " #++++++++++# ", " ############ ", "  ##      ##  "]),
        (new(236, 170, 84), ["  *   **   *  ", "    ######    ", " * #++++++# * ", "  #++****++#  ", "  #++****++#  ", " * #++++++# * ", "    ######    ", "  *   **   *  "]),
        (new(112, 180, 104), ["      #       ", "   #######    ", " ##+++*+++##  ", "#+++++*+++++# ", "##  ##*##  ## ", "      *       ", "      *  *    ", "       **     "]),
        (new(226, 116, 78), ["   ##    ##   ", "  #++#  #++#  ", " #++*+##++++# ", " #++**++++++# ", "  #++**++++#  ", "   #++*+++#   ", "    #++++#    ", "      ##      "]),
        (new(126, 158, 226), ["  ##########  ", "      ***     ", "  ##########  ", "    ***       ", "  ##########  ", "      ***     ", "  ##########  ", "      ##      "]),
        (new(176, 156, 222), ["    #####     ", "  ##+****##   ", " #++***  **#  ", " #+***    *#  ", " #++***  **#  ", "  ##+****###  ", "    #####  ## ", "            ##"])
    ];

    private readonly Texture2D[] _treasures = [.. s_treasures.Select(entry => CreateIcon(device, entry.Rows, entry.Color))];

    private readonly Texture2D[] _icons = [.. s_icons.Select((rows, i) => CreateIcon(device, rows, WeaponSpec.All[i].Color))];

    public void Dispose()
    {
        foreach (var icon in _icons.Concat(_treasures))
        {
            icon.Dispose();
        }
    }

    /// <summary>
    /// Names a button for the device in use.
    /// </summary>
    public static string Name(InputReader input, string pad, string keyboard)
    {
        return input.Device == InputDevice.GamePad ? pad : keyboard;
    }

    public void DrawIcon(WeaponKind kind, float x, float y, float scale)
    {
        hud.Picture(_icons[(int)kind], x, y, scale);
    }

    public void DrawPlay(Mission mission, InputReader input, float width, float height, float sinceGain)
    {
        var profile = mission.Profile;
        var ratio = mission.Health / profile.MaxHealth;
        hud.Rectangle(20, 20, 244, 44, Panel * 0.78f);
        hud.Bar(32, 32, 220, 20, ratio, ratio > 0.35f ? s_health : s_low);
        hud.CenteredText($"{MathF.Ceiling(MathF.Max(0, mission.Health)):0}", 142, 35, Text);

        hud.Rectangle(width - 214, 20, 194, 44, Panel * 0.78f);
        hud.Rectangle(width - 202, 34, 14, 14, Gold);
        hud.Rectangle(width - 198, 38, 6, 6, Panel);
        hud.Text($"{profile.Cogs}", width - 182, 35, sinceGain < 0.3f ? Gold : Text);
        hud.Rectangle(width - 78, 34, 10, 16, Teal);
        hud.Text($"{profile.Glass}", width - 60, 35, Text);

        DrawWeapon(profile, input, width, height);
        DrawGoal(mission, width);
        if (mission.Boss is { IsAlive: true } boss)
        {
            var x = (width / 2) - 250;
            hud.Rectangle(x - 12, height - 92, 524, 66, Panel * 0.78f);
            hud.Text(boss.Name, x, height - 84, Text);
            hud.Bar(x, height - 60, 500, 12, boss.Health / boss.MaxHealth, boss.IsOpen ? Gold : new Color(190, 104, 112));
            hud.CenteredText(boss.Hint, width / 2, height - 43, boss.IsOpen ? Gold : Soft);
        }
    }

    /// <summary>
    /// Draws the cross of the free aim in the middle of the view. It turns gold on a target.
    /// </summary>
    public void DrawCross(Vector2 place, bool isOnTarget)
    {
        var (gap, color) = (isOnTarget ? 6 : 9, isOnTarget ? Gold : Text);
        // draws a dark edge first, so that the cross is seen on snow and on the sky
        foreach (var (edge, tint) in new[] { (1, Panel * 0.7f), (0, color) })
        {
            Add(-1.5f, -1.5f, 3, 3);
            Add(-gap - 10, -1, 10, 2);
            Add(gap, -1, 10, 2);
            Add(-1, -gap - 10, 2, 10);
            Add(-1, gap, 2, 10);

            void Add(float x, float y, float width, float height)
            {
                hud.Rectangle(place.X + x - edge, place.Y + y - edge, width + (edge * 2), height + (edge * 2), tint);
            }
        }
    }

    public void DrawTarget(Target target, Vector2 place, bool isAiming)
    {
        const float size = 15;
        var color = Text * 0.75f;
        foreach (var x in new[] { -1, 1 })
        {
            // leaves the marks out in the free aim, because they would look like a lock
            foreach (var y in isAiming ? [] : new[] { -1, 1 })
            {
                hud.Rectangle(place.X + (x * size) - (x > 0 ? 7 : 0), place.Y + (y * size), 7, 2, color);
                hud.Rectangle(place.X + (x * size), place.Y + (y * size) - (y > 0 ? 7 : 0), 2, 7, color);
            }
        }

        if (target is Foe { Kind: not FoeKind.Target } or Saucer.Pylon)
        {
            hud.Bar(place.X - 24, place.Y - 32, 48, 4, target.Health / target.MaxHealth, new Color(206, 116, 100));
        }
    }

    /// <summary>
    /// Shows a hidden thing that the compass feels, with a small mark.
    /// </summary>
    public void DrawFind(Vector2 place, string text, Color color)
    {
        hud.Rectangle(place.X - 6, place.Y - 6, 12, 12, Panel * 0.8f);
        hud.Rectangle(place.X - 4, place.Y - 4, 8, 8, color);
        hud.CenteredText(text, place.X, place.Y + 12, color);
    }

    public const int MapRow = 52;

    /// <summary>
    /// Gets the place of the first row of the map.
    /// </summary>
    public static Vector2 GetMapPlace(float width, float height)
    {
        return new Vector2((width / 2) - 450, (height / 2) - 238);
    }

    /// <summary>
    /// Draws the list of the worlds, with what the hero found in each one. The row is a rank in the tale.
    /// </summary>
    public void DrawMap(Profile profile, int row, InputReader input, float width, float height)
    {
        hud.Rectangle(0, 0, width, height, Color.Black * 0.45f);
        var place = GetMapPlace(width, height);
        hud.Rectangle(place.X - 30, place.Y - 76, 960, 640, Panel);
        hud.Text("Worlds and treasures", place.X, place.Y - 52, Gold, 4);
        for (var i = 0; i < Chapters.Count; i++)
        {
            var chapter = Chapters.Order[i];
            var y = place.Y + (i * MapRow);
            var isOpen = profile.CanVisit(chapter);
            hud.Rectangle(place.X, y, 520, MapRow - 6, i == row ? Chosen : Panel);
            if (i == row)
            {
                hud.Rectangle(place.X, y, 5, MapRow - 6, Gold);
            }

            hud.Text(isOpen ? Chapters.GetName(chapter) : "???", place.X + 22, y + 15, isOpen ? i == row ? Text : Soft : Soft * 0.5f);
            if (chapter == profile.TaleChapter && !profile.IsFinished)
            {
                hud.Rectangle(place.X + 12, y + 18, 5, 10, Teal);
            }

            if (!isOpen)
            {
                continue;
            }

            for (var star = 0; star < 3; star++)
            {
                var isFound = profile.Found.Contains($"{chapter}-{star}");
                hud.Rectangle(place.X + 350 + (star * 24), y + 16, 14, 14, isFound ? Gold : Color.Black * 0.5f);
            }

            if (profile.Treasures.Contains((Treasure)chapter))
            {
                hud.Picture(_treasures[chapter], place.X + 444, y + 7, 4);
            }
            else
            {
                hud.CenteredText("?", place.X + 472, y + 15, Soft * 0.7f);
            }
        }

        DrawWorld(profile, Chapters.Order[row], place.X + 545, place.Y);
        hud.CenteredText($"{Name(input, "A", "Space")}: travel    {Name(input, "B", "Escape")}: back", width / 2, place.Y + 520, Soft);
    }

    private void DrawWorld(Profile profile, int chapter, float x, float y)
    {
        hud.Rectangle(x, y, 355, 462, Chosen * 0.55f);
        if (!profile.CanVisit(chapter))
        {
            Write("The tale has not reached this world yet.", y + 24, Soft);
            return;
        }

        hud.Text(Chapters.GetName(chapter), x + 20, y + 20, Gold, 3);
        Write(profile.IsFinished || chapter != profile.TaleChapter ? "Look for its hidden stars and its treasure." : "The tale goes on here.", y + 56, Text);
        hud.Text($"Weather: {Chapters.GetWeather(chapter)}", x + 20, y + 118, Soft);
        hud.Text($"Stars: {Enumerable.Range(0, 3).Count(star => profile.Found.Contains($"{chapter}-{star}"))}/3", x + 20, y + 140, Text);
        if (!profile.Treasures.Contains((Treasure)chapter))
        {
            hud.Text("Treasure: not found", x + 20, y + 172, Soft);
            Write("It waits at the end of a side path.", y + 200, Soft);
            return;
        }

        var spec = TreasureSpec.Get((Treasure)chapter);
        hud.Picture(_treasures[chapter], x + 94, y + 196, 12);
        hud.Text(spec.Name, x + 20, y + 316, Teal, 3);
        Write(spec.Effect, y + 350, Text);

        void Write(string text, float top, Color color)
        {
            foreach (var part in hud.Wrap(text, 320, 3))
            {
                hud.Text(part, x + 20, top, color);
                top += 28;
            }
        }
    }

    public void DrawArrow(Vector2 place, string text, bool isInside)
    {
        for (var i = 0; i < 6; i++)
        {
            hud.Rectangle(place.X - 6 + i, place.Y - 14 + (i * 2), 13 - (2 * i), 2, Teal);
        }

        if (!isInside || text.Length > 0)
        {
            hud.CenteredText(text, place.X, place.Y - 28, Text);
        }
    }

    public void DrawPrompt(string button, string text, float width, float height)
    {
        var size = hud.Measure($"{button}   {text}", 3) + 40;
        hud.Rectangle((width - size) / 2, height - 170, size, 40, Panel * 0.86f);
        hud.Text(button, ((width - size) / 2) + 18, height - 160, Gold, 3);
        hud.Text(text, ((width - size) / 2) + 18 + hud.Measure($"{button}   ", 3), height - 160, Text, 3);
    }

    public void DrawNotice(string text, Color color, float width, float strength)
    {
        var size = hud.Measure(text, 3) + 40;
        hud.Rectangle((width - size) / 2, 118, size, 42, Panel * (0.86f * strength));
        hud.CenteredText(text, width / 2, 129, color * strength, 3);
    }

    /// <summary>
    /// Gets the place of the face in a talk, in units of the screen.
    /// </summary>
    public static Rectangle GetPortrait(float width, float height)
    {
        return new Rectangle((int)(width / 2) - 460, (int)height - 210, 170, 170);
    }

    public void DrawTalk(Line line, int letters, InputReader input, float width, float height)
    {
        var x = (width / 2) - 480;
        var hasFace = line.Speaker != Speaker.Narrator;
        // leaves a hole for the face, which is drawn in the world before
        if (hasFace)
        {
            var face = GetPortrait(width, height);
            hud.Rectangle(x, height - 230, 20, 210, Panel);
            hud.Rectangle(face.X, height - 230, face.Width, 20, Panel);
            hud.Rectangle(face.X, face.Bottom, face.Width, 20, Panel);
            hud.Rectangle(face.Right, height - 230, 960 - 190, 210, Panel);
        }
        else
        {
            hud.Rectangle(x, height - 230, 960, 210, Panel);
        }

        var left = x + (hasFace ? 215 : 40);
        if (hasFace)
        {
            var color = line.Speaker switch { Speaker.Tock => Gold, Speaker.Dot => new Color(126, 170, 226), _ => new Color(150, 190, 110) };
            hud.Text(Story.GetName(line.Speaker), left, height - 212, color, 3);
        }

        var y = height - (hasFace ? 172 : 190);
        var rest = letters;
        foreach (var row in hud.Wrap(line.Text, hasFace ? 710 : 880, 3))
        {
            hud.Text(row[..Math.Clamp(rest, 0, row.Length)], left, y, Text, 3);
            rest -= row.Length;
            y += 34;
        }

        var hint = $"{Name(input, "A", "Space")}: next    {Name(input, "Start", "Enter")}: skip";
        hud.Text(hint, x + 940 - hud.Measure(hint, 2), height - 42, Soft);
    }

    /// <summary>
    /// Draws the six weapons in a circle, with the chosen one in the middle.
    /// </summary>
    public void DrawWheel(Profile profile, WeaponKind chosen, float width, float height)
    {
        hud.Rectangle(0, 0, width, height, Color.Black * 0.35f);
        var center = new Vector2(width / 2, height / 2);
        foreach (var spec in WeaponSpec.All)
        {
            var place = center + (GetWheelWay((int)spec.Kind) * 190);
            var weapon = profile.Get(spec.Kind);
            var isChosen = spec.Kind == chosen && weapon is not null;
            hud.Rectangle(place.X - 62, place.Y - 44, 124, 88, isChosen ? Gold : Panel);
            hud.Rectangle(place.X - 59, place.Y - 41, 118, 82, isChosen ? Chosen : Panel);
            if (weapon is null)
            {
                hud.CenteredText("?", place.X, place.Y - 14, Soft * 0.6f, 4);
                continue;
            }

            DrawIcon(spec.Kind, place.X - 35, place.Y - 34, 5);
            hud.CenteredText($"{(int)weapon.Ammo}", place.X, place.Y + 18, weapon.Ammo < 1 ? s_low : Text);
        }

        if (profile.Get(chosen) is { } current)
        {
            hud.CenteredText(current.Name, center.X, center.Y - 22, Gold, 3);
            hud.CenteredText($"Level {current.Level}", center.X, center.Y + 8, Text);
        }
    }

    public static Vector2 GetWheelWay(int index)
    {
        var angle = index * MathHelper.TwoPi / WeaponSpec.All.Count;
        return new Vector2(MathF.Sin(angle), -MathF.Cos(angle));
    }

    public void DrawShop(Mission mission, int row, int column, InputReader input, float width, float height)
    {
        var profile = mission.Profile;
        var (x, y) = ((width / 2) - 480, (height / 2) - 300);
        hud.Rectangle(x, y, 960, 600, Panel);
        hud.Text("The stall of Dot", x + 30, y + 24, Gold, 4);
        hud.Text($"{profile.Cogs} cogs", x + 600, y + 32, Gold, 3);
        hud.Text($"{profile.Glass} glass", x + 780, y + 32, Teal, 3);

        var spot = y + 84;
        DrawRow("Fill all the ammo", profile.AmmoPrice == 0 ? "Full" : $"{Math.Min(profile.AmmoPrice, Math.Max(1, profile.Cogs))} cogs", 0, profile is { AmmoPrice: > 0, Cogs: > 0 }, null);
        DrawRow($"Better armor {profile.Armor}/{Profile.LastArmor}", profile.ArmorPrice is { } price ? $"{price} cogs" : "Best", 1, profile.ArmorPrice <= profile.Cogs, null);
        foreach (var spec in WeaponSpec.All)
        {
            var weapon = profile.Get(spec.Kind);
            var isForSale = profile.IsOnSale(spec.Kind);
            var state = weapon is not null ? $"Level {weapon.Level}" : isForSale ? $"{spec.Price} cogs" : "Later";
            DrawRow(weapon?.Name ?? (isForSale ? spec.Name : "???"), state, 2 + (int)spec.Kind, weapon is not null || (isForSale && spec.Price <= profile.Cogs), weapon is not null || isForSale ? spec.Kind : null);
        }

        hud.Rectangle(x + 460, y + 84, 470, 440, Chosen * 0.55f);
        DrawDetails(profile, row, column, x + 485, y + 104);
        var hint = $"{Name(input, "A", "Space")}: buy    {Name(input, "B", "Escape")}: close" + (row >= 2 && profile.Get((WeaponKind)(row - 2)) is not null ? "    Left, right: choose an upgrade" : "");
        hud.CenteredText(hint, width / 2, y + 560, Soft);

        void DrawRow(string name, string state, int index, bool canBuy, WeaponKind? icon)
        {
            hud.Rectangle(x + 30, spot, 410, 48, index == row ? Chosen : Panel);
            if (index == row)
            {
                hud.Rectangle(x + 30, spot, 5, 48, Gold);
            }

            if (icon is { } kind)
            {
                DrawIcon(kind, x + 46, spot + 10, 3.4f);
            }

            hud.Text(name, x + 106, spot + 16, index == row ? Text : Soft);
            hud.Text(state, x + 428 - hud.Measure(state, 2), spot + 16, canBuy ? Gold : Soft * 0.7f);
            spot += 55;
        }
    }

    private void DrawDetails(Profile profile, int row, int column, float x, float y)
    {
        if (row < 2)
        {
            Write(row == 0 ? "Ammo" : "Armor", row == 0 ? "Fills every weapon. With few cogs, a part of it." : "Thirty more points of health, and a full repair.");
            return;
        }

        var spec = WeaponSpec.Get((WeaponKind)(row - 2));
        var weapon = profile.Get(spec.Kind);
        if (weapon is null && !profile.IsOnSale(spec.Kind))
        {
            Write("???", "Dot still works on this one. Come back in another world.");
            return;
        }

        DrawIcon(spec.Kind, x, y, 7);
        y += 76;
        Write(weapon?.Name ?? spec.Name, spec.Hint);
        y += 118;
        if (weapon is null)
        {
            hud.Text($"At level {Weapon.LastLevel}:", x, y, Soft);
            hud.Text(spec.Gift, x, y + 22, Teal, 2);
            return;
        }

        if (weapon.IsMaster)
        {
            hud.Text(spec.Gift, x, y, Teal);
        }
        else
        {
            hud.Text($"Level {weapon.Level} to {weapon.Level + 1}, learns from each hit", x, y, Soft);
            hud.Bar(x + 2, y + 24, 410, 8, weapon.Experience / weapon.NextLevel, Teal);
        }

        y += 52;
        foreach (var upgrade in Enum.GetValues<Upgrade>())
        {
            var isChosen = (int)upgrade == column;
            var left = x + ((int)upgrade * 142);
            hud.Rectangle(left, y, 134, 96, isChosen ? Gold : Panel);
            hud.Rectangle(left + 2, y + 2, 130, 92, isChosen ? Chosen : Panel);
            hud.CenteredText(upgrade.ToString(), left + 67, y + 12, isChosen ? Text : Soft);
            for (var tier = 0; tier < Weapon.LastTier; tier++)
            {
                hud.Rectangle(left + 28 + (tier * 28), y + 38, 22, 12, tier < weapon.Tiers[(int)upgrade] ? Teal : Color.Black * 0.5f);
            }

            var isFull = weapon.Tiers[(int)upgrade] >= Weapon.LastTier;
            hud.CenteredText(isFull ? "Best" : $"{Profile.GlassPrice} glass", left + 67, y + 66, !isFull && profile.Glass >= Profile.GlassPrice ? Teal : Soft * 0.7f);
        }

        void Write(string title, string text)
        {
            hud.Text(title, x, y, Gold, 3);
            var line = y + 34;
            foreach (var part in hud.Wrap(text, 420, 3))
            {
                hud.Text(part, x, line, Text);
                line += 30;
            }
        }
    }

    private static Texture2D CreateIcon(GraphicsDevice device, string[] rows, Color color)
    {
        var icon = new Texture2D(device, rows[0].Length, rows.Length);
        icon.SetData([.. rows.SelectMany(row => row).Select(sign => sign switch
        {
            '#' => new Color(84, 78, 100),
            '+' => color,
            '*' => Color.Lerp(color, new Color(250, 244, 226), 0.65f),
            _ => Color.Transparent
        })]);
        return icon;
    }

    private void DrawWeapon(Profile profile, InputReader input, float width, float height)
    {
        if (profile.Current is not { } weapon)
        {
            return;
        }

        var (x, y) = (width - 264, height - 112);
        hud.Rectangle(x, y, 244, 92, Panel * 0.78f);
        DrawIcon(weapon.Kind, x + 14, y + 12, 5);
        hud.Text($"{(int)weapon.Ammo}", x + 98, y + 14, weapon.Ammo < weapon.MaxAmmo * 0.2f ? s_low : Text, 4);
        hud.Text($"/ {weapon.MaxAmmo}", x + 106 + hud.Measure($"{(int)weapon.Ammo}", 4), y + 27, Soft);
        hud.Text($"{weapon.Name} {weapon.Level}", x + 14, y + 58, Gold);
        hud.Bar(x + 16, y + 79, 212, 4, weapon.IsMaster ? 1 : weapon.Experience / weapon.NextLevel, Teal);
        var aim = $"{Name(input, "Left trigger", "Right button")}: aim";
        var help = profile.Weapons.Count > 1 ? $"{aim}   {Name(input, "Y", "Tab")}: weapons" : aim;
        hud.Rectangle(x, y - 28, 244, 26, Panel * 0.78f);
        hud.Text(help, x + 14, y - 25, Soft);
    }

    private void DrawGoal(Mission mission, float width)
    {
        var goal = mission.Goal;
        var count = mission.Total > 0 ? $"  {mission.Count}/{mission.Total}" : "";
        var text = goal.Text + count;
        var size = hud.Measure(text, 2) + 44;
        hud.Rectangle((width - size) / 2, 20, size, 34, Panel * 0.78f);
        hud.Rectangle(((width - size) / 2) + 12, 32, 8, 8, Teal);
        hud.Text(text, ((width - size) / 2) + 30, 31, Text);
    }
}
