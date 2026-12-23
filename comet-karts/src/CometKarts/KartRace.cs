using Microsoft.Xna.Framework;

namespace CometKarts;

public sealed class Racer(Kart kart, float skill, float lane)
{
    public Kart Kart { get; } = kart;

    /// <summary>
    /// Gets the part of the corner speed that an automatic driver dares to use.
    /// </summary>
    public float Skill { get; } = skill;

    /// <summary>
    /// Gets the side of the road that an automatic driver prefers, so that the karts do not follow one path.
    /// </summary>
    public float Lane { get; } = lane;

    public LapCounter Counter { get; } = new();

    public Item? Item { get; internal set; }

    public float LapTime { get; internal set; }

    public float? BestLap { get; internal set; }

    public float? FinishTime { get; internal set; }

    internal float ItemDelay { get; set; }
}

public enum RaceEventKind
{
    Box,
    Launch,
    Drop,
    Boost,
    Shield,
    Slow,
    Hit,
    Blocked,
    Lap
}

public readonly record struct RaceEvent(RaceEventKind Kind, Racer Racer);

/// <summary>
/// Holds the rules: the first racer is the player, and the others drive by themselves.
/// </summary>
public sealed class KartRace
{
    public const int Laps = 3;
    public const float KartRadius = 1.25f;

    /// <summary>
    /// Is how far a kart can go from the center of the road. The scenery starts behind it.
    /// </summary>
    public const float Border = Track.HalfWidth + 7;

    private const float BoxDelay = 4;
    private const float PadBoost = 0.9f;
    private const float PadRadius = 2.2f;

    // changes the speed of the others when they are this part of a lap ahead or behind, so that the race stays open
    private const float WideGap = 0.22f;
    private const float PaceRange = 0.07f;

    private readonly Random _random;
    private readonly RacingLine _line;
    private readonly List<ItemBox> _boxes = [];
    private readonly List<(Vector2 Position, float Heading)> _pads = [];
    private readonly List<Comet> _comets = [];
    private readonly List<Jelly> _jellies = [];
    private readonly List<RaceEvent> _events = [];
    private float _throttleTime;

    public KartRace(Random random, World world, int driver = 0)
    {
        _random = random;
        Track = new Track(world);
        _line = new RacingLine(Track);
        var player = Driver.All[driver];
        Driver[] drivers = [player, .. Driver.All.Where(other => other != player).OrderBy(_ => random.Next())];
        float[] skills = [1, 1.06f, 1.03f, 1, 0.97f, 0.94f];
        Racers = [.. drivers.Select((entry, i) => CreateRacer(entry, i, skills[i]))];
        PlaceBoxes();
    }

    public Track Track { get; }

    public IReadOnlyList<Racer> Racers { get; }

    public Racer Player => Racers[0];

    public IReadOnlyList<ItemBox> Boxes => _boxes;

    public IReadOnlyList<(Vector2 Position, float Heading)> Pads => _pads;

    public IReadOnlyList<Comet> Comets => _comets;

    public IReadOnlyList<Jelly> Jellies => _jellies;

    public float Countdown { get; private set; } = 3;

    public float Time { get; private set; }

    public bool IsFinished => Player.FinishTime is not null;

    /// <summary>
    /// Gets the force of the last hit on the kart of the player, for the sound.
    /// </summary>
    public float PlayerImpact { get; private set; }

    public IEnumerable<Racer> Rank()
    {
        return Racers.OrderBy(racer => racer.FinishTime ?? float.MaxValue).ThenByDescending(racer => racer.Counter.Progress);
    }

    public int GetRank(Racer racer)
    {
        return Rank().ToList().IndexOf(racer) + 1;
    }

    /// <summary>
    /// Gives the events since the last call, for the sounds and the effects.
    /// </summary>
    public IReadOnlyList<RaceEvent> TakeEvents()
    {
        RaceEvent[] events = [.. _events];
        _events.Clear();
        return events;
    }

    public void Update(Orders player, float elapsed)
    {
        if (Countdown > 0)
        {
            Countdown -= elapsed;
            _throttleTime = player.Throttle > 0.5f ? _throttleTime + elapsed : 0;
            if (Countdown <= 0 && _throttleTime is > 0.1f and < 0.8f)
            {
                // rewards a player who accelerates just before the start
                Boost(Player, 1);
            }

            return;
        }

        Time += elapsed;
        foreach (var racer in Racers)
        {
            var isAutomatic = racer != Player || racer.FinishTime is not null;
            Drive(racer, isAutomatic ? Steer(racer, elapsed) : player, elapsed);
        }

        MoveComets(elapsed);
        TouchJellies(elapsed);
        Separate();
    }

    /// <summary>
    /// Drives a racer along the fast path. Also drives the player after the finish line.
    /// </summary>
    public Orders Steer(Racer racer, float elapsed)
    {
        var kart = racer.Kart;
        var nearest = Track.FindNearest(kart.Position);
        var target = nearest + 3 + (int)(kart.Speed / 6);
        var lane = racer.Lane + Avoid(kart, nearest);
        var side = Vector2.Dot(_line.GetPoint(target) - Track[target], Track.GetRight(target)) + lane;
        var aim = Track[target] + (Track.GetRight(target) * MathHelper.Clamp(side, -Track.HalfWidth + 1.5f, Track.HalfWidth - 1.5f)) - kart.Position;
        // looks at where the kart goes, because it does not point there while it slides
        var direction = kart.Velocity.Length() > 5 ? Vector2.Lerp(kart.Forward, Vector2.Normalize(kart.Velocity), 0.4f) : kart.Forward;
        var turn = MathHelper.WrapAngle(Kart.GetHeading(direction) - Kart.GetHeading(aim));
        // brakes earlier on a ground that slides
        var speed = _line.GetSpeed(nearest + 2) * racer.Skill * MathHelper.Lerp(0.88f, 1, Track.World.Grip);
        var throttle = kart.Speed > speed + 2 ? -1 : kart.Speed > speed ? 0 : 1;
        return new Orders(throttle, turn * 3.5f, IsItemPressed: WantsItem(racer, elapsed));
    }

    internal void Launch(Racer racer)
    {
        var target = Rank().TakeWhile(other => other != racer).LastOrDefault(other => other.FinishTime is null);
        _comets.Add(new Comet(racer, target, racer.Kart.Position + (racer.Kart.Forward * 2.5f), racer.Kart.Forward));
        Report(RaceEventKind.Launch, racer);
    }

    internal void Drop(Racer racer)
    {
        _jellies.Add(new Jelly(racer, racer.Kart.Position - (racer.Kart.Forward * 3)));
        Report(RaceEventKind.Drop, racer);
    }

    /// <summary>
    /// Picks an item: help to come back for the last ones, and protection for the first ones.
    /// </summary>
    internal static Item PickItem(int rank, int count, Random random)
    {
        var back = (rank - 1) / (float)(count - 1);
        (Item Item, float Weight)[] weights =
        [
            (Item.Turbo, 1 + (3 * back)), (Item.Comet, rank == 1 ? 0 : 2.5f), (Item.Jelly, 3 - (2.5f * back)), (Item.Bubble, 2.5f - (1.5f * back)),
            (Item.Hourglass, rank == 1 ? 0 : 1.8f * back)
        ];
        var roll = random.NextSingle() * weights.Sum(entry => entry.Weight);
        foreach (var (item, weight) in weights)
        {
            roll -= weight;
            if (roll < 0)
            {
                return item;
            }
        }

        return Item.Turbo;
    }

    private Racer CreateRacer(Driver driver, int index, float skill)
    {
        // puts the player last on the grid
        var place = 4 + (index * 2);
        var side = index % 2 == 0 ? 3 : -3;
        var kart = new Kart(driver, Track[place] + (Track.GetRight(place) * side), Kart.GetHeading(Track.GetDirection(place)));
        kart.Place(Track);
        return new Racer(kart, skill, (_random.NextSingle() * 3) - 1.5f);
    }

    private void PlaceBoxes()
    {
        const int rows = 5;
        for (var row = 0; row < rows; row++)
        {
            var index = (int)((row + 0.6f) * Track.Count / rows);
            for (var i = 0; i < 4; i++)
            {
                _boxes.Add(new ItemBox(Track[index] + (Track.GetRight(index) * ((i - 1.5f) * 3.2f))));
            }
        }

        // puts the pads on the straightest parts, because a boost in a corner is a trap
        var spots = Enumerable.Range(0, Track.Count / 8).Select(i => i * 8)
            .OrderBy(index => MathF.Abs(MathHelper.WrapAngle(Kart.GetHeading(Track.GetDirection(index + 10)) - Kart.GetHeading(Track.GetDirection(index)))));
        foreach (var index in spots)
        {
            var isFar = _pads.TrueForAll(pad => Vector2.Distance(pad.Position, Track[index]) > 70)
                && _boxes.TrueForAll(box => Vector2.Distance(box.Position, Track[index]) > 15) && index > 20 && index < Track.Count - 12;
            if (isFar && _pads.Count < 4)
            {
                var side = _pads.Count % 2 == 0 ? 2.8f : -2.8f;
                _pads.Add((Track[index] + (Track.GetRight(index) * side), Kart.GetHeading(Track.GetDirection(index))));
            }
        }
    }

    private void Drive(Racer racer, Orders orders, float elapsed)
    {
        var kart = racer.Kart;
        kart.Pace = GetPace(racer);
        if (orders.IsItemPressed && kart.SpinTime <= 0)
        {
            Use(racer);
        }

        var boost = kart.BoostTime;
        kart.Update(orders, Track, elapsed);
        if (kart.BoostTime > boost)
        {
            Report(RaceEventKind.Boost, racer);
        }

        TouchRoad(racer, elapsed);
        CountLap(racer, elapsed);
    }

    private void TouchRoad(Racer racer, float elapsed)
    {
        var kart = racer.Kart;
        if (!kart.IsAirborne && _pads.Exists(pad => Vector2.Distance(pad.Position, kart.Position) < PadRadius) && kart.BoostTime < PadBoost - 0.3f)
        {
            Boost(racer, PadBoost);
        }

        foreach (var box in _boxes.Where(box => box.IsReady && Vector2.Distance(box.Position, kart.Position) < KartRadius + 0.9f))
        {
            box.Delay = BoxDelay;
            Report(RaceEventKind.Box, racer);
            if (racer.Item is null)
            {
                racer.Item = PickItem(GetRank(racer), Racers.Count, _random);
                racer.ItemDelay = 0.8f + (_random.NextSingle() * 3);
            }
        }

        if (racer == Player)
        {
            _boxes.ForEach(box => box.Delay -= elapsed);
        }

        var center = Track[Track.FindNearest(kart.Position)];
        var offset = kart.Position - center;
        if (offset.Length() > Border)
        {
            // slides along the border instead of a full stop, because a kart stuck in the scenery is no fun
            var outside = Vector2.Normalize(offset);
            kart.Position = center + (outside * Border);
            kart.Velocity -= outside * MathF.Max(0, Vector2.Dot(kart.Velocity, outside));
        }
    }

    private void CountLap(Racer racer, float elapsed)
    {
        if (racer.FinishTime is not null)
        {
            return;
        }

        racer.LapTime += elapsed;
        var laps = racer.Counter.Laps;
        racer.Counter.Update(Track.FindNearest(racer.Kart.Position) / (float)Track.Count);
        if (racer.Counter.Laps == laps)
        {
            return;
        }

        racer.BestLap = MathF.Min(racer.BestLap ?? float.MaxValue, racer.LapTime);
        racer.LapTime = 0;
        Report(RaceEventKind.Lap, racer);
        if (racer.Counter.Laps == Laps)
        {
            racer.FinishTime = Time;
        }
    }

    private void Use(Racer racer)
    {
        if (racer.Item is not { } item)
        {
            return;
        }

        racer.Item = null;
        switch (item)
        {
            case Item.Turbo:
                Boost(racer, 1.6f);
                break;
            case Item.Comet:
                Launch(racer);
                break;
            case Item.Jelly:
                Drop(racer);
                break;
            case Item.Bubble:
                racer.Kart.Shield(7);
                Report(RaceEventKind.Shield, racer);
                break;
            case Item.Hourglass:
                foreach (var other in Racers.Where(other => other != racer))
                {
                    other.Kart.Slow(2.5f);
                }

                Report(RaceEventKind.Slow, racer);
                break;
        }
    }

    private void Boost(Racer racer, float time)
    {
        racer.Kart.Boost(time);
        Report(RaceEventKind.Boost, racer);
    }

    private bool WantsItem(Racer racer, float elapsed)
    {
        racer.ItemDelay -= elapsed;
        if (racer.Item is not { } item || racer.ItemDelay > 0 || racer.FinishTime is not null)
        {
            return false;
        }

        var kart = racer.Kart;
        return item switch
        {
            Item.Comet => GetRank(racer) > 1,
            // waits for a kart that follows, but not forever
            Item.Jelly => racer.ItemDelay < -6 || Racers.Any(other => other != racer && Vector2.Distance(other.Kart.Position, kart.Position) < 20
                && Vector2.Dot(other.Kart.Position - kart.Position, kart.Forward) < 0),
            Item.Turbo => _line.GetSpeed(Track.FindNearest(kart.Position) + 8) > Kart.TopSpeed * 0.9f,
            _ => true
        };
    }

    /// <summary>
    /// Finds how far to go to the side of a jelly that is on the way.
    /// </summary>
    private float Avoid(Kart kart, int nearest)
    {
        var side = Vector2.Dot(kart.Position - Track[nearest], Track.GetRight(nearest));
        foreach (var jelly in _jellies)
        {
            var offset = jelly.Position - kart.Position;
            if (Vector2.Dot(offset, kart.Forward) is > 0 and < 22 && MathF.Abs(Vector2.Dot(offset, kart.Right)) < 2.2f)
            {
                return Track.GetSide(jelly.Position) > side ? -3 : 3;
            }
        }

        return 0;
    }

    private float GetPace(Racer racer)
    {
        if (racer == Player || IsFinished)
        {
            return 1;
        }

        var gap = Player.Counter.Progress - racer.Counter.Progress;
        return 1 + (PaceRange * MathHelper.Clamp(gap / WideGap, -1, 1));
    }

    private void MoveComets(float elapsed)
    {
        foreach (var comet in _comets)
        {
            comet.Age += elapsed;
            var target = comet.Target?.Kart.Position;
            var isNear = target is { } place && Vector2.Distance(place, comet.Position) < 24;
            var next = Track.FindNearest(comet.Position) + 5;
            var aim = (isNear ? target!.Value : Track[next]) - comet.Position;
            // slows down near its target, because a fast comet would circle around it. A boost still escapes
            var speed = isNear ? MathF.Max(Comet.HuntSpeed, MathF.Min(comet.Target!.Kart.Speed + 12, Comet.Speed)) : Comet.Speed;
            // turns at a limited rate, so that a kart can still leave its way
            var turn = MathHelper.WrapAngle(Kart.GetHeading(aim) - Kart.GetHeading(comet.Direction));
            comet.Direction = Vector2.Transform(comet.Direction, Matrix.CreateRotationZ(-MathHelper.Clamp(turn, -6 * elapsed, 6 * elapsed)));
            comet.Position += comet.Direction * speed * elapsed;
            var hit = Racers.FirstOrDefault(racer => (racer != comet.Owner || comet.Age > 2) && Vector2.Distance(racer.Kart.Position, comet.Position) < KartRadius + 0.9f);
            if (hit is not null)
            {
                Hit(hit);
            }

            comet.IsGone = hit is not null || comet.Age > 8;
        }

        _comets.RemoveAll(comet => comet.IsGone);
    }

    private void TouchJellies(float elapsed)
    {
        foreach (var jelly in _jellies)
        {
            jelly.Age += elapsed;
            // leaves the owner alone at first, because the jelly falls next to its kart
            var hit = Racers.FirstOrDefault(racer => (racer != jelly.Owner || jelly.Age > 1) && Vector2.Distance(racer.Kart.Position, jelly.Position) < KartRadius + 0.7f
                // lets a hop pass over the jelly
                && racer.Kart.Height - Track.GetGround(racer.Kart.Position) < 0.12f);
            if (hit is not null)
            {
                Hit(hit);
            }

            jelly.IsGone = hit is not null || jelly.Age > 40;
        }

        _jellies.RemoveAll(jelly => jelly.IsGone);
    }

    private void Hit(Racer racer)
    {
        Report(racer.Kart.Hit() ? RaceEventKind.Hit : RaceEventKind.Blocked, racer);
    }

    private void Separate()
    {
        PlayerImpact = 0;
        for (var i = 0; i < Racers.Count; i++)
        {
            for (var j = i + 1; j < Racers.Count; j++)
            {
                var (a, b) = (Racers[i].Kart, Racers[j].Kart);
                var offset = b.Position - a.Position;
                var distance = offset.Length();
                if (distance is 0 or >= KartRadius * 2 || MathF.Abs(a.Height - b.Height) > 1.5f)
                {
                    continue;
                }

                var normal = offset / distance;
                var push = normal * ((KartRadius * 2) - distance) / 2;
                a.Position -= push;
                b.Position += push;
                var impact = Vector2.Dot(a.Velocity - b.Velocity, normal);
                if (impact > 0)
                {
                    PlayerImpact = i == 0 ? MathF.Max(PlayerImpact, impact) : PlayerImpact;
                    a.Velocity -= normal * impact * 0.6f;
                    b.Velocity += normal * impact * 0.6f;
                }
            }
        }
    }

    private void Report(RaceEventKind kind, Racer racer)
    {
        _events.Add(new RaceEvent(kind, racer));
    }
}
