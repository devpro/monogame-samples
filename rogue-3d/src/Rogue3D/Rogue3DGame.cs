using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Drawing;
using SampleKit.Models;

namespace Rogue3D;

public sealed class Rogue3DGame : SampleGame
{
    private const float CelebrationTime = 3;
    private const float OutsideSight = 12;
    private const float CrownHeight = 0.95f;
    private const float CrownRadius = 0.46f;

    // leaves time to see the last blow, and to release the key of the sword
    private const float EndTime = 1.6f;

    private static readonly Vector3 s_cameraOffset = new(0, 8.4f, 6);
    private static readonly Color s_panel = new(18, 17, 28);
    private static readonly Color s_chosen = new(74, 66, 104);
    private static readonly Color s_text = new(222, 215, 202);
    private static readonly Color s_hint = new(158, 153, 170);

    private static readonly (string Keyboard, string Pad, string Action)[] s_keys =
    [
        ("Arrows, WASD", "Left stick", "Move"),
        ("Space, left click", "A", "Slash, again while it is held"),
        ("E, right click", "X", "Spin, hits everybody around"),
        ("Ctrl", "LB", "Block while it is held"),
        ("Shift", "B", "Dash, goes through a blow"),
        ("F", "Y", "Drink a potion"),
        ("F11", "Right stick, pressed", "Full screen"),
        ("Escape", "Back or Start", "Menu")
    ];

    private static readonly string[] s_advice =
    [
        "A skeleton raises its weapon before it strikes: leave, or block.",
        "A shield raised just before a blow stuns, and sends an arrow back.",
        "The Reaver charges straight ahead: step aside, and he meets a wall."
    ];

    private readonly Dictionary<string, GltfModel> _models = [];
    private readonly Dictionary<Creature, Actor> _actors = [];
    private readonly RogueMenu _menu = new();
    private readonly RunFile? _file;
    private RunData? _run;
    private RogueWorld _world;
    private Dungeon? _shownDungeon;
    private Torches _torches;
    private LevelMesh? _level;
    private LevelLight _light;
    private ModelRenderer _renderer = null!;
    private Vector3 _camera;
    private float _time;
    private float _celebration = CelebrationTime;
    private float _arrival;
    private float _end;
    private bool _hasStarted;
    private bool _wasStickUsed;
    private RogueSounds? _sounds;

    public Rogue3DGame(SampleOptions options)
        : base("Rogue 3D", options)
    {
        Input.Map(Buttons.A, Keys.Space);
        Input.Map(Buttons.X, Keys.E);
        Input.Map(Buttons.B, Keys.LeftShift);
        Input.Map(Buttons.Y, Keys.F);
        Input.Map(Buttons.LeftShoulder, Keys.LeftControl);
        LeavesOnEscape = false;
        // keeps a script away from the saved game, so that it gives the same picture everywhere
        _file = options.IsScripted ? null : RunFile.CreateDefault();
        _run = _file?.Load();
        _world = _run is null ? new RogueWorld(Random) : new RogueWorld(_run);
        Background = _world.Place.Background;
        _torches = new Torches(_world.Dungeon, _world.Place);
        _light = new LevelLight(_world.Dungeon, _world.Place.IsOutside);
        _menu.Open(MenuPage.Title, _run);
    }

    protected override void LoadContent()
    {
        base.LoadContent();
        // follows the size of a tile, which is small here
        (Stage.ShadeReach, Stage.ShadeEnd) = (0.45f, 60);
        _renderer = new ModelRenderer(GraphicsDevice);
        _sounds = new RogueSounds(Path.Combine(AppContext.BaseDirectory, "Assets", "sounds"));
        ShowLevel();
    }

    protected override void UnloadContent()
    {
        _sounds?.Dispose();
        _level?.Dispose();
        _renderer.Dispose();
        base.UnloadContent();
    }

    protected override void Step(float elapsed)
    {
        _time += elapsed;
        _celebration += elapsed;
        _arrival += _menu.IsOpen ? 0 : elapsed;
        if (_menu.IsOpen)
        {
            StepMenu();
        }
        else if (_world.Status == GameStatus.Playing && Input.IsPressed(Keys.Escape, Keys.Enter))
        {
            _menu.Open(MenuPage.Pause);
        }
        else
        {
            Play(elapsed);
        }

        // reads the events before the level changes, because their creatures belong to the last one
        foreach (var item in _world.TakeEvents())
        {
            Show(item);
        }

        if (_world.Dungeon != _shownDungeon)
        {
            ShowLevel();
            if (_hasStarted)
            {
                _sounds?.PlayArrival();
            }
        }

        foreach (var monster in _world.Monsters)
        {
            GetActor(monster);
        }

        foreach (var actor in _actors.Values)
        {
            // stops everybody during a pause, also in the middle of a step
            actor.Update(IsShown(actor.Creature), _menu.IsOpen && _world.Status == GameStatus.Playing && _hasStarted ? 0 : elapsed);
        }

        foreach (var actor in _actors.Values.Where(actor => actor.IsGone && actor.Creature != _world.Hero).ToList())
        {
            _actors.Remove(actor.Creature);
        }

        _camera = Vector3.Lerp(_camera, GetActor(_world.Hero).Position, 1 - MathF.Exp(-6 * elapsed));
        _light.Update(_world, elapsed);
        _sounds?.Update(_world, _torches.Tiles, _menu.IsOpen, elapsed);
    }

    protected override Sun? GetSun()
    {
        // lets the light fall steeply, because the walls of a corridor would hide the whole floor
        return new Sun(new Vector3(-0.4f, -1.5f, -0.45f), _camera, 15, 0.45f);
    }

    protected override void DrawWorld()
    {
        // shows the hero beside the menu
        var center = _camera - (_hasStarted ? Vector3.Zero : new Vector3(3.6f, 0, 0));
        var view = Matrix.CreateLookAt(center + s_cameraOffset, center, Vector3.Up);
        var projection = CreateProjection(45, 0.5f, 60);
        _renderer.Begin(view, projection);
        _level?.Draw(view, projection, _light, new Vector2(_camera.X, _camera.Z));
        DrawItems();
        CloseStairs();
        DrawLadders();
        DrawArrows();
        GraphicsDevice.BlendState = BlendState.AlphaBlend;
        var actors = _actors.Values.Where(actor => actor.Presence > 0.02f).ToList();
        foreach (var actor in actors)
        {
            var tile = actor.Creature.Tile;
            var light = _torches.GetCreatureLight(actor.Position + (Vector3.Up * 0.5f), _torches.FindAround(tile));
            ApplyLight(light);
            // fades by its solidity and not by its light, because a dark creature on a lit floor looks like a black stain
            _renderer.Alpha = actor.Presence;
            actor.Draw(_renderer);
        }

        _renderer.Alpha = 1;
        GraphicsDevice.BlendState = BlendState.Opaque;

        Shapes.BlendState = BlendState.Opaque;
        Shapes.Begin(view, projection);
        foreach (var actor in actors.Where(actor => !actor.IsDead && actor.Creature != _world.Hero && !actor.Creature.IsBoss))
        {
            var creature = actor.Creature;
            var color = new Color(new Color(190, 60, 50).ToVector3() * actor.Presence);
            var width = 0.6f * creature.Health / creature.MaxHealth;
            Shapes.Box(actor.Position + new Vector3(0, (actor.Scale * 2.4f) + 0.15f, 0), new Vector3(width, 0.06f, 0.06f), color);
        }

        foreach (var king in actors.Where(actor => actor.Creature.Kind == CreatureKind.King))
        {
            DrawCrown(king);
        }

        Shapes.End();
        DrawGlow(view, projection, actors);
    }

    protected override void DrawHud()
    {
        if (_hasStarted)
        {
            DrawGame();
        }

        DrawMenu();
    }

    private void DrawGame()
    {
        var hero = _world.Hero;
        Hud.Bar(20, 20, 260, 22, hero.Health / (float)hero.MaxHealth, Color.Firebrick);
        Hud.Text($"HP {Math.Max(0, hero.Health)}/{hero.MaxHealth}", 28, 24, Color.White);
        Hud.Bar(154, 48, 126, 6, _world.Guard, new Color(184, 164, 120));
        Hud.Bar(20, 48, 126, 6, _world.SpinCharge, _world.SpinCharge < 1 ? new Color(80, 100, 120) : new Color(130, 170, 190));
        Hud.Bar(20, 58, 260, 6, _world.Experience / (float)_world.NextLevelExperience, Color.MediumPurple);
        Hud.Text($"Level {_world.Level}   Attack {hero.Attack}", 20, 72, Color.White);
        Hud.Text($"Potions {_world.Potions}   Gold {_world.Gold}", 20, 96, Color.Gold);
        Hud.Text($"Depth {_world.Depth}/{RogueWorld.LastDepth}", ScreenWidth - 150, 20, Color.White);

        DrawMap();
        for (var i = 0; i < _world.Messages.Count; i++)
        {
            var isLast = i == _world.Messages.Count - 1;
            Hud.Text(_world.Messages[i], 20, ScreenHeight - 150 + (i * 22), isLast ? Color.White : Color.Gray);
        }

        Hud.Text(Input.HasGamePad
            ? "Left stick: move   A: slash   LB: block   X: spin   B: dash   Y: potion   Start: menu"
            : "Space, left click: slash   Ctrl: block   E, right click: spin   Shift: dash   F: potion   Esc: menu", 20, ScreenHeight - 28, Color.SlateGray);
        if (_world.Status == GameStatus.Playing && !_menu.IsOpen)
        {
            DrawArrival();
            DrawLevelUp();
            DrawBoss();
        }
    }

    private void DrawMenu()
    {
        const int width = 620;
        const int line = 74;
        if (!_menu.IsOpen)
        {
            return;
        }

        if (_menu.Page == MenuPage.Help)
        {
            DrawHelp();
            return;
        }

        var (title, note, color) = _menu.Page switch
        {
            MenuPage.Pause => ("Pause", $"Level {_world.Depth}, {_world.Place.Name}", s_text),
            MenuPage.Mode => ("New game", "How should it be played?", s_text),
            MenuPage.Dead => ("The hero is dead", $"Level {_world.Depth}, {_world.Gold} gold", new Color(206, 96, 82)),
            MenuPage.Won => ("The amulet is found", $"Level {_world.Level}, {_world.Gold} gold", new Color(226, 184, 92)),
            _ => ("Rogue 3D", "The amulet waits behind eight places", new Color(226, 184, 92))
        };
        var height = 158 + (_menu.Items.Count * line);
        var (left, top) = (70, (ScreenHeight - height) / 2);
        Hud.Rectangle(left, top, width, height, s_panel * 0.92f);
        Hud.Text(title, left + 26, top + 24, color, 5);
        Hud.Text(note, left + 26, top + 74, s_hint);
        for (var i = 0; i < _menu.Items.Count; i++)
        {
            var y = top + 108 + (i * line);
            var isChosen = i == _menu.Index;
            if (isChosen)
            {
                Hud.Rectangle(left + 14, y, width - 28, line - 6, s_chosen);
            }

            Hud.Text(_menu.Items[i].Title, left + 26, y + 9, isChosen ? Color.White : s_text, 3);
            Hud.Text(_menu.Items[i].Hint, left + 26, y + 40, s_hint);
        }

        Hud.Text(Input.HasGamePad ? "Stick: choose   A: accept   B: back" : "Up, Down: choose   Space: accept   Escape: back", left + 26, top + height - 32, s_hint);
    }

    private void DrawHelp()
    {
        const int width = 900;
        const int height = 470;
        var (left, top) = ((ScreenWidth - width) / 2, (ScreenHeight - height) / 2);
        Hud.Rectangle(left, top, width, height, s_panel * 0.94f);
        Hud.Text("Help", left + 30, top + 24, s_text, 5);
        for (var i = 0; i < s_keys.Length; i++)
        {
            var y = top + 86 + (i * 30);
            Hud.Text(Input.HasGamePad ? s_keys[i].Pad : s_keys[i].Keyboard, left + 30, y, new Color(226, 184, 92));
            Hud.Text(s_keys[i].Action, left + 320, y, s_text);
        }

        for (var i = 0; i < s_advice.Length; i++)
        {
            Hud.Text(s_advice[i], left + 30, top + 342 + (i * 26), s_hint);
        }

        Hud.Text(Input.HasGamePad ? "A: back" : "Space: back", left + 30, top + height - 32, s_text);
    }

    private void StepMenu()
    {
        var move = ReadMenuMove();
        _menu.Move(move);
        if (move != 0 && _menu.Items.Count > 1)
        {
            _sounds?.PlayMenuMove();
        }

        if (Input.IsPressed(Keys.Escape, Keys.LeftShift))
        {
            // does not leave the page of a death by mistake
            if (_menu.Page is not (MenuPage.Dead or MenuPage.Won or MenuPage.Title))
            {
                _menu.GoBack(_run);
            }

            return;
        }

        if (!Input.IsPressed(Keys.Space, Keys.Enter))
        {
            return;
        }

        _sounds?.PlayMenuChoice();
        switch (_menu.Choose())
        {
            case MenuChoice.GoOn when _hasStarted:
                _menu.Close();
                break;
            case MenuChoice.GoOn:
                Begin(_run!);
                break;
            case MenuChoice.NewGame:
                _menu.Open(MenuPage.Mode);
                break;
            case MenuChoice.Adventure:
                Begin(new RunData { Seed = Random.Next() });
                break;
            case MenuChoice.OneLife:
                Begin(new RunData { Seed = Random.Next(), IsFinal = true });
                break;
            case MenuChoice.StartAgain:
                var run = _world.Arrival;
                Begin(run with { Health = run.MaxHealth, Potions = Math.Max(1, run.Potions) });
                break;
            case MenuChoice.Help:
                _menu.Open(MenuPage.Help);
                break;
            case MenuChoice.Back:
                _menu.GoBack(_run);
                break;
            case MenuChoice.Leave:
                _hasStarted = false;
                _world = _run is null ? new RogueWorld(Random) : new RogueWorld(_run);
                _menu.Open(MenuPage.Title, _run);
                break;
            case MenuChoice.Quit:
                Exit();
                break;
        }
    }

    private void Begin(RunData run)
    {
        _world = new RogueWorld(run);
        _celebration = CelebrationTime;
        (_hasStarted, _arrival, _end) = (true, 0, 0);
        Save(run);
        _menu.Close();
    }

    private void Save(RunData? run)
    {
        _run = run;
        if (run is null)
        {
            _file?.Delete();
        }
        else
        {
            _file?.Save(run);
        }
    }

    /// <summary>
    /// Reads one move in a list from the keys or the stick: -1 up, 1 down.
    /// </summary>
    private int ReadMenuMove()
    {
        var isStickUsed = MathF.Abs(Input.Stick.Y) > 0.5f;
        var stick = isStickUsed && !_wasStickUsed ? -MathF.Sign(Input.Stick.Y) : 0;
        _wasStickUsed = isStickUsed;
        return stick + (Input.IsPressed(Keys.Down, Keys.S) ? 1 : 0) - (Input.IsPressed(Keys.Up, Keys.W) ? 1 : 0);
    }

    private static Vector3 ToWorld(Point position)
    {
        return new Vector3(position.X, 0, position.Y);
    }

    private void Play(float elapsed)
    {
        if (_world.Status != GameStatus.Playing)
        {
            _end += elapsed;
            if (_end > EndTime)
            {
                _menu.Open(_world.Status == GameStatus.Won ? MenuPage.Won : MenuPage.Dead, _world.Arrival);
            }

            return;
        }

        _world.Update(ReadOrders(), elapsed);
        if (_world.Status == GameStatus.Won)
        {
            _sounds?.PlayVictory();
        }

        if (_world.Status == GameStatus.Won || (_world.Status == GameStatus.Dead && _world.Arrival.IsFinal))
        {
            Save(null);
        }
        else if (_run != _world.Arrival)
        {
            Save(_world.Arrival);
        }
    }

    private Orders ReadOrders()
    {
        var keys = new Vector2(
            (Input.IsDown(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsDown(Keys.Left, Keys.A) ? 1 : 0),
            (Input.IsDown(Keys.Down, Keys.S) ? 1 : 0) - (Input.IsDown(Keys.Up, Keys.W) ? 1 : 0));
        return new Orders(
            keys + new Vector2(Input.Stick.X, -Input.Stick.Y),
            Input.IsPressed(Keys.Space) || Input.IsClicked,
            Input.IsPressed(Keys.E) || Input.IsRightClicked,
            Input.IsPressed(Keys.LeftShift, Keys.RightShift),
            Input.IsPressed(Keys.F),
            Input.IsDown(Keys.Space) || Input.IsMouseDown,
            Input.IsDown(Keys.LeftControl, Keys.RightControl));
    }

    private void Show(WorldEvent item)
    {
        _sounds?.Play(item, _world.Hero.Position);
        var actor = GetActor(item.Actor);
        switch (item.Kind)
        {
            case WorldEventKind.Slash:
                actor.Slash();
                break;
            case WorldEventKind.Spin:
                actor.Spin();
                break;
            case WorldEventKind.Dash:
                actor.Dash();
                break;
            case WorldEventKind.Blow when item.Actor.Kind == CreatureKind.Archer:
                actor.Shoot();
                break;
            case WorldEventKind.Block or WorldEventKind.BoltReturned:
                actor.Block();
                break;
            case WorldEventKind.PerfectBlock:
                actor.Block();
                GetActor(item.Target!).Suffer();
                break;
            case WorldEventKind.Prepare:
                actor.Prepare();
                break;
            case WorldEventKind.LevelUp:
                _celebration = 0;
                break;
            case WorldEventKind.Hit or WorldEventKind.Death when item.Target is { } target:
                GetActor(target).Suffer();
                break;
        }
    }

    private void ShowLevel()
    {
        _shownDungeon = _world.Dungeon;
        _torches = new Torches(_shownDungeon, _world.Place);
        _level?.Dispose();
        _level = new LevelMesh(
            GraphicsDevice, _renderer, GetModel, _shownDungeon, _torches, _world.Place, _world.Depth == RogueWorld.LastDepth, IsExitDown);
        _actors.Clear();
        _arrival = 0;
        Background = _world.Place.Background;
        _light = new LevelLight(_shownDungeon, _world.Place.IsOutside);
        _camera = ToWorld(_world.Hero.Tile);
        // loads the characters now, because a load during a fight would stop the game for a moment
        foreach (var kind in Enum.GetValues<CreatureKind>())
        {
            CreateActor(kind == CreatureKind.Hero ? _world.Hero : Creature.CreateMonster(kind, Point.Zero));
        }
    }

    /// <summary>
    /// Tells if the way out goes under the ground. It goes up to a place outside.
    /// </summary>
    private bool IsExitDown => _world.Depth == RogueWorld.LastDepth || !Place.Get(_world.Depth + 1).IsOutside;

    private GltfModel GetModel(string path)
    {
        if (!_models.TryGetValue(path, out var model))
        {
            model = GltfModel.Load(Path.Combine(AppContext.BaseDirectory, "Assets", path));
            _models[path] = model;
        }

        return model;
    }

    private Actor GetActor(Creature creature)
    {
        if (!_actors.TryGetValue(creature, out var actor))
        {
            actor = CreateActor(creature);
            _actors[creature] = actor;
        }

        return actor;
    }

    private Actor CreateActor(Creature creature)
    {
        var (model, weapon, scale) = creature.Kind switch
        {
            CreatureKind.Minion => ("skeletons/Skeleton_Minion.glb", null, 0.36f),
            CreatureKind.Rogue => ("skeletons/Skeleton_Rogue.glb", "skeletons/Skeleton_Blade.gltf", 0.42f),
            CreatureKind.Warrior => ("skeletons/Skeleton_Warrior.glb", "skeletons/Skeleton_Axe.gltf", 0.52f),
            CreatureKind.Archer => ("skeletons/Skeleton_Rogue.glb", "skeletons/Skeleton_Crossbow.gltf", 0.4f),
            CreatureKind.Reaver => ("hero/Barbarian.glb", null, 0.8f),
            CreatureKind.Warden => ("skeletons/Skeleton_Warrior.glb", "skeletons/Skeleton_Axe.gltf", 0.95f),
            CreatureKind.Stalker => ("skeletons/Skeleton_Rogue.glb", "skeletons/Skeleton_Blade.gltf", 0.8f),
            CreatureKind.King => ("skeletons/Skeleton_Mage.glb", "skeletons/Skeleton_Staff.gltf", 0.85f),
            _ => ("hero/Knight.glb", (string?)null, 0.44f)
        };
        return new Actor(creature, GetModel(model), weapon is null ? null : GetModel(weapon), scale);
    }

    private void SetLight(Point tile, Vector3 position, float strength)
    {
        var light = _torches.GetLight(position + (Vector3.Up * 0.5f), Vector3.Up, _torches.FindAround(tile)) * strength;
        ApplyLight(light);
    }

    private void ApplyLight(Vector3 light)
    {
        _renderer.SetLight(light * 0.8f, light * 0.62f, new Vector3(-0.4f, -1, -0.7f));
    }

    /// <summary>
    /// Tells if a creature shows. A near one also shows behind a corner of a known place, because its floor is lit too.
    /// </summary>
    private bool IsShown(Creature creature)
    {
        // shows a creature outside also behind a tree, because the camera sees over it
        return _world.IsVisible(creature.Tile)
            || (_world.Place.IsOutside && Vector2.Distance(creature.Position, _world.Hero.Position) < OutsideSight)
            || (_world.IsExplored(creature.Tile) && Vector2.Distance(creature.Position, _world.Hero.Position) < LevelLight.SightDistance);
    }

    private void DrawItems()
    {
        foreach (var (tile, item) in _world.Items.Where(entry => _world.IsExplored(entry.Key)))
        {
            var (name, scale, height) = item switch
            {
                Item.Potion => ("bottle_A_green", 0.6f, 0.05f),
                Item.Gold => ("coin_stack_small", 0.55f, 0.03f),
                _ => ("sword_shield_gold", 0.4f, 0.45f)
            };
            var position = ToWorld(tile);
            SetLight(tile, position, _light.GetStrength(tile));
            var model = GetModel($"dungeon/{name}.glb");
            var turn = Matrix.CreateScale(scale) * Matrix.CreateRotationY(_time * 1.5f);
            _renderer.Draw(model, model.RestMatrices, turn * Matrix.CreateTranslation(position + (Vector3.Up * height)));
        }
    }

    /// <summary>
    /// Draws the shadows under the creatures, then the flames and their halo.
    /// </summary>
    private void DrawGlow(Matrix view, Matrix projection, List<Actor> actors)
    {
        Shapes.BlendState = BlendState.AlphaBlend;
        Shapes.Begin(view, projection);
        DrawPools();
        foreach (var actor in actors)
        {
            Shapes.Disc(actor.Position + new Vector3(0, 0.02f, 0), actor.Scale * 1.1f, Color.Black * (0.6f * actor.Presence * Stage.SpotShare), Color.Transparent);
        }

        Shapes.End();

        Shapes.BlendState = BlendState.Additive;
        Shapes.Begin(view, projection);
        foreach (var torch in _torches.Tiles.Where(_world.IsExplored))
        {
            var flicker = 1 + (MathF.Sin((_time * 11) + torch.X) * 0.12f) + (MathF.Sin((_time * 17) + torch.Y) * 0.08f);
            var flame = Torches.GetFlame(torch);
            Shapes.Disc(flame, 0.55f * flicker, _world.Place.Halo * _light.GetStrength(torch), Color.Transparent);
        }

        var camera = Matrix.Invert(view);
        foreach (var bolt in _world.Bolts.Where(bolt => !bolt.IsArrow))
        {
            var place = new Vector3(bolt.Position.X, 0.6f, bolt.Position.Y);
            Shapes.Disc(place, camera.Right * 0.5f, camera.Up * 0.5f, new Color(150, 90, 200), Color.Transparent);
            Shapes.Disc(place, camera.Right * 0.2f, camera.Up * 0.2f, new Color(200, 170, 220), Color.Transparent);
        }

        DrawLevelUpGlow(camera);
        DrawExitGlow();

        Shapes.End();
        Shapes.BlendState = BlendState.AlphaBlend;
        Shapes.Begin(view, projection);
        Weather.Draw(Shapes, camera, _camera, _world.Place.Ground, _time);
        Shapes.End();
        Shapes.BlendState = BlendState.Opaque;
    }

    /// <summary>
    /// Lights the open way out softly, in the color that it has on the map.
    /// </summary>
    private void DrawExitGlow()
    {
        var tile = _world.Dungeon.End;
        if (_world.Boss is null && _world.Depth < RogueWorld.LastDepth && _world.IsExplored(tile))
        {
            Shapes.Disc(ToWorld(tile) + new Vector3(0, 0.08f, 0), 1.3f, new Color(48, 82, 90) * (0.85f + (0.15f * MathF.Sin(_time * 1.2f))), Color.Transparent);
        }
    }

    private void DrawArrows()
    {
        var model = GetModel("skeletons/Skeleton_Arrow.gltf");
        foreach (var bolt in _world.Bolts.Where(bolt => bolt.IsArrow))
        {
            ApplyLight(new Vector3(0.9f));
            // lays the arrow down first, because its model stands on its point
            var turn = Matrix.CreateRotationX(MathHelper.PiOver2) * Matrix.CreateRotationY(MathF.Atan2(bolt.Velocity.X, bolt.Velocity.Y));
            _renderer.Draw(model, model.RestMatrices, Matrix.CreateScale(0.9f) * turn * Matrix.CreateTranslation(bolt.Position.X, 0.6f, bolt.Position.Y));
        }
    }

    /// <summary>
    /// Gets how strong the level up shows. It comes and leaves slowly, because a flash is hard on the eyes.
    /// </summary>
    private float GetCelebration()
    {
        return Fade(_celebration, 0.5f, CelebrationTime);
    }

    private static float Fade(float time, float rise, float end)
    {
        return MathHelper.SmoothStep(0, 1, MathHelper.Clamp(time / rise, 0, 1)) * MathHelper.SmoothStep(0, 1, MathHelper.Clamp((end - time) / 0.9f, 0, 1));
    }

    /// <summary>
    /// Shows the name of the place when the hero arrives.
    /// </summary>
    private void DrawArrival()
    {
        var strength = Fade(_arrival, 0.8f, 3.5f);
        if (strength > 0)
        {
            Hud.CenteredText(_world.Place.Name, ScreenWidth / 2f, ScreenHeight * 0.66f, new Color(225, 215, 200) * strength, 5);
            Hud.CenteredText($"Level {_world.Depth} of {RogueWorld.LastDepth}", ScreenWidth / 2f, (ScreenHeight * 0.66f) + 50, new Color(170, 165, 180) * strength);
        }
    }

    private void DrawBoss()
    {
        if (_world.Boss is { IsAwake: true } boss)
        {
            const int width = 460;
            Hud.CenteredText(boss.Name, ScreenWidth / 2f, 18, new Color(225, 215, 200), 3);
            Hud.Bar((ScreenWidth - width) / 2f, 48, width, 10, boss.Health / (float)boss.MaxHealth, new Color(170, 60, 50));
        }
    }

    /// <summary>
    /// Draws the ladder of the way back, and the one that goes up to a place outside. The boss keeps the second one away.
    /// </summary>
    private void DrawLadders()
    {
        if (_world.Place.IsOutside)
        {
            return;
        }

        if (_world.Ladder is { } ladder)
        {
            DrawLadder(ladder);
        }

        if (!IsExitDown && _world.Boss is null)
        {
            DrawLadder(_world.Dungeon.End);
        }
    }

    private void DrawLadder(Point tile)
    {
        if (!_world.IsExplored(tile))
        {
            return;
        }

        var position = ToWorld(tile);
        SetLight(tile, position, _light.GetStrength(tile));
        var model = GetModel("medieval/ladder.gltf");
        // stands behind the hero and leans away from the camera, so that it never hides a fight
        var place = Matrix.CreateScale(2.8f) * Matrix.CreateRotationX(-0.2f) * Matrix.CreateTranslation(position + new Vector3(0, 0, -0.2f));
        _renderer.Draw(model, model.RestMatrices, place);
    }

    /// <summary>
    /// Lays a plain floor over the stairs, which open when the boss is beaten.
    /// </summary>
    private void CloseStairs()
    {
        var tile = _world.Dungeon.End;
        if (_world.Boss is null || _world.Depth == RogueWorld.LastDepth || !IsExitDown || !_world.IsExplored(tile))
        {
            return;
        }

        var position = ToWorld(tile);
        SetLight(tile, position, _light.GetStrength(tile));
        var model = GetModel("dungeon/floor_tile_small.glb");
        _renderer.Draw(model, model.RestMatrices, Matrix.CreateScale(0.54f, 0.5f, 0.54f) * Matrix.CreateTranslation(position + new Vector3(0, 0.02f, 0)));
    }

    private void DrawPools()
    {
        foreach (var pool in _world.Dungeon.Pools)
        {
            var center = new Point((int)pool.Center.X, (int)pool.Center.Y);
            var strength = _world.IsExplored(center) ? _light.GetStrength(center) : 0;
            // breathes slowly, like calm water
            var size = 1 + (0.012f * MathF.Sin(_time * 0.9f));
            Shapes.Disc(
                new Vector3(pool.Center.X, 0.06f, pool.Center.Y), Vector3.Right * pool.Radius.X * size, Vector3.Forward * pool.Radius.Y * size,
                new Color(18, 50, 78) * (0.8f * strength), new Color(60, 125, 145) * (0.7f * strength));
        }
    }

    private void DrawCrown(Actor king)
    {
        const int points = 8;
        var gold = new Color(new Vector3(0.72f, 0.55f, 0.24f) * king.Presence);
        for (var i = 0; i < points; i++)
        {
            var turn = Matrix.CreateTranslation(0, CrownHeight, CrownRadius) * Matrix.CreateRotationY(i * MathHelper.TwoPi / points) * king.Head;
            Shapes.Box(turn, new Vector3(0.4f, 0.16f, 0.07f), gold);
            Shapes.Pyramid(Matrix.CreateTranslation(0, 0.2f, 0) * turn, new Vector3(0.24f, 0.26f, 0.07f), gold);
        }
    }

    private void DrawLevelUp()
    {
        var strength = GetCelebration();
        if (strength <= 0)
        {
            return;
        }

        // stays above the hero, so that the fight can go on
        var (center, top) = (ScreenWidth / 2f, (ScreenHeight * 0.2f) - (12 * strength));
        var width = 460 * strength;
        Hud.CenteredText("Level up", center, top, new Color(240, 195, 90) * strength, 8);
        Hud.Rectangle(center - (width / 2), top + 74, width, 2, new Color(200, 150, 70) * strength);
        var gains = $"Level {_world.Level}   +{RogueWorld.HealthGain} health   +{RogueWorld.AttackGain} attack";
        Hud.CenteredText(gains, center, top + 88, new Color(235, 225, 205) * strength);
    }

    /// <summary>
    /// Draws a warm light on the ground, and sparks that turn around the hero and rise.
    /// </summary>
    private void DrawLevelUpGlow(Matrix camera)
    {
        const int sparks = 18;
        var strength = GetCelebration();
        if (strength <= 0)
        {
            return;
        }

        var hero = GetActor(_world.Hero).Position;
        Shapes.Disc(hero + new Vector3(0, 0.04f, 0), 0.8f + (0.5f * _celebration), new Color(170, 115, 40) * strength, Color.Transparent);
        for (var i = 0; i < sparks; i++)
        {
            var rise = ((_celebration * 0.55f) + (i * 0.618f)) % 1;
            var angle = (i * MathHelper.TwoPi / sparks) + (_celebration * 1.4f);
            var place = hero + new Vector3(MathF.Cos(angle) * 0.62f, rise * 1.9f, MathF.Sin(angle) * 0.62f);
            var color = new Color(255, 190, 90) * (strength * MathF.Sin(rise * MathF.PI));
            Shapes.Disc(place, camera.Right * 0.13f, camera.Up * 0.13f, color, Color.Transparent);
        }
    }

    /// <summary>
    /// Draws the floor that the hero knows, with the stairs and the items.
    /// </summary>
    private void DrawMap()
    {
        const int size = 5;
        const int margin = 6;
        var (left, top) = (ScreenWidth - (Dungeon.Width * size) - 26, 52);
        Hud.Rectangle(left - margin, top - margin, (Dungeon.Width * size) + (2 * margin), (Dungeon.Height * size) + (2 * margin), new Color(12, 12, 20) * 0.7f);
        for (var x = 0; x < Dungeon.Width; x++)
        {
            for (var y = 0; y < Dungeon.Height; y++)
            {
                var tile = new Point(x, y);
                if (!_world.IsExplored(tile) || _world.Dungeon[tile] == Tile.Wall)
                {
                    continue;
                }

                var color = _world.Dungeon[tile] == Tile.Stairs && _world.Boss is null ? new Color(120, 190, 200)
                    : tile == _world.Ladder ? new Color(170, 130, 190)
                    : !_world.Items.TryGetValue(tile, out var item) ? new Color(92, 86, 100)
                    : item == Item.Potion ? new Color(90, 170, 120) : new Color(200, 165, 80);
                Hud.Rectangle(left + (x * size), top + (y * size), size, size, color);
            }
        }

        if (_world.Boss is { IsAwake: true } boss)
        {
            Hud.Rectangle(left + (boss.Position.X * size) - 2, top + (boss.Position.Y * size) - 2, size + 4, size + 4, new Color(170, 60, 50));
        }

        // follows the exact position, so that the mark glides instead of jumping from tile to tile
        var hero = _world.Hero.Position * size;
        Hud.Rectangle(left + hero.X - 1, top + hero.Y - 1, size + 2, size + 2, new Color(235, 230, 220));
    }
}
