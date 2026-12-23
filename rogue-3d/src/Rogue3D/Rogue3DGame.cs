using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Models;

namespace Rogue3D;

public sealed class Rogue3DGame : SampleGame
{
    private const float CelebrationTime = 3;

    private static readonly Vector3 s_cameraOffset = new(0, 8.4f, 6);

    private readonly Dictionary<string, GltfModel> _models = [];
    private readonly Dictionary<Creature, Actor> _actors = [];
    private RogueWorld _world;
    private Dungeon? _shownDungeon;
    private Torches _torches;
    private LevelMesh? _level;
    private LevelLight _light;
    private ModelRenderer _renderer = null!;
    private Vector3 _camera;
    private float _time;
    private float _celebration = CelebrationTime;
    private RogueSounds? _sounds;

    public Rogue3DGame(SampleOptions options)
        : base("Rogue 3D", options)
    {
        Input.Map(Buttons.A, Keys.Space);
        Input.Map(Buttons.X, Keys.E);
        Input.Map(Buttons.B, Keys.LeftShift);
        Input.Map(Buttons.Y, Keys.F);
        Background = new Color(8, 8, 14);
        _world = new RogueWorld(Random);
        _torches = new Torches(_world.Dungeon);
        _light = new LevelLight(_world.Dungeon);
    }

    protected override void LoadContent()
    {
        base.LoadContent();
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
        Play(elapsed);
        // reads the events before the level changes, because their creatures belong to the last one
        foreach (var item in _world.TakeEvents())
        {
            Show(item);
        }

        if (_world.Dungeon != _shownDungeon)
        {
            ShowLevel();
        }

        foreach (var monster in _world.Monsters)
        {
            GetActor(monster);
        }

        foreach (var actor in _actors.Values)
        {
            actor.Update(_world.IsVisible(actor.Creature.Tile), elapsed);
        }

        foreach (var actor in _actors.Values.Where(actor => actor.IsGone && actor.Creature != _world.Hero).ToList())
        {
            _actors.Remove(actor.Creature);
        }

        _camera = Vector3.Lerp(_camera, GetActor(_world.Hero).Position, 1 - MathF.Exp(-6 * elapsed));
        _light.Update(_world, elapsed);
    }

    protected override void DrawWorld()
    {
        var view = Matrix.CreateLookAt(_camera + s_cameraOffset, _camera, Vector3.Up);
        var projection = CreateProjection(45, 0.5f, 60);
        _renderer.Begin(view, projection);
        _level?.Draw(view, projection, _light);
        DrawItems();
        var actors = _actors.Values.Where(actor => actor.Presence > 0.02f).ToList();
        foreach (var actor in actors)
        {
            SetLight(actor.Creature.Tile, actor.Position, actor.Presence);
            actor.Draw(_renderer);
        }

        Shapes.BlendState = BlendState.Opaque;
        Shapes.Begin(view, projection);
        foreach (var actor in actors.Where(actor => !actor.IsDead && actor.Creature != _world.Hero))
        {
            var creature = actor.Creature;
            var color = new Color(new Color(190, 60, 50).ToVector3() * actor.Presence);
            var width = 0.6f * creature.Health / creature.MaxHealth;
            Shapes.Box(actor.Position + new Vector3(0, (actor.Scale * 2.4f) + 0.15f, 0), new Vector3(width, 0.06f, 0.06f), color);
        }

        Shapes.End();
        DrawGlow(view, projection, actors);
    }

    protected override void DrawHud()
    {
        var hero = _world.Hero;
        Hud.Bar(20, 20, 260, 22, hero.Health / (float)hero.MaxHealth, Color.Firebrick);
        Hud.Text($"HP {Math.Max(0, hero.Health)}/{hero.MaxHealth}", 28, 24, Color.White);
        Hud.Bar(20, 48, 260, 6, _world.SpinCharge, _world.SpinCharge < 1 ? new Color(80, 100, 120) : new Color(130, 170, 190));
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
            ? "Left stick: move   A: slash   X: spin   B: dash   Y: potion   Back: quit"
            : "Space, left click: slash   E, right click: spin   Shift: dash   F: potion   Esc: quit", 20, ScreenHeight - 28, Color.SlateGray);
        if (_world.Status == GameStatus.Playing)
        {
            DrawLevelUp();
        }

        if (_world.Status == GameStatus.Dead)
        {
            Hud.Banner("The hero is dead", $"Depth {_world.Depth}, {_world.Gold} gold. Press {StartName} to try again", Color.Firebrick);
        }
        else if (_world.Status == GameStatus.Won)
        {
            Hud.Banner("The amulet is found", $"{_world.Gold} gold. Press {StartName} to play again", Color.Gold);
        }
    }

    private static Vector3 ToWorld(Point position)
    {
        return new Vector3(position.X, 0, position.Y);
    }

    private void Play(float elapsed)
    {
        if (_world.Status != GameStatus.Playing)
        {
            _sounds?.Update(false, elapsed);
            if (Input.IsPressed(Keys.Enter))
            {
                _world = new RogueWorld(Random);
                _celebration = CelebrationTime;
            }

            return;
        }

        _world.Update(ReadOrders(), elapsed);
        _sounds?.Update(_world.Hero is { IsMoving: true, State: CreatureState.Ready }, elapsed);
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
            Input.IsDown(Keys.Space) || Input.IsMouseDown);
    }

    private void Show(WorldEvent item)
    {
        _sounds?.Play(item);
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
        _torches = new Torches(_shownDungeon);
        _level?.Dispose();
        _level = new LevelMesh(
            GraphicsDevice, _renderer, name => GetModel($"dungeon/{name}.glb"), _shownDungeon, _torches, _world.Depth == RogueWorld.LastDepth);
        _actors.Clear();
        _light = new LevelLight(_shownDungeon);
        _camera = ToWorld(_world.Hero.Tile);
        // loads the characters now, because a load during a fight would stop the game for a moment
        foreach (var kind in Enum.GetValues<CreatureKind>())
        {
            CreateActor(kind == CreatureKind.Hero ? _world.Hero : Creature.CreateMonster(kind, Point.Zero));
        }
    }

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
            _ => ("hero/Knight.glb", (string?)null, 0.44f)
        };
        return new Actor(creature, GetModel(model), weapon is null ? null : GetModel(weapon), scale);
    }

    private void SetLight(Point tile, Vector3 position, float strength)
    {
        var light = _torches.GetLight(position + (Vector3.Up * 0.5f), Vector3.Up, _torches.FindAround(tile)) * strength;
        _renderer.SetLight(light * 0.95f, light * 0.8f, new Vector3(-0.4f, -1, -0.7f));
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
        foreach (var actor in actors)
        {
            Shapes.Disc(actor.Position + new Vector3(0, 0.02f, 0), actor.Scale * 1.1f, Color.Black * (0.6f * actor.Presence), Color.Transparent);
        }

        Shapes.End();

        Shapes.BlendState = BlendState.Additive;
        Shapes.Begin(view, projection);
        foreach (var torch in _torches.Tiles.Where(_world.IsExplored))
        {
            var flicker = 1 + (MathF.Sin((_time * 11) + torch.X) * 0.12f) + (MathF.Sin((_time * 17) + torch.Y) * 0.08f);
            var flame = Torches.GetFlame(torch);
            Shapes.Disc(flame, 0.55f * flicker, new Color(150, 75, 20) * _light.GetStrength(torch), Color.Transparent);
        }

        DrawLevelUpGlow(view);

        Shapes.End();
        Shapes.BlendState = BlendState.Opaque;
    }

    /// <summary>
    /// Gets how strong the level up shows. It comes and leaves slowly, because a flash is hard on the eyes.
    /// </summary>
    private float GetCelebration()
    {
        return MathHelper.SmoothStep(0, 1, MathHelper.Clamp(_celebration / 0.5f, 0, 1))
            * MathHelper.SmoothStep(0, 1, MathHelper.Clamp((CelebrationTime - _celebration) / 0.9f, 0, 1));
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
    private void DrawLevelUpGlow(Matrix view)
    {
        const int sparks = 18;
        var strength = GetCelebration();
        if (strength <= 0)
        {
            return;
        }

        var hero = GetActor(_world.Hero).Position;
        var camera = Matrix.Invert(view);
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

                var color = _world.Dungeon[tile] == Tile.Stairs ? new Color(120, 190, 200)
                    : !_world.Items.TryGetValue(tile, out var item) ? new Color(92, 86, 100)
                    : item == Item.Potion ? new Color(90, 170, 120) : new Color(200, 165, 80);
                Hud.Rectangle(left + (x * size), top + (y * size), size, size, color);
            }
        }

        // follows the exact position, so that the mark glides instead of jumping from tile to tile
        var hero = _world.Hero.Position * size;
        Hud.Rectangle(left + hero.X - 1, top + hero.Y - 1, size + 2, size + 2, new Color(235, 230, 220));
    }
}
