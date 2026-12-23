using Microsoft.Xna.Framework;

namespace SpaceShooter;

/// <summary>
/// Holds the rules: the ship stays at Z = 0 and flies toward -Z, from where the enemies come.
/// </summary>
public sealed class Battle(Random random)
{
    public const int MaxShield = 5;
    public const int MaxWeapon = 3;
    public const float SpawnDistance = -130;
    public const float HalfWidth = 9;
    public const float HalfHeight = 5;

    private const float ShipSpeed = 15;
    private const float ShipRadius = 0.8f;
    private const float ShotSpeed = 90;
    private const float EnemyShotSpeed = 34;
    private const float ReloadTime = 0.16f;
    private const float ProtectionTime = 1.2f;
    private const float LostDistance = 8;

    private readonly List<Enemy> _enemies = [];
    private readonly List<Shot> _shots = [];
    private readonly List<Shot> _enemyShots = [];
    private readonly List<Bonus> _bonuses = [];
    private readonly List<Explosion> _explosions = [];
    private float _reload;
    private float _spawnDelay = 1;
    private int _toSpawn;

    public Vector3 Ship { get; private set; }

    public Vector2 ShipVelocity { get; private set; }

    public int Shield { get; private set; } = MaxShield;

    public int Weapon { get; private set; } = 1;

    public int Score { get; private set; }

    public int Wave { get; private set; }

    public float Protection { get; private set; }

    public bool IsOver => Shield <= 0;

    public IReadOnlyList<Enemy> Enemies => _enemies;

    public IReadOnlyList<Shot> Shots => _shots;

    public IReadOnlyList<Shot> EnemyShots => _enemyShots;

    public IReadOnlyList<Bonus> Bonuses => _bonuses;

    public void Place(Enemy enemy)
    {
        _enemies.Add(enemy);
    }

    public void Place(Bonus bonus)
    {
        _bonuses.Add(bonus);
    }

    /// <summary>
    /// Gives the explosions since the last call, for the display.
    /// </summary>
    public IReadOnlyList<Explosion> TakeExplosions()
    {
        Explosion[] explosions = [.. _explosions];
        _explosions.Clear();
        return explosions;
    }

    public void Update(Vector2 move, bool isFiring, float elapsed)
    {
        if (!IsOver)
        {
            MoveShip(move, elapsed);
            Fire(isFiring, elapsed);
        }

        Spawn(elapsed);
        MoveEnemies(elapsed);
        MoveShots(_shots, elapsed);
        MoveShots(_enemyShots, elapsed);
        foreach (var bonus in _bonuses)
        {
            bonus.Position += new Vector3(0, 0, 22 * elapsed);
        }

        HitEnemies();
        if (!IsOver)
        {
            HitShip();
            TakeBonuses();
        }

        _shots.RemoveAll(shot => shot.IsSpent || shot.Position.Z < SpawnDistance);
        _enemyShots.RemoveAll(shot => shot.IsSpent || shot.Position.Z > LostDistance);
        _enemies.RemoveAll(enemy => enemy.Health <= 0 || enemy.Position.Z > LostDistance);
        _bonuses.RemoveAll(bonus => bonus.Position.Z > LostDistance);
    }

    private static bool AreClose(Vector3 a, Vector3 b, float distance)
    {
        return Vector3.DistanceSquared(a, b) < distance * distance;
    }

    private static void MoveShots(List<Shot> shots, float elapsed)
    {
        foreach (var shot in shots)
        {
            shot.Position += shot.Velocity * elapsed;
        }
    }

    private void MoveShip(Vector2 move, float elapsed)
    {
        if (move.LengthSquared() > 1)
        {
            move.Normalize();
        }

        ShipVelocity = Vector2.Lerp(ShipVelocity, move * ShipSpeed, 1 - MathF.Exp(-9 * elapsed));
        var limit = new Vector3(HalfWidth, HalfHeight, 0);
        Ship = Vector3.Clamp(Ship + new Vector3(ShipVelocity * elapsed, 0), -limit, limit);
        Protection = MathF.Max(0, Protection - elapsed);
    }

    private void Fire(bool isFiring, float elapsed)
    {
        _reload -= elapsed;
        if (!isFiring || _reload > 0)
        {
            return;
        }

        _reload = ReloadTime;
        for (var i = 0; i < Weapon; i++)
        {
            var side = i - ((Weapon - 1) / 2f);
            _shots.Add(new Shot(Ship + new Vector3(side * 0.9f, 0, -1.5f), new Vector3(side * 5, 0, -ShotSpeed)));
        }
    }

    private void Spawn(float elapsed)
    {
        if (_toSpawn == 0)
        {
            if (_enemies.Count > 0)
            {
                return;
            }

            Wave++;
            _toSpawn = 6 + (Wave * 3);
            _spawnDelay = 1.5f;
        }

        _spawnDelay -= elapsed;
        if (_spawnDelay > 0)
        {
            return;
        }

        _toSpawn--;
        _spawnDelay = MathF.Max(0.25f, 1.1f - (Wave * 0.1f));
        var roll = random.Next(10);
        var kind = roll < 3 ? EnemyKind.Asteroid : roll < 9 - Math.Min(Wave, 4) ? EnemyKind.Drone : EnemyKind.Fighter;
        var position = new Vector3(
            ((random.NextSingle() * 2) - 1) * HalfWidth, ((random.NextSingle() * 2) - 1) * HalfHeight, SpawnDistance);
        _enemies.Add(new Enemy(kind, position, random.NextSingle() * MathHelper.TwoPi));
    }

    private void MoveEnemies(float elapsed)
    {
        foreach (var enemy in _enemies)
        {
            enemy.Age += elapsed;
            var speed = (enemy.Kind == EnemyKind.Asteroid ? 26 : 32) + MathF.Min(Wave * 2, 20);
            enemy.Anchor += new Vector3(0, 0, speed * elapsed);
            var swing = enemy.Kind switch
            {
                EnemyKind.Drone => new Vector3(MathF.Sin((enemy.Age * 2.5f) + enemy.Phase) * 3, 0, 0),
                EnemyKind.Fighter => new Vector3(
                    MathF.Sin((enemy.Age * 1.5f) + enemy.Phase) * 2, MathF.Cos((enemy.Age * 2) + enemy.Phase) * 2, 0),
                _ => Vector3.Zero
            };
            enemy.Position = enemy.Anchor + swing;

            enemy.Reload -= elapsed;
            // stops firing at close range, where the player has no time to react
            if (enemy.Kind == EnemyKind.Fighter && enemy.Reload <= 0 && enemy.Position.Z < -35 && !IsOver)
            {
                enemy.Reload = 1.6f;
                var direction = Vector3.Normalize(Ship - enemy.Position);
                _enemyShots.Add(new Shot(enemy.Position, direction * (EnemyShotSpeed + speed)));
            }
        }
    }

    private void HitEnemies()
    {
        foreach (var shot in _shots)
        {
            // gives a margin to the shots, because the player aims without a sense of depth
            var enemy = _enemies.Find(enemy => enemy.Health > 0 && AreClose(shot.Position, enemy.Position, enemy.Radius + 0.4f));
            if (enemy is null)
            {
                continue;
            }

            shot.IsSpent = true;
            enemy.Health--;
            _explosions.Add(new Explosion(enemy.Health > 0 ? shot.Position : enemy.Position, enemy.Health <= 0));
            if (enemy.Health <= 0)
            {
                Score += enemy.Score;
                Drop(enemy.Position);
            }
        }
    }

    private void Drop(Vector3 position)
    {
        if (random.Next(100) < 12)
        {
            _bonuses.Add(new Bonus(random.Next(2) == 0 ? BonusKind.Repair : BonusKind.Weapon, position));
        }
    }

    private void HitShip()
    {
        foreach (var shot in _enemyShots.Where(shot => AreClose(shot.Position, Ship, ShipRadius + 0.3f)))
        {
            shot.IsSpent = true;
            Damage();
        }

        foreach (var enemy in _enemies.Where(enemy => enemy.Health > 0 && AreClose(enemy.Position, Ship, ShipRadius + enemy.Radius)))
        {
            enemy.Health = 0;
            _explosions.Add(new Explosion(enemy.Position, true));
            Damage();
        }
    }

    private void Damage()
    {
        if (Protection > 0 || IsOver)
        {
            return;
        }

        Shield--;
        Weapon = Math.Max(1, Weapon - 1);
        Protection = ProtectionTime;
        _explosions.Add(new Explosion(Ship, IsOver));
    }

    private void TakeBonuses()
    {
        foreach (var bonus in _bonuses.Where(bonus => AreClose(bonus.Position, Ship, 2)).ToList())
        {
            _bonuses.Remove(bonus);
            Score += 100;
            if (bonus.Kind == BonusKind.Repair)
            {
                Shield = Math.Min(MaxShield, Shield + 1);
            }
            else
            {
                Weapon = Math.Min(MaxWeapon, Weapon + 1);
            }
        }
    }
}
