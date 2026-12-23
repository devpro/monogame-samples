using Microsoft.Xna.Framework;

namespace DungeonShooter.UnitTests;

/// <summary>
/// Plays like a careful beginner: shoots what it sees while it steps aside, then walks to the next goal.
/// </summary>
public sealed class Bot(Battle battle)
{
    private float _time;
    private float _blockedTime;
    private float _patience;
    private float _progressTime;
    private Vector2 _progress;

    public Orders Play(float elapsed)
    {
        _time += elapsed;
        var player = battle.Player;
        var enemy = battle.Monsters
            .Where(monster => monster.State is not (MonsterState.Dead or MonsterState.Asleep)
                && battle.Level.HasLineOfSight(player.Position, monster.Position))
            .MinBy(monster => Vector2.Distance(monster.Position, player.Position));
        if (enemy is not null)
        {
            var target = new Vector3(enemy.Position.X, enemy.Stats.Height * 0.6f, enemy.Position.Y) - player.Eye;
            var distance = Vector2.Distance(enemy.Position, player.Position);
            var isAimed = TurnTo(target, elapsed, out var turn);
            var side = MathF.Sin(_time * 2.5f) > 0 ? 1 : -1;
            var weapon = distance > 8 && player.Has(WeaponKind.Staff) && enemy.Stats.Health > 100 ? WeaponKind.Staff : WeaponKind.Repeater;
            return new Orders(new Vector2(side, distance < 8 ? -1 : 0), turn, isAimed, player.Ammo == 0 ? null : weapon);
        }

        var barrel = battle.Barrels.FirstOrDefault(barrel => Vector2.Distance(barrel.Position, player.Position) is > 5 and < 16
            && battle.Level.HasLineOfSight(player.Position, barrel.Position));
        if (barrel is not null && _time > _patience)
        {
            var isAimed = TurnTo(new Vector3(barrel.Position.X, 0.7f, barrel.Position.Y) - player.Eye, elapsed, out var turn);
            // gives up after a moment, because a crate may hide the barrel
            _patience = _time > _patience + 3 ? _time + 6 : _patience;
            return new Orders(default, turn, isAimed, WeaponKind.Blaster);
        }

        var goal = FindGoal();
        var tile = Level.GetTile(player.Position);
        var distances = battle.Level.MeasureDistances(Level.GetTile(goal));
        var next = Level.Sides.Select(step => tile + step)
            .Where(step => battle.Level.IsFree(step) && distances[step.X, step.Y] >= 0)
            .OrderBy(step => distances[step.X, step.Y]).FirstOrDefault(tile);
        var way = (distances[tile.X, tile.Y] <= 1 ? goal : Level.GetCenter(next)) - player.Position;
        TurnTo(new Vector3(way.X, 0, way.Y), elapsed, out var walkTurn);
        if (Vector2.Distance(player.Position, _progress) > 1.5f)
        {
            (_progress, _progressTime) = (player.Position, _time);
        }

        // steps back for a second when it is caught between two obstacles
        if (_time - _progressTime > 2)
        {
            _progressTime = _time - _progressTime > 3 ? _time : _progressTime;
            return new Orders(new Vector2(MathF.Sin(_time * 0.8f), -1), default, false);
        }

        // steps around the barrels, because the distances ignore them
        _blockedTime = battle.Barrels.Any(barrel => Vector2.Distance(barrel.Position, player.Position) < 1.2f)
            ? 0.4f : _blockedTime - elapsed;
        return new Orders(new Vector2(_blockedTime > 0 ? MathF.Sin(_time * 0.8f) > 0 ? 1 : -1 : 0, 0.7f), walkTurn, false);
    }

    private Vector2 FindGoal()
    {
        var player = battle.Player;
        var health = battle.Pickups.Where(pickup => pickup.Kind == PickupKind.Health && player.Health < 60)
            .MinBy(pickup => Vector2.Distance(pickup.Position, player.Position));
        var goal = health
            ?? battle.Pickups.FirstOrDefault(pickup => pickup.Kind is PickupKind.Repeater or PickupKind.Staff)
            ?? battle.Pickups.FirstOrDefault(pickup => pickup.Kind == PickupKind.Key);
        return goal?.Position
            ?? (player.HasKey ? battle.Level.Door.Position + (battle.Level.Door.Side.ToVector2() * 0.6f) : battle.King!.Position);
    }

    private bool TurnTo(Vector3 direction, float elapsed, out Vector2 turn)
    {
        var player = battle.Player;
        var yaw = MathHelper.WrapAngle(Battle.GetHeading(new Vector2(direction.X, direction.Z)) - player.Yaw);
        var pitch = MathF.Atan2(direction.Y, new Vector2(direction.X, direction.Z).Length()) - player.Pitch;
        // turns at the speed of a hand, about half a turn per second
        var limit = 3.5f * elapsed;
        turn = new Vector2(MathHelper.Clamp(yaw, -limit, limit), MathHelper.Clamp(pitch, -limit, limit));
        return MathF.Abs(yaw) < 0.08f;
    }
}
