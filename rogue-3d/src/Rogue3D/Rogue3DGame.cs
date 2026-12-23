using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SampleKit;

namespace Rogue3D;

public sealed class Rogue3DGame : SampleGame
{
    private static readonly Vector3 s_cameraOffset = new(0, 10.5f, 6.5f);

    private readonly Dictionary<Creature, Vector3> _drawnPositions = [];
    private RogueWorld _world;
    private Vector3 _camera;
    private float _time;

    public Rogue3DGame(SampleOptions options)
        : base("Rogue 3D", options)
    {
        Background = new Color(8, 8, 14);
        _world = new RogueWorld(Random);
        _camera = ToWorld(_world.Hero.Position);
    }

    protected override void Step(float elapsed)
    {
        _time += elapsed;
        var depth = _world.Depth;
        if (_world.Status != GameStatus.Playing)
        {
            if (Input.IsPressed(Keys.Enter))
            {
                _world = new RogueWorld(Random);
                ResetView();
            }

            return;
        }

        if (ReadDirection() is { } direction)
        {
            _world.Move(direction);
        }
        else if (Input.IsPressed(Keys.P))
        {
            _world.DrinkPotion();
        }
        else if (Input.IsRepeated(Keys.Space))
        {
            _world.Wait();
        }

        if (_world.Depth != depth)
        {
            ResetView();
        }

        var blend = 1 - MathF.Exp(-14 * elapsed);
        Follow(_world.Hero, blend);
        foreach (var monster in _world.Monsters)
        {
            Follow(monster, blend);
        }

        _camera = Vector3.Lerp(_camera, _drawnPositions[_world.Hero], 1 - MathF.Exp(-6 * elapsed));
    }

    protected override void DrawWorld()
    {
        var view = Matrix.CreateLookAt(_camera + s_cameraOffset, _camera, Vector3.Up);
        Shapes.Begin(view, CreateProjection(50, 0.5f, 60));
        for (var x = 0; x < Dungeon.Width; x++)
        {
            for (var y = 0; y < Dungeon.Height; y++)
            {
                DrawTile(new Point(x, y));
            }
        }

        foreach (var (position, item) in _world.Items)
        {
            if (_world.IsVisible(position))
            {
                DrawItem(ToWorld(position), item);
            }
        }

        foreach (var monster in _world.Monsters.Where(monster => _world.IsVisible(monster.Position)))
        {
            DrawCreature(monster);
        }

        DrawCreature(_world.Hero);
        Shapes.End();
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

        Hud.Text("Arrows: move and attack   Space: wait   P: potion   Esc: quit", 20, ScreenHeight - 28, Color.SlateGray);
        if (_world.Status == GameStatus.Dead)
        {
            Hud.Banner("The hero is dead", $"Depth {_world.Depth}, {_world.Gold} gold. Press Enter to try again", Color.Firebrick);
        }
        else if (_world.Status == GameStatus.Won)
        {
            Hud.Banner("The amulet is found", $"{_world.Gold} gold. Press Enter to play again", Color.Gold);
        }
    }

    private static Vector3 ToWorld(Point position)
    {
        return new Vector3(position.X, 0, position.Y);
    }

    private Point? ReadDirection()
    {
        return Input.IsRepeated(Keys.Up, Keys.W) ? Directions.Up
            : Input.IsRepeated(Keys.Down, Keys.S) ? Directions.Down
            : Input.IsRepeated(Keys.Left, Keys.A) ? Directions.Left
            : Input.IsRepeated(Keys.Right, Keys.D) ? Directions.Right
            : null;
    }

    private void ResetView()
    {
        _drawnPositions.Clear();
        _camera = ToWorld(_world.Hero.Position);
    }

    private void Follow(Creature creature, float blend)
    {
        var target = ToWorld(creature.Position);
        _drawnPositions[creature] = _drawnPositions.TryGetValue(creature, out var current)
            ? Vector3.Lerp(current, target, blend)
            : target;
    }

    private void DrawTile(Point position)
    {
        if (!_world.IsExplored(position))
        {
            return;
        }

        var light = 0.4f;
        if (_world.IsVisible(position))
        {
            var distance = Vector2.Distance(position.ToVector2(), _world.Hero.Position.ToVector2());
            light = MathHelper.Lerp(1.5f, 0.8f, distance / 7);
        }

        var center = ToWorld(position);
        // varies the color a little, so that the player sees the tiles move
        var isEven = (position.X + position.Y) % 2 == 0;
        switch (_world.Dungeon[position])
        {
            case Tile.Wall:
                Shapes.Box(center + new Vector3(0, 0.15f, 0), new Vector3(1, 0.6f, 1), Dim(new Color(112, 104, 128), light));
                break;
            case Tile.Floor:
                var color = isEven ? new Color(98, 82, 66) : new Color(88, 74, 60);
                Shapes.Box(center - new Vector3(0, 0.1f, 0), new Vector3(1, 0.1f, 1), Dim(color, light));
                break;
            case Tile.Stairs when _world.Depth == RogueWorld.LastDepth:
                Shapes.Box(center, new Vector3(0.6f, 0.4f, 0.6f), Dim(Color.LightGray, light));
                Shapes.Pyramid(center + new Vector3(0, 0.4f, 0), new Vector3(0.35f, 0.5f, 0.35f), Color.Gold, _time * 2);
                break;
            case Tile.Stairs:
                for (var i = 0; i < 4; i++)
                {
                    var step = new Vector3((i * 0.25f) - 0.375f, -0.1f - (i * 0.15f), 0);
                    Shapes.Box(center + step, new Vector3(0.25f, 0.1f, 0.9f), Dim(Color.Turquoise, light * (1 - (i * 0.15f))));
                }

                break;
        }
    }

    private void DrawItem(Vector3 position, Item item)
    {
        var height = 0.25f + (MathF.Sin(_time * 3) * 0.05f);
        var center = position + new Vector3(0, height, 0);
        switch (item)
        {
            case Item.Potion:
                Shapes.Box(center, new Vector3(0.25f, 0.25f, 0.25f), Color.HotPink, _time);
                Shapes.Box(center + new Vector3(0, 0.18f, 0), new Vector3(0.1f, 0.14f, 0.1f), Color.White, _time);
                break;
            case Item.Gold:
                Shapes.Box(center, new Vector3(0.3f, 0.3f, 0.06f), Color.Gold, _time * 2);
                break;
            case Item.Sword:
                Shapes.Box(center + new Vector3(0, 0.15f, 0), new Vector3(0.08f, 0.6f, 0.04f), Color.LightCyan, _time);
                Shapes.Box(center, new Vector3(0.28f, 0.06f, 0.08f), Color.SaddleBrown, _time);
                break;
        }
    }

    private void DrawCreature(Creature creature)
    {
        // uses the tile when the first update has not run yet
        var position = _drawnPositions.GetValueOrDefault(creature, ToWorld(creature.Position));
        var (color, size) = creature.Kind switch
        {
            CreatureKind.Rat => (new Color(170, 130, 100), 0.45f),
            CreatureKind.Goblin => (new Color(90, 180, 70), 0.75f),
            CreatureKind.Ogre => (new Color(200, 90, 60), 1.15f),
            _ => (new Color(70, 130, 220), 0.9f)
        };
        Shapes.Box(position + new Vector3(0, 0.3f * size, 0), new Vector3(0.5f, 0.6f, 0.35f) * size, color);
        var skin = creature.Kind == CreatureKind.Hero ? new Color(240, 200, 160) : Dim(color, 1.25f);
        Shapes.Box(position + new Vector3(0, 0.77f * size, 0), new Vector3(0.32f, 0.32f, 0.32f) * size, skin);
        if (creature.Kind == CreatureKind.Hero)
        {
            Shapes.Box(position + new Vector3(0.32f, 0.5f, 0.1f), new Vector3(0.06f, 0.6f, 0.06f), Color.LightCyan);
        }
        else
        {
            var ratio = creature.Health / (float)creature.MaxHealth;
            Shapes.Box(position + new Vector3(0, size + 0.15f, 0), new Vector3(0.6f * ratio, 0.06f, 0.06f), Color.Red);
        }
    }

    private static Color Dim(Color color, float light)
    {
        return new Color(color.ToVector3() * light);
    }
}
