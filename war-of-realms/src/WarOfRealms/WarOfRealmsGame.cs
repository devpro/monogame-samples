using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Drawing;

namespace WarOfRealms;

/// <summary>
/// Reads the orders of the player, and shows the map, the panels and the menus.
/// </summary>
public sealed class WarOfRealmsGame : SampleGame
{
    private const float NearestView = 16;
    private const float FarthestView = 47;
    private const float ActionTime = 0.12f;
    private const int BarHeight = 124;
    private const int ButtonWidth = 200;
    private const int ButtonHeight = 40;

    private static readonly Color s_text = new(226, 222, 212);
    private static readonly Color s_dim = new(160, 158, 160);
    private static readonly Color s_gold = new(222, 184, 108);
    private static readonly Color s_good = new(140, 190, 132);
    private static readonly Color s_bad = new(206, 112, 96);
    private static readonly Color s_panel = new(18, 20, 30);
    private static readonly RealmKind[] s_realms = [RealmKind.Aldermark, RealmKind.Skarholm, RealmKind.Solmere];

    private static readonly string[] s_story =
    [
        "The Hollow wakes in the east. Two ways to win:",
        "",
        "1. The heroes find the 3 shards of the star,",
        "   then stay 2 turns at the Star Well.",
        "",
        "2. The armies take Hollow Keep. Much harder!",
        "",
        "Protect the capital: without it, the war is lost."
    ];

    private static readonly string[] s_help =
    [
        "Number      Soldiers in the region. Grey: they are tired",
        "Red border  The enemy can take this region now",
        "Win 70%     The chance to win an attack",
        "Risk 20%    The chance that the Hollow finds the heroes",
        "Gold star   A shard to find",
        "",
        "Regions give gold, and a whole land gives 3 more.",
        "The heroes heal when they rest in a friendly region.",
        "Armies can cross the green land of the allies."
    ];

    private static readonly string[] s_pauseRows = ["Go on", "Back to the menu", "Quit the game"];

    private readonly WarSave _save;
    private readonly List<(string Text, Color Color)> _log = [];
    private readonly Queue<WarEvent> _marches = [];
    private MapView _view = null!;
    private WarSounds? _sounds;
    private War _war;
    private Screen _screen;
    private bool _hasSave;
    private int _row;
    private int _pauseRow;
    private int _realm;
    private Challenge _challenge = Challenge.Fair;
    private bool _hasGuide = true;
    private Guide? _guide;
    private Advice _advice = new(AdviceKind.EndTurn, 0, 0);
    private int _cursor;
    private int _selected = -1;
    private bool _leadsCompany;
    private int _count = 1;
    private float _delay;
    private float _newsTime = 10;
    private string _news = "";
    private Point _lastMouse;
    private Vector2 _dragStart;

    public WarOfRealmsGame(SampleOptions options)
        : base("War of Realms", options)
    {
        LeavesOnEscape = false;
        Background = MapView.Sea;
        Input.MapStickToArrows();
        Input.Map(Buttons.A, Keys.Space);
        Input.Map(Buttons.B, Keys.Back);
        Input.Map(Buttons.Y, Keys.C);
        Input.Map(Buttons.X, Keys.X);
        Input.Map(Buttons.LeftShoulder, Keys.Q);
        Input.Map(Buttons.RightShoulder, Keys.E);
        Input.Map(Buttons.DPadUp, Keys.D1);
        Input.Map(Buttons.DPadLeft, Keys.D2);
        Input.Map(Buttons.DPadDown, Keys.D3);
        Input.Map(Buttons.DPadRight, Keys.D4);
        // leaves the war of the user alone when a script plays
        _save = new WarSave(options.IsScripted ? null : WarSave.DefaultPath);
        _war = new War(Random, RealmKind.Aldermark);
    }

    private enum Screen
    {
        Menu,
        Story,
        Map,
        Pause,
        End
    }

    private bool IsHurried => Input.IsDown(Keys.Space) || Input.IsMouseDown;

    private int MenuRows => _hasSave ? 6 : 5;

    protected override void LoadContent()
    {
        base.LoadContent();
        // follows the size of a tile, which is small here
        (Stage.ShadeReach, Stage.ShadeEnd) = (0.45f, 120);
        _view = new MapView(GraphicsDevice, _war);
        _sounds = new WarSounds(Path.Combine(AppContext.BaseDirectory, "Assets", "sounds"));
        OpenMenu();
    }

    protected override void UnloadContent()
    {
        _sounds?.Dispose();
        _view.Dispose();
        base.UnloadContent();
    }

    protected override void Step(float elapsed)
    {
        _newsTime += elapsed;
        var ended = _view.Update(elapsed, _war.IsPlayerTurn ? 1.3f : IsHurried ? 5 : 1.6f);
        if (ended is { } march)
        {
            Tell(march);
        }

        switch (_screen)
        {
            case Screen.Menu:
                StepMenu();
                break;
            case Screen.Story when IsConfirmed():
                _screen = Screen.Map;
                break;
            case Screen.Pause:
                StepPause();
                break;
            case Screen.End when IsConfirmed():
                OpenMenu();
                break;
            case Screen.Map:
                StepMap(elapsed);
                break;
        }
    }

    protected override Sun? GetSun()
    {
        return new Sun(MapView.SunDirection, _view.Target, _view.Distance * 0.75f, 0.42f);
    }

    protected override void DrawWorld()
    {
        _view.Draw(CreateProjection(38, 1, 200), Shapes, _screen == Screen.Map ? _cursor : -1, GetOrigin(), _screen == Screen.Map ? GetTargets() : []);
    }

    protected override void DrawHud()
    {
        if (_screen != Screen.Menu)
        {
            DrawNumbers();
        }

        switch (_screen)
        {
            case Screen.Menu:
                DrawMenu();
                break;
            case Screen.Story:
                DrawPage("The last star", s_story, $"{Confirm}: begin");
                break;
            case Screen.Pause:
                DrawPage("Pause", ["", "", "", "", "", "", "", .. s_help], "The war is saved at the start of each turn");
                for (var i = 0; i < s_pauseRows.Length; i++)
                {
                    var area = GetPauseRow(i);
                    Hud.Rectangle(area.X, area.Y, area.Width, area.Height, Color.White * (i == _pauseRow ? 0.1f : 0.03f));
                    Hud.Text(i == _pauseRow ? $"{Confirm}: {s_pauseRows[i]}" : s_pauseRows[i], area.X + 14, area.Y + 9, i == _pauseRow ? s_gold : s_text, 3);
                }

                break;
            case Screen.End:
                DrawEnd();
                break;
            case Screen.Map:
                DrawStatus();
                DrawRegion();
                DrawOrders();
                DrawChances();
                DrawPrompt();
                DrawName();
                DrawLog();
                DrawNews();
                break;
        }
    }

    private string Confirm => Name("A", "Space", "Click");

    /// <summary>
    /// Picks the name for the device that the player uses now, because a pad can stay connected while the mouse plays.
    /// </summary>
    private string Name(string pad, string key, string mouse)
    {
        return Input.Device switch { InputDevice.GamePad => pad, InputDevice.Keyboard => key, _ => mouse };
    }

    private bool IsConfirmed()
    {
        return Input.IsPressed(Keys.Space, Keys.Enter) || Input.IsClicked;
    }

    private void OpenMenu()
    {
        _screen = Screen.Menu;
        var saved = _save.Load(Random);
        _hasSave = saved is not null;
        _row = 0;
        _view.Target = new Vector3(25, 0, 18);
        _view.Distance = FarthestView;
        ShowWar(saved ?? new War(Random, s_realms[_realm], _challenge));
    }

    private void ShowWar(War war)
    {
        _war = war;
        _view.Show(war);
        _marches.Clear();
        _log.Clear();
        _cursor = war.GetCapital(war.Player).Index;
        _advice = Advisor.Get(war);
        // forgets where the mouse rests, so that it does not take the cursor away from a pad
        _lastMouse = Input.MousePosition;
        Cancel();
    }

    private void StepMenu()
    {
        var first = _hasSave ? 0 : 1;
        var move = (Input.IsRepeated(Keys.Down, Keys.S, Keys.D3) ? 1 : 0) - (Input.IsRepeated(Keys.Up, Keys.W, Keys.D1) ? 1 : 0);
        _row = (_row + move + MenuRows) % MenuRows;
        var change = (Input.IsRepeated(Keys.Right, Keys.D, Keys.D4) ? 1 : 0) - (Input.IsRepeated(Keys.Left, Keys.A, Keys.D2) ? 1 : 0);
        var isConfirmed = Input.IsPressed(Keys.Space, Keys.Enter);
        for (var i = 0; i < MenuRows; i++)
        {
            if (GetMenuRow(i).Contains(GetMouse()))
            {
                _row = HasMouseMoved() || Input.IsClicked ? i : _row;
                isConfirmed |= Input.IsClicked;
            }
        }

        switch (_row + first)
        {
            case 0 when isConfirmed:
                _guide = _hasGuide && _war.Turn == 1 ? new Guide() : null;
                _screen = Screen.Map;
                Say($"Turn {_war.Turn}");
                break;
            case 2:
                _realm = (_realm + change + (isConfirmed ? 1 : 0) + s_realms.Length) % s_realms.Length;
                break;
            case 3:
                _challenge = (Challenge)(((int)_challenge + change + (isConfirmed ? 1 : 0) + 3) % 3);
                break;
            case 4:
                _hasGuide ^= change != 0 || isConfirmed;
                break;
            case 1 when isConfirmed:
                _guide = _hasGuide ? new Guide() : null;
                ShowWar(new War(Random, s_realms[_realm], _challenge));
                _save.Store(_war);
                _screen = Screen.Story;
                break;
            case 5 when isConfirmed:
                Exit();
                break;
        }

        if (Input.IsPressed(Keys.Escape))
        {
            Exit();
        }
    }

    private void StepPause()
    {
        var move = (Input.IsRepeated(Keys.Down, Keys.S, Keys.D3) ? 1 : 0) - (Input.IsRepeated(Keys.Up, Keys.W, Keys.D1) ? 1 : 0);
        _pauseRow = (_pauseRow + move + s_pauseRows.Length) % s_pauseRows.Length;
        var isConfirmed = Input.IsPressed(Keys.Space, Keys.Enter);
        for (var i = 0; i < s_pauseRows.Length; i++)
        {
            if (GetPauseRow(i).Contains(GetMouse()))
            {
                _pauseRow = HasMouseMoved() || Input.IsClicked ? i : _pauseRow;
                isConfirmed |= Input.IsClicked;
            }
        }

        if (Input.IsPressed(Keys.Escape, Keys.Back) || (isConfirmed && _pauseRow == 0))
        {
            _screen = Screen.Map;
        }
        else if (isConfirmed && _pauseRow == 1)
        {
            OpenMenu();
        }
        else if (isConfirmed)
        {
            Exit();
        }
    }

    private void StepMap(float elapsed)
    {
        MoveView(elapsed);
        if (Input.IsPressed(Keys.Escape) || (Input.IsClicked && GetLeaveButton().Contains(GetMouse())))
        {
            _pauseRow = 0;
            _screen = Screen.Pause;
            return;
        }

        if (!_view.IsBusy && _marches.TryDequeue(out var march))
        {
            _view.Start(march);
        }

        // takes the next order of the player during a walk, because a lost key press is annoying
        if (_view.IsBusy && !_war.IsPlayerTurn)
        {
            return;
        }

        if (_war.Status != WarStatus.Playing)
        {
            _save.Clear();
            _screen = Screen.End;
            return;
        }

        if (!_war.IsPlayerTurn)
        {
            _delay -= elapsed * (IsHurried ? 5 : 1);
            if (_delay <= 0)
            {
                _delay = ActionTime;
                _war.PlayNext();
                ReadEvents();
                if (_war.IsPlayerTurn)
                {
                    _save.Store(_war);
                }
            }

            return;
        }

        ReadOrders();
    }

    private void ReadOrders()
    {
        var direction = new Vector2(
            (Input.IsRepeated(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsRepeated(Keys.Left, Keys.A) ? 1 : 0),
            (Input.IsRepeated(Keys.Down, Keys.S) ? 1 : 0) - (Input.IsRepeated(Keys.Up, Keys.W) ? 1 : 0));
        if (direction != Vector2.Zero)
        {
            MoveCursor(_war.Board.FindRegion(_cursor, direction));
        }

        var isOverPanel = IsOverPanel();
        if (!isOverPanel && (HasMouseMoved() || Input.IsClicked) && FindRegion(Input.MousePosition) is >= 0 and var pointed)
        {
            MoveCursor(pointed);
        }

        if (Input.IsPressed(Keys.Enter) || (Input.IsClicked && GetEndButton().Contains(GetMouse())))
        {
            Cancel();
            _war.EndTurn();
            ReadEvents();
            _delay = 0;
            return;
        }

        if (Input.IsPressed(Keys.X) || (Input.IsClicked && GetGuideArea(ScreenWidth).Contains(GetMouse())))
        {
            ShowAdvice();
            return;
        }

        if (Input.IsPressed(Keys.C) || (Input.IsClicked && GetCompanyButton().Contains(GetMouse())))
        {
            SelectCompany();
        }

        if (Input.IsPressed(Keys.Back) || (Input.IsRightClicked && !isOverPanel))
        {
            Cancel();
        }

        var change = (Input.IsRepeated(Keys.E) ? 1 : 0) - (Input.IsRepeated(Keys.Q) ? 1 : 0);
        if (_selected >= 0)
        {
            _count = MathHelper.Clamp(_count + change, 1, Math.Max(1, GetSpare(_selected)));
        }

        for (var i = 0; i < 4; i++)
        {
            if (Input.IsPressed(Keys.D1 + i) || (Input.IsClicked && GetActionRow(i).Contains(GetMouse())))
            {
                Buy(i);
            }
        }

        if (Input.IsPressed(Keys.Space) || (Input.IsClicked && !isOverPanel && FindRegion(Input.MousePosition) == _cursor))
        {
            ConfirmCursor();
        }
    }

    private void Buy(int action)
    {
        // buys for the region of the cursor, so that a purchase needs no selection
        var isDone = action == 0 ? _war.Recruit(_cursor) : _war.Build(_cursor, (Building)action);
        if (isDone)
        {
            ReadEvents();
        }
    }

    private void ConfirmCursor()
    {
        if (_leadsCompany)
        {
            var isHome = _cursor == _war.Company.Region;
            if (_war.MoveCompany(_cursor) || isHome)
            {
                Cancel();
                ReadEvents();
            }
        }
        else if (_selected >= 0 && _war.CanMove(_selected, _cursor, _count))
        {
            var from = _selected;
            _war.Move(from, _cursor, _count);
            Cancel();
            ReadEvents();
        }
        else if (_selected == _cursor)
        {
            Cancel();
        }
        else if (_war.Provinces[_cursor].Owner == _war.Player)
        {
            _selected = _cursor;
            _guide?.NoticePick(false);
            _count = Math.Max(1, GetSpare(_cursor));
        }
        else
        {
            Cancel();
        }
    }

    private void SelectCompany()
    {
        var wasLeading = _leadsCompany;
        Cancel();
        if (!wasLeading && _war.Company is { IsAlive: true, HasMoved: false })
        {
            _leadsCompany = true;
            _guide?.NoticePick(true);
            MoveCursor(_war.Company.Region);
        }
    }

    private void Cancel()
    {
        (_selected, _leadsCompany) = (-1, false);
    }

    private void MoveCursor(int region)
    {
        _cursor = region;
    }

    private int GetSpare(int region)
    {
        return Math.Min(_war.Provinces[region].Ready, _war.Provinces[region].Soldiers - 1);
    }

    private int GetOrigin()
    {
        return _leadsCompany ? _war.Company.Region : _selected;
    }

    private List<int> GetTargets()
    {
        return _leadsCompany ? [.. _war.Board.GetNeighbors(_war.Company.Region)]
            : _selected >= 0 ? [.. _war.GetReach(_selected).Where(region => _war.CanMove(_selected, region, Math.Min(_count, GetSpare(_selected))))] : [];
    }

    private void ReadEvents()
    {
        _advice = Advisor.Get(_war);
        foreach (var item in _war.TakeEvents())
        {
            _guide?.Notice(item, _war.Player);
            if (item.Kind is WarEventKind.March or WarEventKind.Conquest or WarEventKind.Defence)
            {
                _marches.Enqueue(item);
            }
            else if (item.Realm == _war.Player || item.Kind is not (WarEventKind.Recruit or WarEventKind.Build))
            {
                Tell(item);
            }
        }
    }

    private void Tell(WarEvent item)
    {
        _sounds?.Play(item.Kind);
        var (realm, other) = (RealmStyle.Get(item.Realm).Name, RealmStyle.Get(item.Other).Name);
        var place = _war.Board.Regions[item.To].Name;
        switch (item.Kind)
        {
            case WarEventKind.Conquest:
                Log($"{realm} takes {place}, and loses {item.Fallen}", item.Realm);
                if (item.Realm == _war.Player)
                {
                    Say($"{place} is yours! The army rests this turn");
                }
                else if (item.Other == _war.Player)
                {
                    Say($"{place} is lost");
                }

                break;
            case WarEventKind.Defence:
                Log($"{place} holds: {realm} loses {item.Soldiers}, {other} {item.Fallen}", item.Other);
                break;
            case WarEventKind.Shard:
                Say($"The heroes have {item.Soldiers} of {War.ShardCount} shards");
                Log($"A shard of the star was in {place}", item.Realm);
                break;
            case WarEventKind.CompanyHurt:
                Say("The Hollow found the heroes");
                Log($"The heroes lose {item.Soldiers} heart{(item.Soldiers > 1 ? "s" : "")} in {place}", RealmKind.Hollow);
                break;
            case WarEventKind.CompanyLost:
                Say("The heroes are lost. Only Hollow Keep remains");
                Log($"The heroes fell in {place}", RealmKind.Hollow);
                break;
            case WarEventKind.CompanyHealed:
                Log("The heroes rest, and get a heart back", item.Realm);
                break;
            case WarEventKind.Turn when _newsTime > 0.5f:
                Say($"Turn {_war.Turn}");
                break;
            case WarEventKind.Awakening:
                Say("The Hollow is awake");
                break;
        }
    }

    private void Log(string text, RealmKind realm)
    {
        _log.Add((text, Color.Lerp(_view.GetColor(realm), Color.White, 0.35f)));
        if (_log.Count > 4)
        {
            _log.RemoveAt(0);
        }
    }

    private void Say(string news)
    {
        (_news, _newsTime) = (news, 0);
    }

    private void MoveView(float elapsed)
    {
        var hold = Input.RightTrigger - Input.LeftTrigger + (Input.IsDown(Keys.PageUp) ? 1 : 0) - (Input.IsDown(Keys.PageDown) ? 1 : 0);
        var zoom = (Input.WheelMove / 60f) + (hold * 22 * elapsed);
        _view.Distance = MathHelper.Clamp(_view.Distance - zoom, NearestView, FarthestView);
        var move = new Vector2(Input.RightStick.X, -Input.RightStick.Y) * _view.Distance * 0.8f * elapsed;
        if (Input.IsRightMouseDown)
        {
            move -= (Input.MousePosition.ToVector2() - _dragStart) * _view.Distance / 1000;
        }

        _dragStart = Input.MousePosition.ToVector2();
        _view.Target += new Vector3(move.X, 0, move.Y);
        if (Input.IsDown(Keys.Up, Keys.Down, Keys.Left, Keys.Right, Keys.W, Keys.A, Keys.S, Keys.D))
        {
            // follows the cursor of the keys, but not the mouse, which would push the map away
            var place = MapView.GetArmyPlace(_war.Board.Regions[_cursor]);
            _view.Target = Vector3.Lerp(_view.Target, place, 1 - MathF.Exp(-4 * elapsed));
        }

        // shows less sea when the view is far
        var room = (FarthestView - _view.Distance) / (FarthestView - NearestView);
        _view.Target = Vector3.Clamp(_view.Target, new Vector3(25 - (22 * room), 0, 18 - (13 * room)), new Vector3(25 + (22 * room), 0, 18 + (10 * room)));
    }

    private bool HasMouseMoved()
    {
        var hasMoved = Input.MousePosition != _lastMouse;
        _lastMouse = Input.MousePosition;
        return hasMoved;
    }

    private Point GetMouse()
    {
        return new Point((int)(Input.MousePosition.X / Hud.Scale), (int)(Input.MousePosition.Y / Hud.Scale));
    }

    private int FindRegion(Point position)
    {
        var projection = CreateProjection(38, 1, 200);
        var mouse = position.ToVector2();
        var near = GraphicsDevice.Viewport.Unproject(new Vector3(mouse, 0), projection, _view.View, Matrix.Identity);
        var far = GraphicsDevice.Viewport.Unproject(new Vector3(mouse, 1), projection, _view.View, Matrix.Identity);
        var ground = near + ((far - near) * (near.Y / (near.Y - far.Y)));
        return _war.Board.GetRegion(Board.GetHexes().MinBy(hex => Vector2.DistanceSquared(Board.GetPosition(hex), new Vector2(ground.X, ground.Z))));
    }

    private bool IsOverPanel()
    {
        var mouse = GetMouse();
        return mouse.Y < 40 || (GetLesson() is not null && GetGuideArea(ScreenWidth).Contains(mouse)) || mouse.Y > ScreenHeight - BarHeight;
    }

    private Rectangle GetMenuRow(int row)
    {
        return new Rectangle(70, 280 + (row * 66), 560, 58);
    }

    private Rectangle GetPauseRow(int row)
    {
        return new Rectangle((ScreenWidth / 2) - 380, (ScreenHeight / 2) - 160 + (row * 44), 760, 40);
    }

    private Rectangle GetLeaveButton()
    {
        return new Rectangle(ScreenWidth - 156, 3, 150, 30);
    }

    private Rectangle GetEndButton()
    {
        return new Rectangle(ScreenWidth - ButtonWidth - 12, ScreenHeight - ButtonHeight - 14, ButtonWidth, ButtonHeight);
    }

    private Rectangle GetCompanyButton()
    {
        return new Rectangle(ScreenWidth - ButtonWidth - 12, ScreenHeight - (2 * ButtonHeight) - 26, ButtonWidth, ButtonHeight);
    }

    private Rectangle GetActionRow(int row)
    {
        return new Rectangle(400 + (row % 2 * 326), ScreenHeight - 112 + (row / 2 * 52), 318, 46);
    }

    private void DrawMenu()
    {
        Hud.Rectangle(0, 0, 660, ScreenHeight, s_panel * 0.82f);
        Hud.Text("War of Realms", 70, 90, s_gold, 7);
        Hud.Text("Armies hold the line. Heroes carry the star.", 72, 170, s_text);
        var realm = RealmStyle.Get(s_realms[_realm]);
        (string Title, string Text)[] rows =
        [
            ($"Go on: turn {_war.Turn}", RealmStyle.Get(_war.Player).Name),
            ("Start a new war", _hasSave ? "Replaces the war in progress" : "One map, about 12 to 20 turns"),
            ($"Realm: < {realm.Name} >", $"{realm.Leader}: {realm.Description}"),
            ($"Challenge: < {_challenge} >", _challenge switch { Challenge.Calm => "The Hollow is poor", Challenge.Fair => "The Hollow is strong", _ => "The Hollow is rich" }),
            ($"Guide: < {(_hasGuide ? "On" : "Off")} >", "Teaches the orders, then gives advice"),
            ("Quit", "")
        ];
        foreach (var (row, i) in rows.Skip(_hasSave ? 0 : 1).Select((row, i) => (row, i)))
        {
            var area = GetMenuRow(i);
            if (i == _row)
            {
                Hud.Rectangle(area.X - 14, area.Y - 6, area.Width, area.Height, Color.White * 0.07f);
                Hud.Rectangle(area.X - 14, area.Y - 6, 4, area.Height, s_gold);
            }

            Hud.Text(row.Title, area.X, area.Y, i == _row ? s_gold : s_text, 3);
            Hud.Text(row.Text, area.X, area.Y + 32, s_dim);
        }
    }

    private void DrawNumbers()
    {
        var projection = CreateProjection(38, 1, 200);
        var view = _view.View;
        foreach (var region in _war.Board.Regions)
        {
            var (owner, soldiers) = _view.GetShown(region.Index);
            var place = GraphicsDevice.Viewport.Project(MapView.GetArmyPlace(region) + new Vector3(0, 0, 0.75f), projection, view, Matrix.Identity) / Hud.Scale;
            var text = $"{soldiers}";
            var width = Hud.Measure(text, 2) + 10;
            var left = MathF.Round(place.X - (width / 2f));
            // warns before the first attacks too, while there is time to send help
            var isWeak = owner == _war.Player && _war.IsPlayerTurn && _war.Turn >= War.AwakeningTurn - 1 && _war.GetThreat(region.Index) > 0.5f;
            var border = isWeak ? 4 : 2;
            Hud.Rectangle(left - border, place.Y - border, width + (2 * border), 20 + (2 * border), isWeak ? s_bad : owner == _war.Player ? Color.White : s_panel * 0.85f);
            Hud.Rectangle(left, place.Y, width, 20, Color.Lerp(_view.GetColor(owner), s_panel, 0.35f));
            // is grey when nobody there can move any more in this turn
            var isTired = owner == _war.Player && _war.IsPlayerTurn && GetSpare(region.Index) <= 0;
            Hud.Text(text, left + 5, place.Y + 3, isTired ? new Color(186, 186, 190) : Color.White);
        }

        if (_war.Company.IsAlive)
        {
            var place = GraphicsDevice.Viewport.Project(_view.CompanyPlace + new Vector3(0, 2.4f, 0), projection, view, Matrix.Identity) / Hud.Scale;
            var width = Hud.Measure("Heroes", 2) + 10;
            var left = MathF.Round(place.X - (width / 2f));
            Hud.Rectangle(left, place.Y, width, 20, s_panel * 0.85f);
            Hud.Text("Heroes", left + 5, place.Y + 3, s_gold);
        }
    }

    /// <summary>
    /// Writes the chance or the risk on each region that can be reached, so that the choices are compared at a glance.
    /// </summary>
    private void DrawChances()
    {
        var projection = CreateProjection(38, 1, 200);
        var way = _leadsCompany ? _war.FindCompanyWay() : null;
        foreach (var target in GetTargets())
        {
            var isOwn = _war.Provinces[target].Owner == _war.Player;
            if (!_leadsCompany && isOwn)
            {
                continue;
            }

            var chance = _leadsCompany ? _war.GetDanger(target, true) : _war.GetChance(_selected, target, _count);
            var quality = _leadsCompany ? 1 - (chance * 2) : chance;
            var text = !_leadsCompany ? $"Win {chance:P0}" : chance > 0 ? $"Risk {chance:P0}" : "Safe";
            var center = Board.GetPosition(_war.Board.Regions[target].Center);
            var place = GraphicsDevice.Viewport.Project(new Vector3(center.X, 1.6f, center.Y), projection, _view.View, Matrix.Identity) / Hud.Scale;
            var width = Hud.Measure(text, 2) + 12;
            var left = MathF.Round(place.X - (width / 2f));
            if (target == way)
            {
                Hud.Rectangle(left - 3, place.Y - 26, width + 6, 50, s_gold);
                Hud.Rectangle(left, place.Y - 23, width, 23, s_panel);
                Hud.CenteredText("Best", place.X, place.Y - 18, s_gold);
            }

            Hud.Rectangle(left, place.Y, width, 21, s_panel);
            Hud.Text(text, left + 6, place.Y + 4, quality > 0.65f ? s_good : quality > 0.4f ? s_gold : s_bad);
        }
    }

    /// <summary>
    /// Gets the next thing to do, always with the button to press, because a goal without its button leaves the player stuck.
    /// </summary>
    private string? GetLesson()
    {
        var (pick, point) = (Name("press A", "press Space", "click on it"), Name("Left stick", "Arrows", "Mouse"));
        var home = _war.GetCapital(_war.Player).Name;
        var isTarget = GetTargets().Contains(_cursor);
        var here = _war.Board.Regions[_cursor].Name;
        return _guide?.Step switch
        {
            GuideStep.PickArmy when CanPick(_cursor) => $"{here} has an army: {pick}",
            GuideStep.PickArmy => $"{point}: go to {home}",
            GuideStep.SendArmy when _selected < 0 => CanPick(_cursor) ? $"{here} has an army: {pick}" : $"{point}: go to a blue region",
            GuideStep.SendArmy => isTarget ? $"Send it to {here}: {pick}" : $"{point}: go to a yellow region",
            GuideStep.Hire when _war.CanRecruit(_cursor) => $"Hire a soldier here: {Name("D-pad up", "press 1", "click below")}",
            GuideStep.Hire => $"{point}: go to {home}, to hire",
            GuideStep.PickCompany => $"Now the heroes: {Name("press Y", "press C", "click on heroes")}",
            GuideStep.MoveCompany when !_leadsCompany => $"The heroes can move: {Name("press Y", "press C", "click on heroes")}",
            GuideStep.MoveCompany => isTarget ? $"Send them to {here}: {pick}" : $"{point}: go to the region marked best",
            GuideStep.EndTurn => $"All done. End the turn: {Name("press Start", "press Enter", "click on it")}",
            _ => GetAdvice()
        };
    }

    /// <summary>
    /// Gets the advice in words, with the button that prepares it, then the one that gives the order.
    /// </summary>
    private string? GetAdvice()
    {
        if (!_hasGuide || !_war.IsPlayerTurn)
        {
            return null;
        }

        var (from, to) = (_war.Board.Regions[_advice.From].Name, _war.Board.Regions[_advice.To].Name);
        var isShown = _cursor == _advice.To && _advice.Kind switch
        {
            AdviceKind.Attack or AdviceKind.March => _selected == _advice.From,
            AdviceKind.MoveHeroes => _leadsCompany,
            _ => true
        };
        var show = Name("press X", "press X", "click here");
        var confirm = isShown ? Name("press A", "press Space", "click on it") : show;
        return _advice.Kind switch
        {
            AdviceKind.Attack => $"Next: attack {to}: {confirm}",
            AdviceKind.March => $"Next: send {from} to {to}: {confirm}",
            AdviceKind.MoveHeroes => $"Next: the heroes go to {to}: {confirm}",
            AdviceKind.Hire => $"Next: hire in {to}: {(isShown ? Name("D-pad up", "press 1", "click below") : show)}",
            AdviceKind.Build => $"Next: a {_advice.Building} in {to}: {(isShown ? Name("D-pad left", "press 2", "click below") : show)}",
            _ => $"All done. End the turn: {Name("press Start", "press Enter", "click on it")}"
        };
    }

    /// <summary>
    /// Prepares the order of the advice, so that the player only has to confirm it.
    /// </summary>
    private void ShowAdvice()
    {
        if (_advice.Kind == AdviceKind.EndTurn)
        {
            return;
        }

        Cancel();
        if (_advice.Kind is AdviceKind.Attack or AdviceKind.March)
        {
            (_selected, _count) = (_advice.From, _advice.Soldiers);
        }
        else if (_advice.Kind == AdviceKind.MoveHeroes)
        {
            _leadsCompany = true;
        }

        MoveCursor(_advice.To);
    }

    private static Rectangle GetGuideArea(int screenWidth)
    {
        return new Rectangle((screenWidth / 2) - 420, 44, 840, 42);
    }

    private void DrawLegend()
    {
        var left = 14;
        var top = ScreenHeight - BarHeight - 32;
        Hud.Rectangle(6, top - 4, 352, 26, s_panel * 0.75f);
        foreach (var (name, realm) in ((string, RealmKind)[])[("You", _war.Player), ("Allies", s_realms.First(realm => realm != _war.Player)),
            ("Free", RealmKind.Free), ("Enemy", RealmKind.Hollow)])
        {
            Hud.Rectangle(left, top + 2, 14, 14, _view.GetColor(realm));
            Hud.Text(name, left + 20, top + 2, s_text);
            left += 34 + Hud.Measure(name, 2);
        }
    }

    private bool CanPick(int region)
    {
        return _war.Provinces[region].Owner == _war.Player && GetSpare(region) > 0;
    }

    /// <summary>
    /// Shows the region of the cursor with its name and an arrow, and the region that the army or the heroes leave.
    /// </summary>
    private void DrawName()
    {
        const int arrow = 9;
        if (GetOrigin() is >= 0 and var origin && origin != _cursor)
        {
            DrawTag(origin, "From here", s_gold, 0);
        }

        var place = DrawTag(_cursor, _war.Board.Regions[_cursor].Name, Color.White, 2 * arrow);
        for (var i = 0; i < arrow; i++)
        {
            Hud.Rectangle(place.X - (2 * (arrow - i)), place.Y + (2 * i), 4 * (arrow - i), 2, s_gold);
        }
    }

    /// <summary>
    /// Writes a tag above the town of a region, and gives the middle of its lower side.
    /// </summary>
    private Vector2 DrawTag(int region, string text, Color color, int lift)
    {
        var place = GraphicsDevice.Viewport.Project(MapView.GetMarkerPlace(_war.Board.Regions[region]), CreateProjection(38, 1, 200), _view.View, Matrix.Identity)
            / Hud.Scale;
        // stays under the guide for the regions of the north
        var bottom = MathF.Max(place.Y - lift, 116);
        var width = Hud.Measure(text, 2) + 16;
        Hud.Rectangle(place.X - (width / 2f) - 2, bottom - 26, width + 4, 26, _view.GetColor(_war.Provinces[region].Owner));
        Hud.Rectangle(place.X - (width / 2f), bottom - 24, width, 22, s_panel);
        Hud.CenteredText(text, place.X, bottom - 20, color);
        return new Vector2(place.X, bottom);
    }

    /// <summary>
    /// Writes the button on the region of the cursor itself, where the player looks.
    /// </summary>
    private void DrawPrompt()
    {
        var isTarget = GetTargets().Contains(_cursor);
        var verb = isTarget ? _leadsCompany || _war.Provinces[_cursor].Owner == _war.Player ? "go" : "attack" : !_leadsCompany && _selected < 0 && CanPick(_cursor) ? "pick" : null;
        if (!_war.IsPlayerTurn || verb is null)
        {
            return;
        }

        var place = GraphicsDevice.Viewport.Project(MapView.GetArmyPlace(_war.Board.Regions[_cursor]) + new Vector3(0, 0, 0.75f),
            CreateProjection(38, 1, 200), _view.View, Matrix.Identity) / Hud.Scale;
        var text = $"{Confirm}: {verb}";
        var width = Hud.Measure(text, 2) + 12;
        Hud.Rectangle(place.X - (width / 2f), place.Y + 25, width, 22, s_panel);
        Hud.Text(text, place.X - (width / 2f) + 6, place.Y + 29, s_gold);
    }

    private void DrawStatus()
    {
        Hud.Rectangle(0, 0, ScreenWidth, 36, s_panel * 0.82f);
        var leave = GetLeaveButton();
        Hud.Rectangle(leave.X, leave.Y, leave.Width, leave.Height, Color.White * 0.1f);
        Hud.CenteredText(Name("Back: menu", "Esc: menu", "Menu"), leave.Center.X, leave.Y + 8, s_text);
        var company = _war.Company;
        Hud.Text($"Turn {_war.Turn}", 16, 11, s_text);
        Hud.Text($"Gold {_war.GetGold(_war.Player)} (+{_war.GetIncome(_war.Player)})", 130, 11, s_gold);
        Hud.Text(company.IsAlive
            ? $"Heroes: {company.Hearts} of {Company.MaxHearts} hearts, {company.Shards.Count} of {War.ShardCount} shards" : "The heroes are lost", 360, 11, s_text);
        if (company.IsAlive && company.Shards.Count == War.ShardCount)
        {
            Hud.Text(company.Vigil > 0 ? "One more turn here" : "Now go to the Star Well", 812, 11, s_gold);
        }
    }

    private void DrawRegion()
    {
        var region = _war.Board.Regions[_cursor];
        var province = _war.Provinces[_cursor];
        var (top, isOwn) = (ScreenHeight - BarHeight, province.Owner == _war.Player);
        Hud.Rectangle(0, top, ScreenWidth, BarHeight, s_panel * 0.88f);
        Hud.Rectangle(0, top, 5, BarHeight, _view.GetColor(province.Owner));
        Hud.Text(region.Name + (region.IsCapital ? " (capital)" : ""), 18, top + 14, s_gold);
        var side = province.Owner switch { RealmKind.Free => "Free town", RealmKind.Hollow => "Enemy", _ => isOwn ? "Yours" : $"Ally, {RealmStyle.Get(province.Owner).Name}" };
        var detail = province.Building == Building.None ? $"{region.Ground}" : $"{province.Building}";
        Hud.Text($"{side}, {detail}", 18, top + 40, Color.Lerp(_view.GetColor(province.Owner), Color.White, 0.3f));
        Hud.Text($"{province.Soldiers} soldier{(province.Soldiers > 1 ? "s" : "")}{(isOwn ? $", {Math.Max(0, GetSpare(_cursor))} can move" : "")}", 18, top + 66, s_text);
        var isShardPlace = _war.Board.ShardPlaces.Contains(region) && !_war.Company.Shards.Contains(_cursor);
        Hud.Text(isShardPlace ? "A shard of the star is here" : region == _war.Board.StarWell ? "The star must come back here" : "", 18, top + 92, s_gold);
        if (!isOwn)
        {
            var danger = _war.GetDanger(_cursor, true);
            Hud.Text(danger > 0 ? $"Risk for the heroes: {danger:P0}" : "Safe for the heroes", 408, top + 14, danger > 0.3f ? new Color(206, 128, 110) : s_dim);
            return;
        }

        string[] keys = Input.Device == InputDevice.GamePad ? ["Up", "Left", "Down", "Right"] : ["1", "2", "3", "4"];
        for (var i = 0; i < 4; i++)
        {
            var (area, building) = (GetActionRow(i), (Building)i);
            var canBuy = i == 0 ? _war.CanRecruit(_cursor) : _war.CanBuild(_cursor, building);
            Hud.Rectangle(area.X, area.Y, area.Width, area.Height, Color.White * (canBuy ? 0.08f : 0.03f));
            var (title, effect) = i == 0 ? ($"Soldier: {War.SoldierCost} gold", "Moves next turn")
                : ($"{building}: {BuildingRules.GetCost(building)} gold", BuildingRules.GetEffect(building));
            Hud.Text($"{keys[i]}  {title}", area.X + 8, area.Y + 6, canBuy ? s_text : new Color(116, 114, 120));
            Hud.Text(effect, area.X + 8, area.Y + 26, canBuy ? s_dim : new Color(100, 98, 104));
        }
    }

    private void DrawOrders()
    {
        if (!_war.IsPlayerTurn)
        {
            Hud.CenteredText($"{RealmStyle.Get(_war.Active).Name} plays. Hold {Confirm} to go faster", ScreenWidth / 2f, ScreenHeight - BarHeight - 26, s_text);
            return;
        }

        DrawLegend();
        DrawButton(GetEndButton(), Name("Start: end turn", "Enter: end turn", "End the turn"), s_gold);
        var canLead = _war.Company is { IsAlive: true, HasMoved: false };
        DrawButton(GetCompanyButton(), Name("Y: heroes", "C: heroes", "Heroes"), canLead ? s_gold : new Color(116, 114, 120));

        var isTarget = GetTargets().Contains(_cursor);
        var (less, more) = Input.Device == InputDevice.GamePad ? ("LB", "RB") : ("Q", "E");
        var name = _war.Board.Regions[_cursor].Name;
        var hint = _leadsCompany
            ? isTarget ? $"{Confirm}: go to {name}, risk {_war.GetDanger(_cursor, true):P0}" : "Pick the next region of the heroes"
            : _selected >= 0 && GetSpare(_selected) <= 0 ? "One soldier must stay, and the others are tired"
            : _selected >= 0 && isTarget
                ? _war.Provinces[_cursor].Owner == _war.Player ? $"{Confirm}: move {_count} to {name}"
                    : $"{Confirm}: attack {name} with {_count}, {_war.GetChance(_selected, _cursor, _count):P0} to win"
            : _selected >= 0 ? $"Pick a region in yellow. {less}, {more}: {_count} of {GetSpare(_selected)} go"
            : CanPick(_cursor) ? $"{Confirm}: move the army of {name}"
            : _war.Provinces[_cursor] is { Soldiers: 1 } lonely && lonely.Owner == _war.Player ? $"The last soldier of {name} must stay"
            : _war.Provinces[_cursor].Owner == _war.Player ? $"The army of {name} rests until the next turn" : "Pick one of the blue regions";
        if (GetLesson() is { } lesson)
        {
            var size = Hud.Measure(lesson, 3) + 32;
            const int top = 44;
            Hud.Rectangle((ScreenWidth - size) / 2f, top, size, 42, s_panel * 0.92f);
            Hud.Rectangle((ScreenWidth - size) / 2f, top, 5, 42, s_gold);
            Hud.CenteredText(lesson, ScreenWidth / 2f, top + 11, s_gold, 3);
        }

        var width = Hud.Measure(hint, 2) + 24;
        Hud.Rectangle((ScreenWidth - width) / 2f, ScreenHeight - BarHeight - 34, width, 28, s_panel * 0.75f);
        Hud.CenteredText(hint, ScreenWidth / 2f, ScreenHeight - BarHeight - 26, s_text);
    }

    private void DrawButton(Rectangle area, string text, Color color)
    {
        Hud.Rectangle(area.X, area.Y, area.Width, area.Height, s_panel * 0.85f);
        Hud.Rectangle(area.X, area.Y + area.Height - 2, area.Width, 2, color * 0.6f);
        Hud.CenteredText(text, area.Center.X, area.Y + 13, color);
    }

    private void DrawLog()
    {
        // leaves the first place to the guide
        var top = GetLesson() is null ? 42 : 94;
        for (var i = 0; i < _log.Count; i++)
        {
            Hud.Rectangle(8, top + (i * 21), Hud.Measure(_log[i].Text, 2) + 16, 21, s_panel * 0.6f);
            // keeps the older news darker
            Hud.Text(_log[i].Text, 16, top + 4 + (i * 21), _log[i].Color * (0.5f + (0.5f * (i + 1) / _log.Count)));
        }
    }

    private void DrawNews()
    {
        var strength = MathHelper.Clamp(_newsTime / 0.5f, 0, 1) * MathHelper.Clamp((3 - _newsTime) / 0.8f, 0, 1);
        if (strength > 0)
        {
            var width = Hud.Measure(_news, 3) + 32;
            Hud.Rectangle((ScreenWidth - width) / 2f, 190, width, 40, s_panel * (0.85f * strength));
            Hud.CenteredText(_news, ScreenWidth / 2f, 200, s_gold * strength, 3);
        }
    }

    private void DrawPage(string title, IReadOnlyList<string> lines, string footer)
    {
        var (left, top) = ((ScreenWidth / 2) - 420, (ScreenHeight / 2) - 250);
        Hud.Rectangle(left, top, 840, 500, s_panel * 0.92f);
        Hud.CenteredText(title, ScreenWidth / 2f, top + 34, s_gold, 5);
        for (var i = 0; i < lines.Count; i++)
        {
            Hud.Text(lines[i], left + 40, top + 100 + (i * 21), s_text);
        }

        Hud.CenteredText(footer, ScreenWidth / 2f, top + 456, s_gold);
    }

    private void DrawEnd()
    {
        var (title, lines) = _war.Status switch
        {
            WarStatus.StarReturned => ("The star is back", (string[])["The light of the Star Well crosses the valley,", "and the Hollow fades like fog in the morning."]),
            WarStatus.HollowFallen => ("Hollow Keep has fallen", ["The gates are broken, and the shadow has no home.", "The songs will name every realm that came."]),
            _ => ("The capital has fallen", ["The last banner is down, but the star still waits.", "Another marshal will try again."])
        };
        DrawPage(title, [.. lines, "", $"{RealmStyle.Get(_war.Player).Name}, {_war.Challenge}, turn {_war.Turn}",
            $"Shards: {_war.Company.Shards.Count} of {War.ShardCount}", $"Regions: {_war.Provinces.Count(province => province.Owner == _war.Player)}"], $"{Confirm}: menu");
    }
}
