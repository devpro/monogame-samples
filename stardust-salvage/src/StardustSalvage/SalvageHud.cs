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
        (new(176, 156, 222), ["    #####     ", "  ##+****##   ", " #++***  **#  ", " #+***    *#  ", " #++***  **#  ", "  ##+****###  ", "    #####  ## ", "            ##"]),
        (new(150, 160, 224), ["  ###         ", " #+++#    *   ", " #++++#  ***  ", " #+++++#  *   ", " #++++++###   ", " #+++++++++## ", " #**********##", "  ########### "]),
        (new(208, 104, 88), ["   ########   ", " ##********## ", "#************#", "##**********##", "#+########++*#", "#++*+++*+++*+#", " ##+*++*++*## ", "   ########   "]),
        (new(222, 128, 74), ["    ######    ", "  ##++++++##  ", " #+*#+++*#++# ", "#++++*#*++++# ", "#+*#++*++#*+##", " #++*#+#*+++# ", "  ##++++++##  ", "    ######    "])
    ];

    private readonly Texture2D[] _treasures = [.. s_treasures.Select(entry => CreateIcon(device, entry.Rows, entry.Color))];

    private readonly Texture2D _disk = CreateIcon(device,
        ["###########", "#+#****#++#", "#+#**#*#++#", "#+#****#++#", "#+++++++++#", "#+*******+#", "#+*#####*+#", "#+*******+#", "#+*#####*+#", "#+*******+#", "###########"], Teal);

    private readonly Texture2D _ammo = CreateIcon(device,
        ["  ##  ##  ##  ", " #**##**##**# ", " #++##++##++# ", " #++##++##++# ", " #++##++##++# ", "##############", "#++++++++++++#", "##############"], Gold);

    private readonly Texture2D _armor = CreateIcon(device,
        ["  ##########  ", " #**++##++++# ", " #*+++##++++# ", " #++++##++++# ", " #++++##++++# ", "  #+++##+++#  ", "   #++##++#   ", "    ######    "], new Color(134, 178, 220));

    private readonly Texture2D[] _icons = [.. s_icons.Select((rows, i) => CreateIcon(device, rows, WeaponSpec.All[i].Color))];

    public void Dispose()
    {
        foreach (var icon in _icons.Concat(_treasures).Concat([_disk, _ammo, _armor]))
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

    public void DrawTarget(Target target, Vector2 place, float strength)
    {
        const float size = 15;
        var color = Text * (0.75f * strength);
        foreach (var x in new[] { -1, 1 })
        {
            foreach (var y in new[] { -1, 1 })
            {
                hud.Rectangle(place.X + (x * size) - (x > 0 ? 7 : 0), place.Y + (y * size), 7, 2, color);
                hud.Rectangle(place.X + (x * size), place.Y + (y * size) - (y > 0 ? 7 : 0), 2, 7, color);
            }
        }

        if (target is Foe { Kind: not FoeKind.Target } or Saucer.Pylon)
        {
            hud.Bar(place.X - 24, place.Y - 32, 48, 4, target.Health / target.MaxHealth, new Color(206, 116, 100) * strength);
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

    public const int MapRow = 42;

    // fills the panel with the three rows of the longest talk
    private const int TalkSize = 5;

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
    public void DrawMap(Profile profile, int row, bool isInShip, InputReader input, float width, float height)
    {
        hud.Rectangle(0, 0, width, height, Color.Black * 0.45f);
        var place = GetMapPlace(width, height);
        hud.Rectangle(place.X - 30, place.Y - 76, 960, 640, Panel);
        hud.Text(isInShip ? "Where to fly?" : "Worlds and treasures", place.X, place.Y - 52, Gold, 4);
        for (var i = 0; i < Chapters.Count; i++)
        {
            var chapter = Chapters.Order[i];
            var y = place.Y + (i * MapRow);
            var isOpen = profile.CanVisit(chapter);
            hud.Rectangle(place.X, y, 520, MapRow - 4, i == row ? Chosen : Panel);
            if (i == row)
            {
                hud.Rectangle(place.X, y, 5, MapRow - 4, Gold);
            }

            hud.Text(isOpen ? Chapters.GetName(chapter) : "???", place.X + 22, y + 11, isOpen ? i == row ? Text : Soft : Soft * 0.5f);
            if (chapter == profile.TaleChapter && !profile.IsFinished)
            {
                hud.Rectangle(place.X + 12, y + 14, 5, 10, Teal);
            }

            if (!isOpen)
            {
                continue;
            }

            for (var star = 0; star < 3; star++)
            {
                var isFound = profile.Found.Contains($"{chapter}-{star}");
                hud.Rectangle(place.X + 350 + (star * 22), y + 12, 14, 14, isFound ? Gold : Color.Black * 0.5f);
            }

            hud.Rectangle(place.X + 422, y + 12, 14, 14, profile.Quests.Contains(chapter) ? Teal : Color.Black * 0.5f);

            if (profile.Treasures.Contains((Treasure)chapter))
            {
                hud.Picture(_treasures[chapter], place.X + 450, y + 3, 4);
            }
            else
            {
                hud.CenteredText("?", place.X + 478, y + 11, Soft * 0.7f);
            }
        }

        DrawWorld(profile, Chapters.Order[row], place.X + 545, place.Y);
        hud.CenteredText($"{Name(input, "A", "Space")}: {(isInShip ? "fly there" : "travel")}    {Name(input, "B", "Escape")}: back", width / 2, place.Y + 520, Soft);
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
        hud.Text($"Weather: {Chapters.GetWeather(chapter)}", x + 20, y + 112, Soft);
        hud.Text($"Stars: {Enumerable.Range(0, 3).Count(star => profile.Found.Contains($"{chapter}-{star}"))}/3", x + 20, y + 132, Text);
        hud.Text(profile.Quests.Contains(chapter) ? "Friend: helped" : "Friend: waits for help", x + 20, y + 152, profile.Quests.Contains(chapter) ? Teal : Soft);
        if (!profile.Treasures.Contains((Treasure)chapter))
        {
            hud.Text("Treasure: not found", x + 20, y + 176, Soft);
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

    public void DrawArrow(Vector2 place, string text, bool isInside, Color color)
    {
        for (var i = 0; i < 6; i++)
        {
            hud.Rectangle(place.X - 6 + i, place.Y - 14 + (i * 2), 13 - (2 * i), 2, color);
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

    public void DrawTalk(Line line, string friend, int letters, InputReader input, float width, float height)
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
            var color = line.Speaker switch { Speaker.Tock => Gold, Speaker.Dot => new Color(126, 170, 226), Speaker.Friend => Teal, _ => new Color(150, 190, 110) };
            hud.Text(line.Speaker == Speaker.Friend ? friend : Story.GetName(line.Speaker), left, height - 214, color, 4);
        }

        var y = height - (hasFace ? 174 : 196);
        var rest = letters;
        foreach (var row in hud.Wrap(line.Text, hasFace ? 725 : 880, TalkSize))
        {
            hud.Text(row[..Math.Clamp(rest, 0, row.Length)], left, y, Text, TalkSize);
            rest -= row.Length;
            y += 42;
        }

        var hint = $"{Name(input, "A", "Space")}: next    {Name(input, "Start", "Enter")}: skip";
        hud.Text(hint, x + 940 - hud.Measure(hint, 3), height - 44, Soft, 3);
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

    /// <summary>
    /// Gets the place of the article that turns in the stall, in units of the screen.
    /// </summary>
    public static Rectangle GetStage(float width, float height)
    {
        return new Rectangle((int)(width / 2) + 44, (int)(height / 2) - 224, 416, 190);
    }

    public void DrawShop(Profile profile, Shop shop, InputReader input, float width, float height)
    {
        const float tileWidth = 236;
        const float tileHeight = 118;
        var (x, y) = ((width / 2) - 480, (height / 2) - 310);
        var stage = GetStage(width, height);
        // leaves a hole for the article, which is drawn with the world
        hud.Rectangle(x, y, 960, stage.Y - y, Panel);
        hud.Rectangle(x, stage.Y, stage.X - x, stage.Height, Panel);
        hud.Rectangle(stage.Right, stage.Y, x + 960 - stage.Right, stage.Height, Panel);
        hud.Rectangle(x, stage.Bottom, 960, y + 620 - stage.Bottom, Panel);

        hud.Text("The stall of Dot", x + 24, y + 28, Gold, 4);
        hud.Rectangle(x + 700, y + 32, 16, 16, Gold);
        hud.Rectangle(x + 705, y + 37, 6, 6, Panel);
        hud.Text($"{profile.Cogs}", x + 726, y + 31, Text, 3);
        hud.Rectangle(x + 846, y + 31, 11, 18, Teal);
        hud.Text($"{profile.Glass}", x + 868, y + 31, Text, 3);

        for (var i = 0; i < Shop.Count; i++)
        {
            DrawTile(profile, i, i == shop.Chosen, shop.IsUpgrading, x + 24 + (i % Shop.Columns * (tileWidth + 8)), y + 86 + (i / Shop.Columns * (tileHeight + 8)), tileWidth, tileHeight);
        }

        DrawArticle(profile, shop, stage.X, stage.Bottom + 14);
        var (offer, isPossible) = shop.GetOffer();
        var top = y + 536;
        hud.Rectangle(stage.X, top, stage.Width, 46, isPossible ? Gold : Chosen);
        if (isPossible)
        {
            hud.Rectangle(stage.X + 2, top + 2, stage.Width - 4, 42, Panel);
        }

        var button = isPossible ? $"{Name(input, "A", "Space")}   " : "";
        var left = stage.X + ((stage.Width - hud.Measure(button + offer, 3)) / 2);
        hud.Text(button, left, top + 15, Gold, 3);
        hud.Text(offer, left + hud.Measure(button, 3), top + 15, isPossible ? Text : Soft, 3);
        hud.CenteredText($"{Name(input, "B", "Escape")}: {(shop.IsUpgrading ? "back to the articles" : "leave the stall")}", stage.X + (stage.Width / 2f), y + 594, Soft);
    }

    /// <summary>
    /// Tells for a moment that the game is saved.
    /// </summary>
    public void DrawSaved(bool isDone, float width, float strength)
    {
        hud.Rectangle(width - 214, 72, 194, 38, Panel * (0.78f * strength));
        hud.Picture(_disk, width - 202, 79, 2, Color.White * strength);
        hud.Text(isDone ? "Game saved" : "The save failed", width - 168, 85, (isDone ? Teal : s_low) * strength);
    }

    private void DrawTile(Profile profile, int index, bool isChosen, bool isLeft, float x, float y, float width, float height)
    {
        var spec = index >= Shop.FirstWeapon ? WeaponSpec.All[index - Shop.FirstWeapon] : null;
        var weapon = spec is null ? null : profile.Get(spec.Kind);
        var isLocked = spec is not null && weapon is null && !profile.IsOnSale(spec.Kind);
        hud.Rectangle(x, y, width, height, isChosen ? isLeft ? Soft : Gold : Chosen * 0.6f);
        hud.Rectangle(x + 3, y + 3, width - 6, height - 6, isChosen ? Chosen : new Color(42, 39, 60));
        if (isLocked)
        {
            hud.CenteredText("?", x + 56, y + 28, Soft * 0.6f, 5);
            hud.Text("Not ready yet", x + 16, y + 92, Soft * 0.8f);
            return;
        }

        if (spec is null)
        {
            hud.Picture(index == Shop.Ammo ? _ammo : _armor, x + 16, y + 18, 5.6f);
        }
        else
        {
            DrawIcon(spec.Kind, x + 16, y + 18, 5.6f);
        }

        var name = index == Shop.Ammo ? "Ammo" : index == Shop.Armor ? "Armor" : weapon?.Name ?? spec!.Name;
        hud.Text(name, x + 16, y + 92, Text);
        if (weapon is not null)
        {
            // shows a full mark for each level, which is read faster than a number
            for (var i = 0; i < Weapon.LastLevel; i++)
            {
                hud.Rectangle(x + width - 98 + (i * 17), y + 94, 13, 8, i < weapon.Level ? Teal : Color.Black * 0.45f);
            }

            return;
        }

        var price = index == Shop.Ammo ? profile.AmmoPrice : index == Shop.Armor ? profile.ArmorPrice ?? 0 : spec!.Price;
        var text = price > 0 ? $"{price}" : index == Shop.Ammo ? "Full" : "Best";
        var left = x + width - 16 - hud.Measure(text, 3);
        var canPay = price > 0 && (index == Shop.Ammo ? profile.Cogs > 0 : price <= profile.Cogs);
        hud.Text(text, left, y + 89, price > 0 ? canPay ? Gold : s_low : Soft, 3);
        if (price > 0)
        {
            hud.Rectangle(left - 22, y + 91, 13, 13, canPay ? Gold : s_low);
            hud.Rectangle(left - 18, y + 95, 5, 5, Panel);
        }

        if (spec is not null)
        {
            hud.Rectangle(x + width - 62, y + 14, 46, 24, Teal);
            hud.Rectangle(x + width - 60, y + 16, 42, 20, Panel);
            hud.CenteredText("New", x + width - 39, y + 20, Teal);
        }
    }

    private void DrawArticle(Profile profile, Shop shop, float x, float y)
    {
        var (spec, weapon) = (shop.Spec, shop.Weapon);
        if (spec is null)
        {
            var isAmmo = shop.Chosen == Shop.Ammo;
            hud.Text(isAmmo ? "Ammo" : "Armor", x, y, Gold, 4);
            Write(isAmmo ? "Fills every weapon." : "More health, and a full repair.", y + 42);
            if (isAmmo)
            {
                var line = y + 84;
                foreach (var owned in profile.Weapons)
                {
                    hud.Text(owned.Name, x, line, Soft);
                    hud.Bar(x + 130, line + 2, 280, 9, owned.Ammo / owned.MaxAmmo, owned.Ammo < owned.MaxAmmo * 0.2f ? s_low : Teal);
                    line += 26;
                }
            }
            else
            {
                DrawChange("Health", (int)profile.MaxHealth, profile.ArmorPrice is null ? null : (int)profile.MaxHealth + Profile.ArmorHealth, "", profile.Armor, Profile.LastArmor, y + 96, false);
            }

            return;
        }

        if (weapon is null && !profile.IsOnSale(spec.Kind))
        {
            hud.Text("???", x, y, Gold, 4);
            Write("Dot still works on this one. Come back later.", y + 42);
            return;
        }

        hud.Text(weapon?.Name ?? spec.Name, x, y, Gold, 4);
        if (weapon is null)
        {
            Write(spec.Hint, y + 42);
            hud.Text($"At level {Weapon.LastLevel}: {spec.Gift.ToLowerInvariant()}", x, y + 120, Teal);
            return;
        }

        var level = weapon.IsMaster ? "Best level" : $"Level {weapon.Level}";
        hud.Text(level, x + 412 - hud.Measure(level, 2), y + 8, Soft);
        hud.Bar(x + 2, y + 36, 410, 6, weapon.IsMaster ? 1 : weapon.Experience / weapon.NextLevel, Teal);
        foreach (var upgrade in Enum.GetValues<Upgrade>())
        {
            var tier = weapon.Tiers[(int)upgrade];
            var next = tier < Weapon.LastTier ? Weapon.GetValue(weapon.WithUpgrade(upgrade), upgrade) : (int?)null;
            var name = upgrade switch { Upgrade.Power => "Damage", Upgrade.Pockets => "Ammo", _ => "Speed" };
            DrawChange(name, Weapon.GetValue(weapon, upgrade), next, upgrade == Upgrade.Pace ? "%" : "", tier, Weapon.LastTier, y + 58 + ((int)upgrade * 50), shop.IsUpgrading && upgrade == shop.Upgrade);
        }

        void DrawChange(string name, int now, int? next, string unit, int tier, int last, float top, bool isChosen)
        {
            hud.Rectangle(x, top, 414, 44, isChosen ? Gold : Chosen * 0.6f);
            hud.Rectangle(x + 2, top + 2, 410, 40, isChosen ? Chosen : new Color(42, 39, 60));
            hud.Text(name, x + 14, top + 16, Text);
            for (var i = 0; i < last; i++)
            {
                hud.Rectangle(x + 112 + (i * 26), top + 17, 20, 10, i < tier ? Teal : Color.Black * 0.5f);
            }

            var result = next is { } better ? $"{better}{unit}" : "Best";
            hud.Text(result, x + 400 - hud.Measure(result, 3), top + 14, next is null ? Soft : Teal, 3);
            hud.Text($"{now}{unit}", x + 262, top + 14, Text, 3);
            if (next is not null)
            {
                hud.Text(">", x + 328, top + 14, Soft, 3);
            }
        }

        void Write(string text, float line)
        {
            foreach (var part in hud.Wrap(text, 414, 3))
            {
                hud.Text(part, x, line, Text, 3);
                line += 28;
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
        if (mission.Errand is not { IsActive: true } errand)
        {
            return;
        }

        // shows the quest under the goal, in the color of its light
        var time = errand.Quest.Time > 0 ? $"  {MathF.Ceiling(errand.TimeLeft):0} s" : "";
        text = $"{errand.Quest.Text}  {errand.Count}/{errand.Total}{time}";
        size = hud.Measure(text, 2) + 44;
        hud.Rectangle((width - size) / 2, 58, size, 34, Panel * 0.78f);
        hud.Rectangle(((width - size) / 2) + 12, 70, 8, 8, Gold);
        hud.Text(text, ((width - size) / 2) + 30, 69, errand.Quest.Time > 0 && errand.TimeLeft < 6 ? s_low : Text);
    }
}
