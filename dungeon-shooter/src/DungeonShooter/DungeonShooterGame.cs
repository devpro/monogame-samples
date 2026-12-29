using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SampleKit;
using SampleKit.Drawing;
using SampleKit.Models;

namespace DungeonShooter;

public sealed class DungeonShooterGame : SampleGame
{
    private const float FogStart = 14;
    private const float FogEnd = 46;
    private const float MouseSpeed = 0.0024f;
    private const float StickSpeed = 3.2f;
    private const float KeySpeed = 2.4f;
    private const float MessageTime = 4;
    private const int MapReach = 12;

    private static readonly Color s_fireColor = new(210, 105, 35);
    private static readonly Color s_orbColor = new(40, 150, 130);
    private static readonly Color s_boltColor = new(60, 130, 170);

    private readonly bool _isSilent;
    private readonly Dictionary<string, GltfModel> _models = [];
    private readonly Dictionary<Monster, MonsterView> _views = [];
    private readonly List<Particle> _particles = [];
    private readonly List<Trace> _traces = [];
    private readonly bool[,] _isExplored = new bool[Level.Size, Level.Size];
    private Battle _battle;
    private Player _savedPlayer;
    private Torches _torches;
    private LevelMesh? _mesh;
    private ModelRenderer _renderer = null!;
    private ShooterSounds? _sounds;
    private Point? _exploredFrom;
    private string _message = "";
    private float _messageTime;
    private float _time;
    private float _pain;
    private float _recoil;
    private float _walk;
    private float _mouseScale = 1;
    private bool _isFinished;

    public DungeonShooterGame(SampleOptions options)
        : base("Dungeon shooter", options)
    {
        Background = new Color(6, 6, 11);
        HoldsMouse = true;
        _isSilent = options.IsScripted;
        Input.Map(Buttons.RightTrigger, Keys.Space);
        Input.Map(Buttons.Y, Keys.E);
        Input.Map(Buttons.RightShoulder, Keys.E);
        _savedPlayer = new Player();
        _battle = new Battle(Random, 1, _savedPlayer.Copy());
        _torches = new Torches(_battle.Level);
    }

    protected override void LoadContent()
    {
        base.LoadContent();
        _renderer = new ModelRenderer(GraphicsDevice);
        _sounds = _isSilent ? null : new ShooterSounds(Path.Combine(AppContext.BaseDirectory, "Assets", "sounds"));
        ShowLevel();
    }

    protected override void UnloadContent()
    {
        _sounds?.Dispose();
        _mesh?.Dispose();
        _renderer.Dispose();
        base.UnloadContent();
    }

    protected override void Step(float elapsed)
    {
        _time += elapsed;
        _messageTime -= elapsed;
        if (_isFinished || !_battle.Player.IsAlive)
        {
            if (Input.IsPressed(Keys.Enter))
            {
                Enter(_isFinished ? 1 : _battle.Depth, _isFinished ? new Player() : _savedPlayer);
                _isFinished = false;
            }
        }
        else if (_battle.IsWon)
        {
            _isFinished = _battle.Depth == Battle.LastDepth;
            if (!_isFinished)
            {
                Enter(_battle.Depth + 1, _battle.Player);
            }
        }

        SetMouseSpeed();
        _battle.Update(ReadOrders(elapsed), elapsed);
        foreach (var item in _battle.TakeEvents())
        {
            _sounds?.Play(item, _battle.Player);
            Show(item);
        }

        foreach (var monster in _battle.Monsters)
        {
            GetView(monster).Update(elapsed);
        }

        UpdateEffects(elapsed);
        Explore();
        _sounds?.Update(_battle.Player, elapsed);
    }

    protected override void DrawWorld()
    {
        var player = _battle.Player;
        var bob = MathF.Abs(MathF.Sin(_walk)) * 0.05f;
        // falls to the floor when the player dies
        var eye = player.IsAlive ? player.Eye + new Vector3(0, bob, 0) : new Vector3(player.Eye.X, 0.6f, player.Eye.Z);
        var view = Matrix.CreateLookAt(eye, eye + player.Aim, Vector3.Up);
        var projection = CreateProjection(72, 0.08f, 90);
        _mesh?.Draw(view, projection, Background, FogStart, FogEnd);

        _renderer.Begin(view, projection);
        _renderer.SetFog(Background, FogStart, FogEnd);
        var frustum = Stage.GetFrustum(view, projection);
        DrawObjects(view, projection, frustum);
        foreach (var monster in _battle.Monsters)
        {
            var center = new Vector3(monster.Position.X, 1.2f, monster.Position.Y);
            if (frustum.Intersects(new BoundingSphere(center, 2.6f)))
            {
                SetLight(monster.Position);
                GetView(monster).Draw(_renderer);
            }
        }

        DrawEffects(view, projection);
        if (player.IsAlive)
        {
            DrawWeapon(projection);
        }
    }

    protected override void DrawHud()
    {
        var player = _battle.Player;
        DrawPain();
        Hud.Bar(20, ScreenHeight - 62, 220, 22, player.Health / Player.MaxHealth, Color.Firebrick);
        Hud.Text($"Health {MathF.Ceiling(player.Health):0}", 28, ScreenHeight - 58, Color.White);

        var weapon = Weapon.Get(player.Weapon).Name;
        Hud.Text(weapon, ScreenWidth - Hud.Measure(weapon, 3) - 24, ScreenHeight - 92, Color.Silver, 3);
        var ammo = player.Ammo is { } count ? $"{count}" : "no limit";
        Hud.Text(ammo, ScreenWidth - Hud.Measure(ammo, 4) - 24, ScreenHeight - 62, player.Ammo == 0 ? Color.OrangeRed : Color.Gold, 4);

        Hud.Text($"Floor {_battle.Depth}/{Battle.LastDepth}", 20, 20, Color.White, 3);
        var goal = player.HasKey ? "Go to the door" : _battle.Depth == Battle.LastDepth ? "Beat the Bone King" : "Find the key";
        Hud.Text(goal, 20, 52, Color.Gold);
        DrawMap();
        DrawKing();
        if (player.IsAlive && !_isFinished)
        {
            DrawAim();
        }

        if (_messageTime > 0)
        {
            Hud.CenteredText(_message, ScreenWidth / 2f, ScreenHeight - 150, Color.White * MathHelper.Clamp(_messageTime, 0, 1));
        }

        Hud.Text(Input.HasGamePad
            ? "Left stick: move   Right stick: aim   Right trigger: fire   Y: next weapon   Back: quit"
            : $"{KeyPositions.GetLabel(Keys.W, Keys.A, Keys.S, Keys.D)}: move   Mouse: aim and fire   1, 2, 3 or E: weapon   Esc: quit",
            20, ScreenHeight - 28, Color.SlateGray);
        if (_isFinished)
        {
            Hud.Banner("The king is dead", $"Press {StartName} to play again", Color.Gold);
        }
        else if (!player.IsAlive)
        {
            Hud.Banner("The hero is dead", $"Press {StartName} to try the floor again", Color.Firebrick);
        }
    }

    private static Vector3 ToWorld(Vector2 position, float height)
    {
        return new Vector3(position.X, height, position.Y);
    }

    private Orders ReadOrders(float elapsed)
    {
        // turns slowly near the center of the stick, which helps to aim
        var stick = Input.RightStick * Input.RightStick.Length() * StickSpeed * elapsed;
        var keys = ((Input.IsDown(Keys.Right) ? 1 : 0) - (Input.IsDown(Keys.Left) ? 1 : 0)) * KeySpeed * elapsed;
        var mouse = Input.MouseMove * MouseSpeed * _mouseScale;
        var turn = new Vector2(-mouse.X - stick.X - keys, -mouse.Y + (stick.Y * 0.7f));
        var move = Input.Stick + new Vector2(
            (Input.IsDown(Keys.D) ? 1 : 0) - (Input.IsDown(Keys.A) ? 1 : 0),
            (Input.IsDown(Keys.W, Keys.Up) ? 1 : 0) - (Input.IsDown(Keys.S, Keys.Down) ? 1 : 0));
        WeaponKind? weapon = Input.IsPressed(Keys.D1, Keys.NumPad1) ? WeaponKind.Blaster
            : Input.IsPressed(Keys.D2, Keys.NumPad2) ? WeaponKind.Repeater
            : Input.IsPressed(Keys.D3, Keys.NumPad3) ? WeaponKind.Staff
            : null;
        return new Orders(
            move, turn, Input.IsMouseDown || Input.IsDown(Keys.Space), weapon, Input.IsPressed(Keys.E) || Input.WheelMove != 0);
    }

    private void SetMouseSpeed()
    {
        var change = (Input.IsPressed(Keys.PageUp) ? 1 : 0) - (Input.IsPressed(Keys.PageDown) ? 1 : 0);
        if (change != 0)
        {
            _mouseScale = MathHelper.Clamp(_mouseScale + (change * 0.1f), 0.2f, 4);
            Say($"Mouse speed {_mouseScale * 100:0}%");
        }
    }

    private void Enter(int depth, Player player)
    {
        _savedPlayer = player.Copy();
        _battle = new Battle(Random, depth, player.Copy());
        _torches = new Torches(_battle.Level);
        ShowLevel();
    }

    private void ShowLevel()
    {
        _mesh?.Dispose();
        _mesh = new LevelMesh(GraphicsDevice, _renderer, name => GetModel($"dungeon/{name}.glb"), _battle.Level, _torches);
        _views.Clear();
        _particles.Clear();
        _traces.Clear();
        Array.Clear(_isExplored);
        _exploredFrom = null;
        _pain = 0;
        // loads the models now, because a load during a fight would stop the game for a moment
        foreach (var kind in Enum.GetValues<MonsterKind>())
        {
            _ = new MonsterView(new Monster(kind, Vector2.Zero), GetModel);
        }

        foreach (var kind in Enum.GetValues<WeaponKind>())
        {
            GetModel(GetWeaponModel(kind));
        }

        Say(_battle.Depth == Battle.LastDepth ? "The Bone King keeps the last key" : "Find the key, then the door");
    }

    private void Say(string message)
    {
        (_message, _messageTime) = (message, MessageTime);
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

    private MonsterView GetView(Monster monster)
    {
        if (!_views.TryGetValue(monster, out var view))
        {
            view = new MonsterView(monster, GetModel);
            _views[monster] = view;
        }

        return view;
    }

    private void Show(BattleEvent item)
    {
        switch (item.Kind)
        {
            case BattleEventKind.Shot:
                _recoil = 1;
                break;
            case BattleEventKind.Impact:
                // starts a little under the eye, where the weapon is
                if (_recoil == 1 && _battle.Player.Weapon != WeaponKind.Staff)
                {
                    var player = _battle.Player;
                    var right = new Vector3(-player.Forward.Y, 0, player.Forward.X);
                    _traces.Add(new Trace(player.Eye + (right * 0.22f) - new Vector3(0, 0.2f, 0) + (player.Aim * 0.8f), item.Position, 1));
                }

                Burst(item.Position, 5, 2.5f, 0.1f, (_recoil == 1 ? s_boltColor : s_fireColor) * 0.5f);
                break;
            case BattleEventKind.MonsterHurt:
                Burst(item.Position, 4, 2.5f, 0.09f, new Color(120, 110, 90));
                break;
            case BattleEventKind.MonsterDeath:
                Burst(item.Position, 14, 3, 0.14f, new Color(120, 110, 90));
                break;
            case BattleEventKind.Explosion:
                Burst(item.Position, 26, 6, 0.55f, s_fireColor * 0.6f);
                break;
            case BattleEventKind.PlayerHurt:
                _pain = 1;
                break;
            case BattleEventKind.Pickup when _battle.Player.HasKey:
                Say("The door can be opened");
                break;
        }
    }

    private void Burst(Vector3 position, int count, float speed, float size, Color color)
    {
        for (var i = 0; i < count; i++)
        {
            var direction = new Vector3(Random.NextSingle() - 0.5f, Random.NextSingle() - 0.3f, Random.NextSingle() - 0.5f) * 2;
            _particles.Add(new Particle(position, direction * speed, 1, size * (0.6f + (Random.NextSingle() * 0.8f)), color));
        }
    }

    private void UpdateEffects(float elapsed)
    {
        for (var i = _particles.Count - 1; i >= 0; i--)
        {
            var particle = _particles[i];
            _particles[i] = particle with
            {
                Position = particle.Position + (particle.Velocity * elapsed),
                Velocity = particle.Velocity * MathF.Exp(-3 * elapsed),
                Life = particle.Life - (elapsed * 1.8f)
            };
            if (_particles[i].Life <= 0)
            {
                _particles.RemoveAt(i);
            }
        }

        for (var i = _traces.Count - 1; i >= 0; i--)
        {
            _traces[i] = _traces[i] with { Life = _traces[i].Life - (elapsed * 8) };
            if (_traces[i].Life <= 0)
            {
                _traces.RemoveAt(i);
            }
        }

        _pain = MathF.Max(0, _pain - (elapsed * 1.4f));
        _recoil *= MathF.Exp(-14 * elapsed);
        _walk += _battle.Player.Velocity.Length() * elapsed * 1.1f;
    }

    private void Explore()
    {
        var center = Level.GetTile(_battle.Player.Position);
        if (center == _exploredFrom)
        {
            return;
        }

        _exploredFrom = center;
        for (var x = -9; x <= 9; x++)
        {
            for (var y = -9; y <= 9; y++)
            {
                var tile = center + new Point(x, y);
                if (!_battle.Level.IsWall(tile) && _battle.Level.HasLineOfSight(_battle.Player.Position, Level.GetCenter(tile)))
                {
                    _isExplored[tile.X, tile.Y] = true;
                }
            }
        }
    }

    private void SetLight(Vector2 position)
    {
        var light = Torches.GetLight(ToWorld(position, 1.2f), Vector3.Up, _torches.FindAround(Level.GetTile(position)));
        // comes from the side of the player, so that a monster is never a dark shape
        var toMonster = position - _battle.Player.Position;
        _renderer.SetLight(
            light * 0.6f, light * 0.45f, Vector3.Normalize(new Vector3(toMonster.X, -MathF.Max(2, toMonster.Length()), toMonster.Y)));
    }

    private void DrawObjects(Matrix view, Matrix projection, BoundingFrustum frustum)
    {
        foreach (var obstacle in _battle.Level.Obstacles.Where(obstacle => IsSeen(obstacle.Position)))
        {
            SetLight(obstacle.Position);
            var model = GetModel($"dungeon/{obstacle.Model}.glb");
            _renderer.Draw(model, model.RestMatrices, Matrix.CreateTranslation(ToWorld(obstacle.Position, 0.03f)));
        }

        foreach (var barrel in _battle.Barrels.Where(barrel => IsSeen(barrel.Position)))
        {
            SetLight(barrel.Position);
            var model = GetModel("dungeon/barrel_large.glb");
            _renderer.Draw(
                model, model.RestMatrices, Matrix.CreateScale(0.65f) * Matrix.CreateTranslation(ToWorld(barrel.Position, 0.03f)));
        }

        foreach (var pickup in _battle.Pickups.Where(pickup => IsSeen(pickup.Position)))
        {
            var (name, scale, height) = pickup.Kind switch
            {
                PickupKind.Health => ("dungeon/bottle_A_green.glb", 0.8f, 0.15f),
                PickupKind.Ammo => ("dungeon/trunk_small_A.glb", 1.1f, 0.05f),
                PickupKind.Repeater => (GetWeaponModel(WeaponKind.Repeater), 0.6f, 0.8f),
                PickupKind.Staff => (GetWeaponModel(WeaponKind.Staff), 0.7f, 0.9f),
                _ => ("dungeon/key.glb", 1.4f, 1.1f)
            };
            SetLight(pickup.Position);
            var model = GetModel(name);
            var turn = Matrix.CreateScale(scale) * Matrix.CreateRotationY(_time * 1.5f);
            _renderer.Draw(model, model.RestMatrices, turn * Matrix.CreateTranslation(ToWorld(pickup.Position, height)));
        }

        DrawDoor(view, projection);

        bool IsSeen(Vector2 position)
        {
            return frustum.Intersects(new BoundingSphere(ToWorld(position, 1.5f), 2.5f));
        }
    }

    private void DrawDoor(Matrix view, Matrix projection)
    {
        var door = _battle.Level.Door;
        var model = GetModel("dungeon/wall_doorway.glb");
        var nodes = (Matrix[])model.RestMatrices.Clone();
        var leaf = model.FindNode("wall_doorway_door");
        nodes[leaf] = Matrix.CreateRotationY(_battle.DoorOpening * 1.7f) * nodes[leaf];
        var side = door.Side.ToVector2();
        SetLight(door.Position + side);
        _renderer.Draw(
            model, nodes, Matrix.CreateRotationY(MathF.Atan2(side.X, side.Y))
                * Matrix.CreateTranslation(ToWorld(door.Position - (side * 0.4f), 0)));

        // closes the way behind the door, because another room can be seen through it
        Shapes.Begin(view, projection);
        Shapes.Box(ToWorld(door.Position - (side * 1.9f), 1.6f), new Vector3(3.8f, 3.4f, 0.1f), Background, MathF.Atan2(side.X, side.Y));
        Shapes.End();
    }

    /// <summary>
    /// Draws what is transparent: shadows, then flames, shots and sparks.
    /// </summary>
    private void DrawEffects(Matrix view, Matrix projection)
    {
        var camera = Matrix.Invert(view);
        var (right, up) = (camera.Right, camera.Up);
        Shapes.BlendState = BlendState.AlphaBlend;
        Shapes.Begin(view, projection);
        foreach (var monster in _battle.Monsters.Where(monster => monster.State != MonsterState.Asleep))
        {
            Shapes.Disc(ToWorld(monster.Position, 0.09f), monster.Stats.Radius * 1.9f, Color.Black * 0.55f, Color.Transparent);
        }

        Shapes.End();
        Shapes.BlendState = BlendState.Additive;
        Shapes.Begin(view, projection);
        foreach (var torch in _torches.All.Where(torch => Vector3.Distance(torch.Flame, camera.Translation) < FogEnd * 0.8f))
        {
            // moves the flame slowly, because a fast flicker is tiring
            var size = 1 + (MathF.Sin((_time * 3) + torch.Tile.X) * 0.06f);
            var strength = 1 - (Vector3.Distance(torch.Flame, camera.Translation) / FogEnd);
            Glow(torch.Flame, 0.9f * size, new Color(110, 55, 16) * strength);
            Glow(torch.Flame, 0.22f * size, new Color(150, 95, 40) * strength);
        }

        foreach (var projectile in _battle.Projectiles)
        {
            var color = projectile.IsFromPlayer ? s_orbColor : s_fireColor;
            Glow(projectile.Position, 0.7f, color * 0.6f);
            Glow(projectile.Position, 0.28f, color);
        }

        foreach (var trace in _traces)
        {
            var side = Vector3.Normalize(Vector3.Cross(trace.To - trace.From, camera.Forward)) * 0.008f;
            Shapes.Quad(trace.From - side, trace.From + side, trace.To + side, trace.To - side, s_boltColor * (trace.Life * 0.7f));
        }

        foreach (var particle in _particles)
        {
            Glow(particle.Position, particle.Size * (1.6f - (particle.Life * 0.6f)), particle.Color * particle.Life);
        }

        Shapes.End();
        Shapes.BlendState = BlendState.Opaque;

        void Glow(Vector3 position, float size, Color color)
        {
            Shapes.Disc(position, right * size, up * size, color, Color.Transparent);
        }
    }

    private static string GetWeaponModel(WeaponKind kind)
    {
        return kind switch
        {
            WeaponKind.Blaster => "weapons/blaster.glb",
            WeaponKind.Repeater => "weapons/blaster-repeater.glb",
            _ => "skeletons/Skeleton_Staff.gltf"
        };
    }

    /// <summary>
    /// Draws the weapon in the hand, over everything else, so that it never goes into a wall.
    /// </summary>
    private void DrawWeapon(Matrix projection)
    {
        var player = _battle.Player;
        GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1, 0);
        _renderer.Begin(Matrix.Identity, projection);
        var light = Torches.GetLight(player.Eye, Vector3.Up, _torches.FindAround(Level.GetTile(player.Position)));
        _renderer.SetLight(light * 0.65f, light * 0.45f, new Vector3(-0.4f, -1, -0.5f));
        var sway = new Vector3(MathF.Sin(_walk) * 0.012f, -MathF.Abs(MathF.Cos(_walk)) * 0.012f, 0);
        var isStaff = player.Weapon == WeaponKind.Staff;
        var place = isStaff
            ? Matrix.CreateScale(0.42f) * Matrix.CreateRotationX(-0.75f + (_recoil * 0.25f))
                * Matrix.CreateTranslation(0.36f, -0.3f, -0.72f)
            : Matrix.CreateScale(0.3f) * Matrix.CreateRotationY(MathHelper.Pi) * Matrix.CreateRotationX(_recoil * 0.06f)
                * Matrix.CreateTranslation(0.3f, -0.4f, -0.72f + (_recoil * 0.05f));
        var model = GetModel(GetWeaponModel(player.Weapon));
        _renderer.Draw(model, model.RestMatrices, place * Matrix.CreateTranslation(sway));
    }

    private void DrawAim()
    {
        var (x, y) = (ScreenWidth / 2f, ScreenHeight / 2f);
        var color = new Color(190, 200, 190) * 0.7f;
        Hud.Rectangle(x - 1, y - 1, 2, 2, color);
        Hud.Rectangle(x - 11, y - 1, 6, 2, color);
        Hud.Rectangle(x + 5, y - 1, 6, 2, color);
        Hud.Rectangle(x - 1, y - 11, 2, 6, color);
        Hud.Rectangle(x - 1, y + 5, 2, 6, color);
    }

    /// <summary>
    /// Darkens the borders in red after a hit, because a flash of the whole screen is hard on the eyes.
    /// </summary>
    private void DrawPain()
    {
        const int steps = 10;
        for (var i = 0; i < steps && _pain > 0; i++)
        {
            var color = new Color(110, 0, 0) * (_pain * 0.055f);
            var size = (i + 1) * 9;
            Hud.Rectangle(0, 0, ScreenWidth, size, color);
            Hud.Rectangle(0, ScreenHeight - size, ScreenWidth, size, color);
            Hud.Rectangle(0, 0, size, ScreenHeight, color);
            Hud.Rectangle(ScreenWidth - size, 0, size, ScreenHeight, color);
        }
    }

    private void DrawKing()
    {
        if (_battle.King is { IsAlive: true, State: not MonsterState.Asleep } king)
        {
            Hud.CenteredText("Bone King", ScreenWidth / 2f, 20, Color.Silver, 3);
            Hud.Bar((ScreenWidth / 2f) - 200, 50, 400, 10, king.Health / king.Stats.Health, Color.Firebrick);
        }
    }

    /// <summary>
    /// Draws the explored part of the level around the player, with north up.
    /// </summary>
    private void DrawMap()
    {
        const int size = 7;
        var center = Level.GetTile(_battle.Player.Position);
        var origin = new Vector2(ScreenWidth - 24 - (((MapReach * 2) + 1) * size), 20);
        Hud.Rectangle(origin.X - 4, origin.Y - 4, (((MapReach * 2) + 1) * size) + 8, (((MapReach * 2) + 1) * size) + 8, Color.Black * 0.5f);
        for (var x = -MapReach; x <= MapReach; x++)
        {
            for (var y = -MapReach; y <= MapReach; y++)
            {
                var tile = center + new Point(x, y);
                if (Level.Contains(tile) && _isExplored[tile.X, tile.Y])
                {
                    Mark(tile, new Color(70, 74, 90));
                }
            }
        }

        var door = _battle.Level.Door;
        var threshold = door.First + door.Side;
        if (_isExplored[threshold.X, threshold.Y])
        {
            Mark(door.First, Color.Gold);
            Mark(door.Second, Color.Gold);
        }

        foreach (var pickup in _battle.Pickups)
        {
            var tile = Level.GetTile(pickup.Position);
            if (_isExplored[tile.X, tile.Y])
            {
                Mark(tile, pickup.Kind switch
                {
                    PickupKind.Key => Color.Gold,
                    PickupKind.Health => Color.SeaGreen,
                    _ => Color.SteelBlue
                });
            }
        }

        Mark(center, Color.White);
        Mark(center + new Point((int)MathF.Round(_battle.Player.Forward.X), (int)MathF.Round(_battle.Player.Forward.Y)), Color.Gray);

        void Mark(Point tile, Color color)
        {
            var (x, y) = (tile.X - center.X + MapReach, tile.Y - center.Y + MapReach);
            if (x is >= 0 and <= MapReach * 2 && y is >= 0 and <= MapReach * 2)
            {
                Hud.Rectangle(origin.X + (x * size), origin.Y + (y * size), size - 1, size - 1, color);
            }
        }
    }

    private readonly record struct Particle(Vector3 Position, Vector3 Velocity, float Life, float Size, Color Color);

    private readonly record struct Trace(Vector3 From, Vector3 To, float Life);
}
