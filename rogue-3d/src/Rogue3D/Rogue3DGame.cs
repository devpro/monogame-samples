using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Models;

namespace Rogue3D;

public sealed class Rogue3DGame : SampleGame
{
    private static readonly Vector3 s_cameraOffset = new(0, 8.4f, 6);

    private readonly Dictionary<string, GltfModel> _models = [];
    private readonly Dictionary<Creature, Actor> _actors = [];
    private readonly StepPace _pace = new();
    private readonly float[,] _brightness = new float[Dungeon.Width, Dungeon.Height];
    private RogueWorld _world;
    private Dungeon? _shownDungeon;
    private Torches _torches;
    private LevelMesh? _level;
    private ModelRenderer _renderer = null!;
    private Vector3 _camera;
    private float _time;
    private Point _direction = Directions.Up;

    public Rogue3DGame(SampleOptions options)
        : base("Rogue 3D", options)
    {
        Input.MapStickToArrows();
        Input.Map(Buttons.A, Keys.Space);
        Input.Map(Buttons.X, Keys.P);
        Background = new Color(8, 8, 14);
        _world = new RogueWorld(Random);
        _torches = new Torches(_world.Dungeon);
    }

    protected override void LoadContent()
    {
        base.LoadContent();
        _renderer = new ModelRenderer(GraphicsDevice);
        ShowLevel();
    }

    protected override void UnloadContent()
    {
        _level?.Dispose();
        _renderer.Dispose();
        base.UnloadContent();
    }

    protected override void Step(float elapsed)
    {
        _time += elapsed;
        Play(elapsed);
        if (_world.Dungeon != _shownDungeon)
        {
            ShowLevel();
        }

        foreach (var strike in _world.TakeStrikes())
        {
            GetActor(strike.Attacker).Strike(strike.Target);
            GetActor(strike.Target).Suffer();
        }

        foreach (var monster in _world.Monsters)
        {
            GetActor(monster);
        }

        foreach (var actor in _actors.Values)
        {
            actor.Update(elapsed);
        }

        foreach (var actor in _actors.Values.Where(actor => actor.IsGone && actor.Creature != _world.Hero).ToList())
        {
            _actors.Remove(actor.Creature);
        }

        _camera = Vector3.Lerp(_camera, GetActor(_world.Hero).Position, 1 - MathF.Exp(-6 * elapsed));
        UpdateBrightness(1 - MathF.Exp(-8 * elapsed));
    }

    protected override void DrawWorld()
    {
        var view = Matrix.CreateLookAt(_camera + s_cameraOffset, _camera, Vector3.Up);
        var projection = CreateProjection(45, 0.5f, 60);
        _renderer.Begin(view, projection);
        _level?.Draw(view, projection, _brightness);
        DrawItems();
        var actors = _actors.Values.Where(actor => _world.IsVisible(actor.Creature.Position)).ToList();
        foreach (var actor in actors)
        {
            SetLight(actor.Creature.Position, actor.Position);
            actor.Draw(_renderer);
        }

        Shapes.BlendState = BlendState.Opaque;
        Shapes.Begin(view, projection);
        foreach (var actor in actors.Where(actor => !actor.IsDead && actor.Creature != _world.Hero))
        {
            var creature = actor.Creature;
            var width = 0.6f * creature.Health / creature.MaxHealth;
            Shapes.Box(actor.Position + new Vector3(0, (actor.Scale * 2.4f) + 0.15f, 0), new Vector3(width, 0.06f, 0.06f), Color.Red);
        }

        Shapes.End();
        DrawGlow(view, projection, actors);
    }

    protected override void DrawHud()
    {
        var hero = _world.Hero;
        Hud.Bar(20, 20, 260, 22, hero.Health / (float)hero.MaxHealth, Color.Firebrick);
        Hud.Text($"HP {Math.Max(0, hero.Health)}/{hero.MaxHealth}", 28, 24, Color.White);
        Hud.Bar(20, 52, 260, 8, _world.Experience / (float)_world.NextLevelExperience, Color.MediumPurple);
        Hud.Text($"Level {_world.Level}   Attack {hero.Attack}", 20, 72, Color.White);
        Hud.Text($"Potions {_world.Potions}   Gold {_world.Gold}", 20, 96, Color.Gold);
        Hud.Text($"Depth {_world.Depth}/{RogueWorld.LastDepth}", ScreenWidth - 150, 20, Color.White);

        for (var i = 0; i < _world.Messages.Count; i++)
        {
            var isLast = i == _world.Messages.Count - 1;
            Hud.Text(_world.Messages[i], 20, ScreenHeight - 150 + (i * 22), isLast ? Color.White : Color.Gray);
        }

        Hud.Text(Input.HasGamePad
            ? "Left stick: move and attack   A: wait   X: potion   Back: quit"
            : "Arrows: move and attack   Space: wait   P: potion   Esc: quit", 20, ScreenHeight - 28, Color.SlateGray);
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
            if (Input.IsPressed(Keys.Enter))
            {
                _world = new RogueWorld(Random);
            }
        }
        else if (ReadDirection(elapsed) is { } direction)
        {
            var position = _world.Hero.Position;
            _world.Move(direction);
            _pace.Start(_world.Hero.Position == position);
        }
        else if (Input.IsPressed(Keys.P))
        {
            _world.DrinkPotion();
        }
        else if (Input.IsRepeated(Keys.Space))
        {
            _world.Wait();
        }
    }

    private Point? ReadDirection(float elapsed)
    {
        var isPressed = false;
        var isHeld = false;
        // reads the last direction first, so that a second key held at the same time does not take over
        foreach (var direction in Directions.All.OrderByDescending(direction => direction == _direction))
        {
            var keys = GetKeys(direction);
            if (Input.IsPressed(keys))
            {
                _direction = direction;
                isPressed = true;
                break;
            }

            if (!isHeld && Input.IsDown(keys))
            {
                _direction = direction;
                isHeld = true;
            }
        }

        return _pace.IsReady(isPressed, isHeld, elapsed) ? _direction : null;
    }

    private static Keys[] GetKeys(Point direction)
    {
        return direction == Directions.Up ? [Keys.Up, Keys.W]
            : direction == Directions.Down ? [Keys.Down, Keys.S]
            : direction == Directions.Left ? [Keys.Left, Keys.A]
            : [Keys.Right, Keys.D];
    }

    private void ShowLevel()
    {
        _shownDungeon = _world.Dungeon;
        _torches = new Torches(_shownDungeon);
        _level?.Dispose();
        _level = new LevelMesh(
            GraphicsDevice, _renderer, name => GetModel($"dungeon/{name}.glb"), _shownDungeon, _torches, _world.Depth == RogueWorld.LastDepth);
        _actors.Clear();
        Array.Clear(_brightness);
        _camera = ToWorld(_world.Hero.Position);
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

    private void UpdateBrightness(float blend)
    {
        for (var x = 0; x < Dungeon.Width; x++)
        {
            for (var y = 0; y < Dungeon.Height; y++)
            {
                var tile = new Point(x, y);
                var target = 0f;
                if (_world.IsVisible(tile))
                {
                    target = MathHelper.Lerp(1.9f, 1.2f, Vector2.Distance(tile.ToVector2(), _world.Hero.Position.ToVector2()) / 7);
                }
                else if (_world.IsExplored(tile))
                {
                    target = 0.5f;
                }

                _brightness[x, y] = MathHelper.Lerp(_brightness[x, y], target, blend);
            }
        }
    }

    private void SetLight(Point tile, Vector3 position)
    {
        var light = _torches.GetLight(position + (Vector3.Up * 0.5f), Vector3.Up, _torches.FindAround(tile));
        _renderer.SetLight(light * 0.95f, light * 0.8f, new Vector3(-0.4f, -1, -0.7f));
    }

    private void DrawItems()
    {
        foreach (var (tile, item) in _world.Items.Where(entry => _world.IsVisible(entry.Key)))
        {
            var (name, scale, height) = item switch
            {
                Item.Potion => ("bottle_A_green", 0.6f, 0.05f),
                Item.Gold => ("coin_stack_small", 0.55f, 0.03f),
                _ => ("sword_shield_gold", 0.4f, 0.45f)
            };
            var position = ToWorld(tile);
            SetLight(tile, position);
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
            Shapes.Disc(actor.Position + new Vector3(0, 0.02f, 0), actor.Scale * 1.1f, Color.Black * 0.6f, Color.Transparent);
        }

        Shapes.End();

        Shapes.BlendState = BlendState.Additive;
        Shapes.Begin(view, projection);
        foreach (var torch in _torches.Tiles.Where(_world.IsVisible))
        {
            var flicker = 1 + (MathF.Sin((_time * 11) + torch.X) * 0.12f) + (MathF.Sin((_time * 17) + torch.Y) * 0.08f);
            var flame = Torches.GetFlame(torch);
            Shapes.Disc(flame, 0.55f * flicker, new Color(150, 75, 20), Color.Transparent);
        }

        Shapes.End();
        Shapes.BlendState = BlendState.Opaque;
    }
}
