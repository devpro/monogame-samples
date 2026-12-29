using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Drawing;

namespace TinyCivilization;

public sealed class TinyCivilizationGame : SampleGame
{
    private static readonly Vector3 s_cameraOffset = new(0, 10, 7.5f);

    private CivilizationWorld _world;
    private Unit? _unit;
    private City? _city;
    private Vector3 _camera;
    private Matrix _view;
    private Matrix _projection;
    private float _time;

    public TinyCivilizationGame(SampleOptions options)
        : base("Tiny civilization", options)
    {
        Input.MapStickToArrows();
        Input.Map(Buttons.A, Keys.Tab);
        Input.Map(Buttons.X, Keys.F);
        Input.Map(Buttons.Y, Keys.C);
        Input.Map(Buttons.LeftShoulder, Keys.D1);
        Input.Map(Buttons.RightShoulder, Keys.D2);
        Background = new Color(18, 42, 74);
        _world = CreateWorld();
        _camera = ToWorld(_world.Map.Starts[0]);
        SelectNextUnit();
    }

    protected override void LoadContent()
    {
        base.LoadContent();
        // follows the size of a tile, which is small here
        (Stage.ShadeReach, Stage.ShadeEnd) = (0.4f, 60);
    }

    protected override void Step(float elapsed)
    {
        _time += elapsed;
        if (_world.Winner is not null)
        {
            if (Input.IsPressed(Keys.Enter))
            {
                _world = CreateWorld();
                SelectNextUnit();
            }

            return;
        }

        if (Input.IsClicked)
        {
            Select(PickTile(Input.MousePosition));
        }
        else if (Input.IsPressed(Keys.Enter))
        {
            _world.EndTurn();
            SelectNextUnit();
        }
        else if (Input.IsPressed(Keys.Tab, Keys.Space))
        {
            SelectNextUnit();
        }
        else if (Input.IsPressed(Keys.C))
        {
            SelectNextCity();
        }
        else if (_unit is not null)
        {
            CommandUnit(_unit);
        }

        if (_city is not null && _city.Owner == _world.Player)
        {
            if (Input.IsPressed(Keys.D1, Keys.NumPad1))
            {
                _city.Project = UnitKind.Warrior;
            }
            else if (Input.IsPressed(Keys.D2, Keys.NumPad2))
            {
                _city.Project = UnitKind.Settler;
            }
        }

        var focus = _unit?.Position ?? _city?.Position;
        if (focus is { } position)
        {
            _camera = Vector3.Lerp(_camera, ToWorld(position), 1 - MathF.Exp(-5 * elapsed));
        }
    }

    protected override Sun? GetSun()
    {
        return new Sun(new Vector3(-0.5f, -1, -0.45f), _camera, 17, 0.36f);
    }

    protected override void DrawWorld()
    {
        _view = Matrix.CreateLookAt(_camera + s_cameraOffset, _camera, Vector3.Up);
        _projection = CreateProjection(50, 0.5f, 100);
        Shapes.Begin(_view, _projection);
        Shapes.Grain = 0.16f;
        // goes on behind the map, which would else end in the dark
        Shapes.Box(ToWorld(new Point(Map.Width / 2, Map.Height / 2)) + new Vector3(0, -0.36f, 0), new Vector3(120, 0.2f, 120), new Color(30, 76, 126));
        foreach (var position in Map.Positions)
        {
            DrawTile(position);
        }

        foreach (var city in _world.Cities)
        {
            DrawCity(city);
        }

        foreach (var unit in _world.Units)
        {
            DrawUnit(unit);
        }

        Shapes.End();
    }

    protected override void DrawHud()
    {
        foreach (var city in _world.Cities)
        {
            var screen = GraphicsDevice.Viewport.Project(ToWorld(city.Position) + new Vector3(0, 0, 0.6f), _projection, _view, Matrix.Identity) / Hud.Scale;
            var label = $"{city.Population} {city.Name}";
            Hud.Rectangle(screen.X - (Hud.Measure(label, 2) / 2f) - 5, screen.Y - 3, Hud.Measure(label, 2) + 10, 20, city.Owner.Color * 0.8f);
            Hud.CenteredText(label, screen.X, screen.Y, Color.White);
        }

        var player = _world.Player;
        Hud.Rectangle(0, 0, ScreenWidth, 36, Color.Black * 0.6f);
        Hud.Text($"Turn {_world.Turn}/{CivilizationWorld.LastTurn}", 16, 10, Color.White);
        var research = player.Research is { } technology ? $"{technology} {player.Science}/{player.ScienceCost}" : "complete";
        Hud.Text($"Research: {research}", 220, 10, Color.SkyBlue);
        Hud.Text($"{player.Name} {player.Score}", 700, 10, player.Color);
        Hud.Text($"{_world.Rival.Name} {_world.Rival.Score}", 860, 10, _world.Rival.Color);

        DrawSelection();
        for (var i = 0; i < _world.Messages.Count; i++)
        {
            Hud.Text(_world.Messages[i], 16, 52 + (i * 20), i == _world.Messages.Count - 1 ? Color.White : Color.Silver);
        }

        Hud.Text(Input.HasGamePad
            ? "Left stick: move   X: found city   A: next unit   Y: next city   Start: end turn   Back: quit"
            : "Arrows: move   F: found city   Tab: next unit   C: next city   Enter: end turn   Esc: quit", 16, ScreenHeight - 26, Color.LightGray);
        if (_world.Winner is { } winner)
        {
            Hud.Banner(winner == player ? "Victory" : "Defeat", $"{player.Score} to {_world.Rival.Score}. Press {StartName} to play again", winner.Color);
        }
    }

    private static Vector3 ToWorld(Point position)
    {
        return new Vector3(position.X, 0, position.Y);
    }

    private CivilizationWorld CreateWorld()
    {
        return new CivilizationWorld(Map.Generate(Random), Random);
    }

    private void CommandUnit(Unit unit)
    {
        if (Input.IsPressed(Keys.F))
        {
            if (_world.Found(unit))
            {
                _unit = null;
                _city = _world.FindCity(unit.Position);
            }

            return;
        }

        var step = Input.IsRepeated(Keys.Up, Keys.W) ? new Point(0, -1)
            : Input.IsRepeated(Keys.Down, Keys.S) ? new Point(0, 1)
            : Input.IsRepeated(Keys.Left, Keys.A) ? new Point(-1, 0)
            : Input.IsRepeated(Keys.Right, Keys.D) ? new Point(1, 0)
            : Point.Zero;
        if (step == Point.Zero)
        {
            return;
        }

        _world.Move(unit, unit.Position + step);
        if (unit.Health <= 0)
        {
            SelectNextUnit();
        }
    }

    private void SelectNextUnit()
    {
        var units = _world.Player.Units;
        var start = _unit is null ? 0 : units.IndexOf(_unit) + 1;
        var next = Enumerable.Range(0, units.Count).Select(i => units[(start + i) % units.Count]).FirstOrDefault(unit => unit.Moves > 0);
        if (next is null)
        {
            _unit = null;
            _city ??= _world.Player.Cities.FirstOrDefault();
            return;
        }

        _unit = next;
        _city = null;
    }

    private void SelectNextCity()
    {
        var cities = _world.Player.Cities;
        if (cities.Count > 0)
        {
            _city = cities[((_city is null ? -1 : cities.IndexOf(_city)) + 1) % cities.Count];
            _unit = null;
        }
    }

    private void Select(Point? tile)
    {
        if (tile is not { } position)
        {
            return;
        }

        var unit = _world.FindUnit(position);
        var city = _world.FindCity(position);
        // selects the city on a second click, when a unit stands in it
        if (unit?.Owner == _world.Player && (unit != _unit || city is null))
        {
            (_unit, _city) = (unit, null);
        }
        else if (city is not null)
        {
            (_unit, _city) = (null, city);
        }
    }

    private Point? PickTile(Point screen)
    {
        var viewport = GraphicsDevice.Viewport;
        var near = viewport.Unproject(new Vector3(screen.X, screen.Y, 0), _projection, _view, Matrix.Identity);
        var far = viewport.Unproject(new Vector3(screen.X, screen.Y, 1), _projection, _view, Matrix.Identity);
        var direction = far - near;
        if (direction.Y >= 0)
        {
            return null;
        }

        var hit = near - (direction * (near.Y / direction.Y));
        var position = new Point((int)MathF.Round(hit.X), (int)MathF.Round(hit.Z));
        return Map.Contains(position) ? position : null;
    }

    private void DrawSelection()
    {
        var top = ScreenHeight - 130;
        if (_unit is not null)
        {
            Hud.Rectangle(0, top, 420, 92, Color.Black * 0.6f);
            Hud.Text($"{_unit.Kind}", 16, top + 12, Color.Gold, 3);
            Hud.Text($"Moves {_unit.Moves}/{Unit.MaxMoves}   Health {_unit.Health}/{Unit.MaxHealth}", 16, top + 42, Color.White);
            var terrain = _world.Map[_unit.Position];
            var advice = _unit.Kind == UnitKind.Settler && _world.CanFound(_unit.Position) ? "   F: found city" : string.Empty;
            Hud.Text($"{terrain}{advice}", 16, top + 64, Color.Silver);
        }
        else if (_city is not null)
        {
            var yield = _world.GetYield(_city);
            Hud.Rectangle(0, top - 24, 560, 116, Color.Black * 0.6f);
            Hud.Text($"{_city.Name}, population {_city.Population}", 16, top - 12, Color.Gold, 3);
            Hud.Text($"Food {_city.Food}/{_city.GrowthCost} (+{yield.Food - (_city.Population * 2)})", 16, top + 20, Color.LightGreen);
            Hud.Text($"{_city.Project} {_city.Production}/{_city.ProjectCost} (+{yield.Production})", 16, top + 42, Color.Orange);
            var (warrior, settler) = Input.HasGamePad ? ("LB", "RB") : ("1", "2");
            var advice = _city.Owner == _world.Player
                ? $"{warrior}: warrior   {settler}: settler (needs population 2)"
                : "Enemy city";
            Hud.Text(advice, 16, top + 64, Color.Silver);
        }
    }

    private void DrawTile(Point position)
    {
        var terrain = _world.Map[position];
        var center = ToWorld(position);
        // gives each tile its own trees and stones, which are the same in each picture
        var random = new Random((position.X * 397) + (position.Y * 7919));
        if (terrain == Terrain.Ocean)
        {
            DrawSea(position, center);
            return;
        }

        var color = terrain switch
        {
            Terrain.Grass => new Color(104, 158, 78),
            Terrain.Plains => new Color(196, 176, 104),
            Terrain.Forest => new Color(82, 130, 66),
            Terrain.Hills => new Color(142, 146, 84),
            _ => new Color(126, 128, 112)
        };
        // changes the tone a little, so that the tiles can be counted without a hard grid
        Shapes.Box(center - new Vector3(0, 0.2f, 0), new Vector3(1, 0.4f, 1), Color.Lerp(color, Color.Black, random.NextSingle() * 0.07f));
        switch (terrain)
        {
            case Terrain.Grass:
                for (var i = 0; i < 2; i++)
                {
                    DrawStone(GetSpot(random, center, 0.42f), 0.1f + (random.NextSingle() * 0.08f), new Color(74, 132, 62), random);
                }

                break;
            case Terrain.Plains:
                DrawField(center, random);
                break;
            case Terrain.Forest:
                foreach (var (x, z) in new[] { (-0.3f, -0.28f), (0.02f, -0.33f), (0.3f, -0.2f), (-0.34f, 0.08f), (0.34f, 0.14f), (-0.2f, 0.34f), (0.14f, 0.36f) })
                {
                    DrawTree(center + new Vector3(x, 0, z), 0.75f + (random.NextSingle() * 0.45f), random);
                }

                break;
            case Terrain.Hills:
                DrawHill(center + new Vector3(-0.2f, 0, -0.18f), 0.62f, 0.4f, random);
                DrawHill(center + new Vector3(0.22f, 0, 0.16f), 0.56f, 0.3f, random);
                DrawHill(center + new Vector3(0.24f, 0, -0.26f), 0.4f, 0.22f, random);
                break;
            case Terrain.Mountain:
                DrawMountain(center, 0.92f, 0.95f + (random.NextSingle() * 0.3f), random);
                DrawMountain(center + new Vector3(-0.27f, 0, 0.26f), 0.5f, 0.42f, random);
                DrawMountain(center + new Vector3(0.29f, 0, 0.22f), 0.44f, 0.34f, random);
                break;
        }
    }

    private void DrawSea(Point position, Vector3 center)
    {
        // counts the land around, because the water is paler near a beach
        var shores = 0;
        for (var i = 0; i < 9; i++)
        {
            var other = new Point(position.X + (i % 3) - 1, position.Y + (i / 3) - 1);
            shores += other.X >= 0 && other.Y >= 0 && other.X < Map.Width && other.Y < Map.Height && _world.Map[other] != Terrain.Ocean ? 1 : 0;
        }

        var color = Color.Lerp(new Color(34, 84, 136), new Color(74, 146, 168), MathF.Min(1, shores / 4f));
        // keeps all the tiles at one level, because a step between two of them would show as a line
        Shapes.Box(center + new Vector3(0, -0.3f, 0), new Vector3(1, 0.2f, 1), color);
        var random = new Random((position.X * 31) + (position.Y * 1009));
        if (random.NextSingle() < 0.4f)
        {
            // comes and goes slowly, as a calm wave does
            var strength = 0.5f + (0.5f * MathF.Sin((_time * 0.7f) + (random.NextSingle() * 6)));
            var place = GetSpot(random, center, 0.3f) + new Vector3(strength * 0.1f, -0.195f, 0);
            Shapes.Box(place, new Vector3(0.34f, 0.006f, 0.035f), Color.Lerp(color, new Color(170, 206, 214), strength * 0.55f));
        }
    }

    private static Vector3 GetSpot(Random random, Vector3 center, float reach)
    {
        return center + new Vector3((random.NextSingle() - 0.5f) * 2 * reach, 0, (random.NextSingle() - 0.5f) * 2 * reach);
    }

    private void DrawStone(Vector3 place, float size, Color color, Random random)
    {
        Shapes.Rock(Matrix.CreateTranslation(place), new Vector3(size, size * 0.9f, size), color, random.Next(100));
    }

    private void DrawField(Vector3 center, Random random)
    {
        if (random.NextSingle() < 0.35f)
        {
            DrawTree(GetSpot(random, center, 0.32f), 0.6f, random);
            return;
        }

        for (var row = 0; row < 5; row++)
        {
            var color = Color.Lerp(new Color(214, 184, 92), new Color(180, 156, 78), random.NextSingle());
            Shapes.Box(center + new Vector3(0, 0.02f, -0.32f + (row * 0.16f)), new Vector3(0.74f, 0.07f, 0.08f), color);
        }
    }

    private void DrawTree(Vector3 foot, float size, Random random)
    {
        var color = Color.Lerp(new Color(44, 96, 56), new Color(92, 132, 58), random.NextSingle());
        var yaw = random.NextSingle() * 3;
        Shapes.Box(foot + new Vector3(0, 0.05f * size, 0), new Vector3(0.05f, 0.12f, 0.05f) * size, new Color(104, 72, 48), yaw);
        // turns each part, so that the tree looks round from the height of the camera
        for (var i = 0; i < 3; i++)
        {
            var width = (0.34f - (i * 0.08f)) * size;
            Shapes.Pyramid(foot + new Vector3(0, (0.09f + (i * 0.12f)) * size, 0), new Vector3(width, 0.24f * size, width), Color.Lerp(color, Color.White, i * 0.05f), yaw + (i * 0.7f));
        }
    }

    private void DrawHill(Vector3 foot, float width, float height, Random random)
    {
        Shapes.Rock(Matrix.CreateTranslation(foot), new Vector3(width, height, width), new Color(134, 142, 80), random.Next(100));
    }

    private void DrawMountain(Vector3 foot, float width, float height, Random random)
    {
        var yaw = random.NextSingle() * 0.8f;
        Shapes.Pyramid(foot, new Vector3(width, height, width), new Color(122, 118, 122), yaw);
        Shapes.Pyramid(foot, new Vector3(width * 0.94f, height * 0.8f, width * 0.94f), new Color(108, 106, 112), yaw + 0.8f);
        // covers the top of the mountain, with the same slope
        Shapes.Pyramid(foot + new Vector3(0, height * 0.66f, 0), new Vector3(width * 0.36f, height * 0.36f, width * 0.36f), new Color(228, 232, 238), yaw);
    }

    private void DrawCity(City city)
    {
        var center = ToWorld(city.Position);
        var houses = Math.Min(city.Population + 1, 6);
        for (var i = 0; i < houses; i++)
        {
            var angle = i * MathHelper.TwoPi / houses;
            var house = center + new Vector3(MathF.Cos(angle) * 0.34f, 0, MathF.Sin(angle) * 0.34f);
            Shapes.Box(house + new Vector3(0, 0.11f, 0), new Vector3(0.2f, 0.22f, 0.2f), Color.Beige);
            Shapes.Pyramid(house + new Vector3(0, 0.22f, 0), new Vector3(0.26f, 0.16f, 0.26f), city.Owner.Color);
        }

        if (_city == city)
        {
            DrawMarker(center);
        }
    }

    private void DrawUnit(Unit unit)
    {
        // stands on the top of a hill, which would else hide it
        var center = ToWorld(unit.Position) + new Vector3(0, _world.Map[unit.Position] == Terrain.Hills ? 0.16f : 0, 0);
        var color = unit.Owner.Color;
        if (unit.Kind == UnitKind.Warrior)
        {
            Shapes.Box(center + new Vector3(0, 0.22f, 0), new Vector3(0.24f, 0.44f, 0.18f), color);
            Shapes.Box(center + new Vector3(0, 0.54f, 0), new Vector3(0.18f, 0.18f, 0.18f), new Color(240, 200, 160));
            Shapes.Box(center + new Vector3(0.18f, 0.42f, 0), new Vector3(0.04f, 0.84f, 0.04f), Color.SaddleBrown);
            Shapes.Pyramid(center + new Vector3(0.18f, 0.84f, 0), new Vector3(0.09f, 0.16f, 0.09f), Color.Silver);
            Shapes.Box(center + new Vector3(-0.16f, 0.28f, 0.06f), new Vector3(0.05f, 0.26f, 0.24f), Color.Goldenrod);
        }
        else
        {
            Shapes.Box(center + new Vector3(0, 0.18f, 0), new Vector3(0.52f, 0.14f, 0.3f), Color.SaddleBrown);
            Shapes.Box(center + new Vector3(0, 0.36f, 0), new Vector3(0.44f, 0.24f, 0.3f), Color.AntiqueWhite);
            Shapes.Box(center + new Vector3(0, 0.5f, 0), new Vector3(0.3f, 0.06f, 0.3f), color);
            foreach (var side in (float[])[-1, 1])
            {
                Shapes.Box(center + new Vector3(side * 0.18f, 0.1f, 0), new Vector3(0.18f, 0.18f, 0.38f), new Color(70, 45, 25));
            }
        }

        if (unit.Health < Unit.MaxHealth)
        {
            var width = 0.6f * unit.Health / Unit.MaxHealth;
            Shapes.Box(center + new Vector3(0, 1.05f, 0), new Vector3(width, 0.06f, 0.06f), Color.Red);
        }

        if (_unit == unit)
        {
            DrawMarker(center);
        }
    }

    private void DrawMarker(Vector3 center)
    {
        var size = 0.96f + (MathF.Sin(_time * 5) * 0.03f);
        foreach (var side in (float[])[-1, 1])
        {
            Shapes.Box(center + new Vector3(side * size / 2, 0.03f, 0), new Vector3(0.05f, 0.05f, size), Color.White);
            Shapes.Box(center + new Vector3(0, 0.03f, side * size / 2), new Vector3(size, 0.05f, 0.05f), Color.White);
        }
    }
}
