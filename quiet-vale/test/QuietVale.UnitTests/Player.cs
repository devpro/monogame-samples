using Microsoft.Xna.Framework;

namespace QuietVale.UnitTests;

/// <summary>
/// Plays the tale from the start to the end, with the orders that a person can give.
/// </summary>
internal sealed class Player(Tale tale, Random random, float skill)
{
    public const float Elapsed = 1 / 60f;

    private const float Cell = 1.5f;

    private static readonly Point[] s_sides = [new(1, 0), new(-1, 0), new(0, 1), new(0, -1), new(1, 1), new(-1, 1), new(1, -1), new(-1, -1)];

    private readonly List<Vector2> _way = [];
    private Vector2 _target;
    private float _plan;
    private int _stepsSinceProgress;
    private Vector2 _lastPlace;
    private Vector2 _aside;
    private int _stepsAside;

    public int Falls { get; private set; }

    public int Wounds { get; private set; }

    public float BossTime { get; private set; }

    public int BossWounds { get; private set; }

    public bool Play(float minutes, IReadOnlyList<string>? detours = null, Chapter last = Chapter.TheEnd)
    {
        var wishes = new Queue<string>(detours ?? []);
        for (var i = 0; i < minutes * 3600 && tale.Chapter != last; i++)
        {
            foreach (var item in tale.TakeEvents())
            {
                Falls += item.Kind == TaleEventKind.Fall ? 1 : 0;
                var wound = item.Kind == TaleEventKind.Hit && item.Actor == tale.Hero ? item.Amount : 0;
                Wounds += wound;
                BossWounds += tale.Boss is { IsAngry: true } ? wound : 0;
            }

            if (tale.Boss is { IsAngry: true })
            {
                BossTime += Elapsed;
            }

            if (tale.Talk is not null)
            {
                tale.Continue();
                continue;
            }

            if (tale.Bell is { } bell)
            {
                if (tale.IsBellPlaying)
                {
                    tale.Step(new Orders(), Elapsed);
                }
                else
                {
                    Go(Landmarks.Get($"{bell.Name} {Tunes.Get(bell.Name)[tale.FoundNotes]}").Position, true);
                }

                continue;
            }

            if (tale.Chapter is Chapter.TheQuiet || (tale.Chapter == Chapter.TheLamps && !tale.Has(Tale.KnowsHild))
                || (tale.Chapter == Chapter.TheDeep && !tale.Has(Tale.KnowsTolla))
                || (tale.Chapter == Chapter.TheRain && (!tale.Has(Tale.KnowsMorwen) || tale.Carried is not null))
                || (tale.Chapter == Chapter.TheNoon && !tale.Has(Tale.KnowsAmma)) || wishes.Count == 0)
            {
                // knows the owner of a voice by its color
                Go(tale.Carried is { } voice ? Landmarks.Get(voice.Owner).Position : tale.GetGoal().Targets[0], true);
                continue;
            }

            var mark = Landmarks.Get(wishes.Peek());
            if (tale.IsFighting)
            {
                Go(mark.Position, mark.Kind != LandmarkKind.Echo);
            }
            else if (!tale.IsThere(mark))
            {
                wishes.Dequeue();
            }
            else
            {
                var isUsed = Vector2.Distance(tale.Hero.Position, mark.Position) < mark.Reach;
                Go(mark.Position, mark.Kind != LandmarkKind.Echo);
                if (isUsed && mark.Kind is LandmarkKind.Person or LandmarkKind.Shrine)
                {
                    wishes.Dequeue();
                }
            }
        }

        return tale.Chapter == last;
    }

    public void Go(Vector2 target, bool isUsing)
    {
        _plan -= Elapsed;
        var hero = tale.Hero;
        // leaves the Listener alone while its reflections stand, as the goal says
        var foe = tale.Foes.Where(foe => foe.IsAlive && foe.IsAngry && !(foe.IsBoss && tale.IsSplit)).MinBy(foe => Vector2.Distance(foe.Position, hero.Position));
        if (foe is not null && Vector2.Distance(foe.Position, hero.Position) < 16)
        {
            Fight(foe);
            return;
        }

        if (hero.Health < hero.MaxHealth * 0.55f && tale.FindStone(StoneKind.Dawn) is not null && tale.GetObstacle(Command.Dawn) is null)
        {
            tale.Step(new Orders(Command: Command.Dawn), Elapsed);
            return;
        }

        var isNear = Vector2.Distance(hero.Position, target) < (isUsing ? 2.4f : 0.5f);
        tale.Step(new Orders(isNear ? Vector2.Zero : FindWay(target), IsUsing: isUsing && isNear), Elapsed);
    }

    /// <summary>
    /// Finds the shortest way over the open ground, or nothing.
    /// </summary>
    public static List<Vector2>? FindPath(Land valley, Vector2 from, Vector2 to, bool isGateOpen)
    {
        var start = ToCell(from);
        var end = ToCell(to);
        var before = new Dictionary<Point, Point> { [start] = start };
        var open = new Queue<Point>([start]);
        while (open.TryDequeue(out var cell))
        {
            if (Math.Abs(cell.X - end.X) <= 1 && Math.Abs(cell.Y - end.Y) <= 1)
            {
                var way = new List<Vector2>();
                for (var step = cell; step != start; step = before[step])
                {
                    way.Add(ToPlace(step));
                }

                way.Reverse();
                return way;
            }

            foreach (var side in s_sides)
            {
                var next = cell + side;
                if (!before.ContainsKey(next) && valley.IsFree(ToPlace(next), 0.5f, isGateOpen))
                {
                    before[next] = cell;
                    open.Enqueue(next);
                }
            }
        }

        return null;
    }

    private static Point ToCell(Vector2 place)
    {
        return new Point((int)MathF.Round(place.X / Cell), (int)MathF.Round(place.Y / Cell));
    }

    private static Vector2 ToPlace(Point cell)
    {
        return new Vector2(cell.X, cell.Y) * Cell;
    }

    private Vector2 FindWay(Vector2 target)
    {
        var hero = tale.Hero.Position;
        _stepsSinceProgress = Vector2.Distance(hero, _lastPlace) > 1 ? 0 : _stepsSinceProgress + 1;
        _lastPlace = _stepsSinceProgress == 0 ? hero : _lastPlace;
        if (_stepsSinceProgress > 60)
        {
            // steps aside, as a person does when the corner of a rock is in the way
            var angle = random.NextSingle() * MathHelper.TwoPi;
            _aside = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            _stepsAside = 25;
        }

        if (_target != target || _plan <= 0 || _stepsSinceProgress > 60)
        {
            _target = target;
            _plan = 4;
            _stepsSinceProgress = 0;
            _way.Clear();
            _way.AddRange(FindPath(tale.Land, hero, target, tale.IsGateOpen) ?? [target]);
        }

        if (_stepsAside-- > 0)
        {
            return _aside;
        }

        while (_way.Count > 1 && Vector2.Distance(hero, _way[0]) < 1)
        {
            _way.RemoveAt(0);
        }

        var way = (_way.Count > 0 ? _way[0] : target) - hero;
        return way.LengthSquared() > 0.01f ? Vector2.Normalize(way) : Vector2.Zero;
    }

    private void Fight(Fighter foe)
    {
        var hero = tale.Hero;
        if (tale.IsDark)
        {
            // runs to the lamps first, as the goal says
            var lamp = tale.GetGoal().Targets.MinBy(target => Vector2.Distance(target, hero.Position));
            tale.Step(new Orders(FindWay(lamp), IsUsing: true, IsDashing: random.Next(60) == 0), Elapsed);
            return;
        }

        var threat = tale.Foes.FirstOrDefault(other => other.IsAlive && other.State == FighterState.Prepare && other.Attack is FoeMove.Strike or FoeMove.Sweep or FoeMove.Waltz
            && Vector2.Distance(other.Position, hero.Position) < other.Style.Reach + 1.4f && other.StateDuration - other.StateTime < 0.3f);
        // reacts to a part of the blows only, like a person
        var isReady = threat is not null && Valley.Noise(new Vector2(threat.StateDuration * 977, tale.Experience + (hero.Health * 3.3f))) < skill;
        Command? command = hero.Health < hero.MaxHealth * 0.4f && tale.GetObstacle(Command.Dawn) is null ? Command.Dawn
            : hero.Health < hero.MaxHealth * 0.4f && tale.GetObstacle(Command.Potion) is null ? Command.Potion
            : tale.GetObstacle(Command.Crescendo) is null ? Command.Crescendo
            : tale.GetObstacle(Command.Shield) is null && hero.Health < hero.MaxHealth * 0.7f ? Command.Shield
            : tale.Breath > 80 && tale.GetObstacle(Command.Ember) is null ? Command.Ember : null;
        var way = foe.Position - hero.Position;
        var isNear = way.Length() < 2.6f;
        var move = way.LengthSquared() > 0.01f ? Vector2.Normalize(way) : Vector2.Zero;
        // walks around what stands between the two
        move = isNear || way.Length() < 5 ? move : FindWay(foe.Position);
        tale.Step(new Orders(
            isReady ? new Vector2(-move.Y, move.X) : move, !isReady && isNear, isReady && threat!.Attack == FoeMove.Strike && random.Next(2) == 0, isReady,
            Command: command is not null && random.Next(20) == 0 ? command : null), Elapsed);
    }
}
