using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SampleKit;

namespace SpaceShooter;

public sealed class SpaceShooterGame : SampleGame
{
    private const int StarCount = 350;

    private readonly Vector3[] _stars;
    private readonly List<Particle> _particles = [];
    private Battle _battle;
    private int _bestScore;
    private float _time;

    public SpaceShooterGame(SampleOptions options)
        : base("Space shooter", options)
    {
        Input.Map(Buttons.A, Keys.Space);
        Input.Map(Buttons.RightTrigger, Keys.Space);
        Background = new Color(4, 5, 16);
        _battle = new Battle(Random);
        _stars = [.. Enumerable.Range(0, StarCount).Select(_ => CreateStar(-200 + (Random.NextSingle() * 210)))];
    }

    protected override void Step(float elapsed)
    {
        _time += elapsed;
        if (_battle.IsOver && Input.IsPressed(Keys.Enter))
        {
            _battle = new Battle(Random);
        }

        var move = new Vector2(
            (Input.IsDown(Keys.Right, Keys.D) ? 1 : 0) - (Input.IsDown(Keys.Left, Keys.A) ? 1 : 0),
            (Input.IsDown(Keys.Up, Keys.W) ? 1 : 0) - (Input.IsDown(Keys.Down, Keys.S) ? 1 : 0));
        _battle.Update(move + Input.Stick, Input.IsDown(Keys.Space), elapsed);
        _bestScore = Math.Max(_bestScore, _battle.Score);

        foreach (var explosion in _battle.TakeExplosions())
        {
            Explode(explosion);
        }

        for (var i = _particles.Count - 1; i >= 0; i--)
        {
            var particle = _particles[i];
            _particles[i] = particle with { Position = particle.Position + (particle.Velocity * elapsed), Life = particle.Life - elapsed };
            if (_particles[i].Life <= 0)
            {
                _particles.RemoveAt(i);
            }
        }

        for (var i = 0; i < _stars.Length; i++)
        {
            _stars[i].Z += 60 * elapsed;
            if (_stars[i].Z > 10)
            {
                _stars[i] = CreateStar(-200);
            }
        }
    }

    protected override void DrawWorld()
    {
        // follows the ship by half, so that the ship moves on the screen too
        var focus = _battle.Ship * 0.5f;
        var view = Matrix.CreateLookAt(focus + new Vector3(0, 2.5f, 13), focus + new Vector3(0, 0.5f, -20), Vector3.Up);
        Shapes.Begin(view, CreateProjection(60, 0.5f, 260), Background, 70, 190);
        foreach (var star in _stars)
        {
            Shapes.Box(star, new Vector3(0.1f, 0.1f, 1.6f), Color.White);
        }

        foreach (var enemy in _battle.Enemies)
        {
            DrawEnemy(enemy);
        }

        foreach (var shot in _battle.Shots)
        {
            Shapes.Box(shot.Position, new Vector3(0.14f, 0.14f, 2.2f), Color.Cyan);
        }

        foreach (var shot in _battle.EnemyShots)
        {
            Shapes.Box(shot.Position, new Vector3(0.45f, 0.45f, 0.9f), Color.OrangeRed);
        }

        foreach (var bonus in _battle.Bonuses)
        {
            var color = bonus.Kind == BonusKind.Repair ? Color.LimeGreen : Color.Gold;
            Shapes.Box(bonus.Position, new Vector3(1.1f, 0.35f, 0.35f), color, _time * 3);
            Shapes.Box(bonus.Position, new Vector3(0.35f, 1.1f, 0.35f), color, _time * 3);
        }

        foreach (var particle in _particles)
        {
            Shapes.Box(particle.Position, new Vector3(0.45f * particle.Life), particle.Color, particle.Life * 8);
        }

        // blinks while the ship is protected
        if (!_battle.IsOver && (_battle.Protection <= 0 || (int)(_time * 14) % 2 == 0))
        {
            DrawShip();
        }

        Shapes.End();
    }

    protected override void DrawHud()
    {
        Hud.Text($"Score {_battle.Score}", 20, 20, Color.White, 3);
        Hud.Text($"Best {_bestScore}", 20, 52, Color.Gray);
        Hud.Text($"Wave {_battle.Wave}", ScreenWidth - 140, 20, Color.White, 3);
        for (var i = 0; i < Battle.MaxShield; i++)
        {
            Hud.Rectangle(20 + (i * 34), 80, 28, 12, i < _battle.Shield ? Color.LimeGreen : Color.DarkSlateGray);
        }

        for (var i = 0; i < Battle.MaxWeapon; i++)
        {
            Hud.Rectangle(20 + (i * 34), 98, 28, 6, i < _battle.Weapon ? Color.Gold : Color.DarkSlateGray);
        }

        Hud.Text(Input.HasGamePad
            ? "Left stick: move   A: fire   Green: repair   Gold: weapon   Back: quit"
            : "Arrows: move   Space: fire   Green: repair   Gold: weapon   Esc: quit", 20, ScreenHeight - 28, Color.SlateGray);
        if (_battle.IsOver)
        {
            Hud.Banner("The ship is lost", $"Score {_battle.Score}, wave {_battle.Wave}. Press {StartName} to try again", Color.OrangeRed);
        }
    }

    private Vector3 CreateStar(float z)
    {
        // keeps the path of the ship free
        var angle = Random.NextSingle() * MathHelper.TwoPi;
        var distance = 16 + (Random.NextSingle() * 60);
        return new Vector3(MathF.Cos(angle) * distance, MathF.Sin(angle) * distance, z);
    }

    private void Explode(Explosion explosion)
    {
        for (var i = 0; i < (explosion.IsLarge ? 28 : 6); i++)
        {
            var direction = new Vector3(Random.NextSingle() - 0.5f, Random.NextSingle() - 0.5f, Random.NextSingle() - 0.5f);
            var color = Color.Lerp(Color.Yellow, Color.OrangeRed, Random.NextSingle());
            var speed = explosion.IsLarge ? 24 : 12;
            _particles.Add(new Particle(explosion.Position, direction * speed, 0.4f + (Random.NextSingle() * 0.6f), color));
        }
    }

    private void DrawShip()
    {
        var velocity = _battle.ShipVelocity;
        var world = Matrix.CreateRotationX(velocity.Y * 0.025f) * Matrix.CreateRotationZ(-velocity.X * 0.04f)
            * Matrix.CreateTranslation(_battle.Ship);
        DrawPart(world, new Vector3(0, 0, 0), new Vector3(0.6f, 0.45f, 2.2f), Color.LightSteelBlue);
        DrawPart(world, new Vector3(0, 0, -1.4f), new Vector3(0.35f, 0.3f, 0.8f), Color.White);
        DrawPart(world, new Vector3(0, 0.3f, -0.2f), new Vector3(0.35f, 0.25f, 0.8f), Color.DeepSkyBlue);
        DrawPart(world, new Vector3(0, -0.05f, 0.4f), new Vector3(3.2f, 0.1f, 0.9f), Color.SteelBlue);
        foreach (var side in (float[])[-1, 1])
        {
            DrawPart(world, new Vector3(side * 1.6f, 0.1f, 0.4f), new Vector3(0.12f, 0.5f, 1.3f), Color.Crimson);
            var flame = 0.5f + (MathF.Sin((_time * 40) + side) * 0.2f);
            DrawPart(world, new Vector3(side * 0.45f, 0, 1.1f + (flame / 2)), new Vector3(0.25f, 0.25f, flame), Color.Orange);
        }
    }

    private void DrawEnemy(Enemy enemy)
    {
        var place = Matrix.CreateTranslation(enemy.Position);
        switch (enemy.Kind)
        {
            case EnemyKind.Asteroid:
                var spin = Matrix.CreateFromYawPitchRoll(enemy.Age + enemy.Phase, enemy.Age * 0.7f, enemy.Phase) * place;
                DrawPart(spin, Vector3.Zero, new Vector3(2.2f, 1.8f, 2), new Color(170, 150, 130));
                DrawPart(spin, new Vector3(0.3f, 0.2f, 0.2f), new Vector3(1.6f, 2.3f, 1.5f), new Color(150, 132, 114));
                break;
            case EnemyKind.Drone:
                var roll = Matrix.CreateRotationZ(enemy.Age * 3) * place;
                DrawPart(roll, Vector3.Zero, new Vector3(0.9f, 0.9f, 0.9f), Color.MediumPurple);
                DrawPart(roll, Vector3.Zero, new Vector3(2.4f, 0.2f, 0.4f), Color.Plum);
                DrawPart(roll, Vector3.Zero, new Vector3(0.2f, 2.4f, 0.4f), Color.Plum);
                break;
            case EnemyKind.Fighter:
                DrawPart(place, Vector3.Zero, new Vector3(0.7f, 0.6f, 2), Color.Firebrick);
                DrawPart(place, new Vector3(0, 0, -0.4f), new Vector3(2.8f, 0.12f, 0.8f), Color.IndianRed);
                DrawPart(place, new Vector3(0, 0.3f, 0.4f), new Vector3(0.3f, 0.3f, 0.6f), Color.Yellow);
                break;
        }
    }

    private void DrawPart(Matrix world, Vector3 offset, Vector3 size, Color color)
    {
        Shapes.Box(Matrix.CreateTranslation(offset) * world, size, color);
    }

    private readonly record struct Particle(Vector3 Position, Vector3 Velocity, float Life, Color Color);
}
