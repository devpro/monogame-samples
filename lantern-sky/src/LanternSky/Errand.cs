using Microsoft.Xna.Framework;

namespace LanternSky;

public enum ErrandKind
{
    None,

    /// <summary>Rings of light, one after the other, before the next one fades.</summary>
    Race,

    /// <summary>A flame from an old fire, which the rain puts out slowly.</summary>
    Carry,

    /// <summary>Small lights that drift between the trees.</summary>
    Gather,

    /// <summary>A bird of light that knows the way, but not alone.</summary>
    Escort,

    /// <summary>Lamp buds that open when light hits them.</summary>
    Wake,

    /// <summary>A lantern that must be kept warm while the Hush comes.</summary>
    Hold
}

/// <summary>
/// What a lantern needs before it can burn, so that each region asks for something else.
/// </summary>
public sealed class Errand(ErrandKind kind, int lantern, Vector3 flame, IReadOnlyList<Vector3> spots)
{
    public const float RingRadius = 27;
    public const float HoldRange = 300;

    private const float TakeReach = 42;
    private const float DriftReach = 20;
    private const float HoldTime = 24;
    private const float GuideRange = 260;
    private const int HitsOfBud = 3;

    private readonly Vector3[] _spots = [.. spots];
    private readonly int[] _hits = new int[spots.Count];
    private float _time;
    private float _limit = 1;
    private float _left;

    public ErrandKind Kind => kind;

    public int Lantern => lantern;

    /// <summary>Gets the rings, the lights, the buds, the fire, or the places on the way of the bird.</summary>
    public IReadOnlyList<Vector3> Spots => _spots;

    public int Count { get; private set; }

    public int Total => _spots.Length;

    public bool IsDone { get; private set; }

    /// <summary>Gets if the ship has been near the lantern, from which moment the errand shows the way.</summary>
    public bool IsSeen { get; private set; }

    /// <summary>Gets if it would be lost when the ship leaves now.</summary>
    public bool IsRunning => !IsDone && kind switch
    {
        ErrandKind.Race or ErrandKind.Escort => Count > 0,
        ErrandKind.Carry => IsCarrying,
        _ => false
    };

    public bool IsCarrying { get; private set; }

    /// <summary>Gets the place of the bird of light.</summary>
    public Vector3 Guide { get; private set; } = spots.Count > 0 ? spots[0] : flame;

    public Vector3 GuideWay { get; private set; } = Vector3.Forward;

    /// <summary>
    /// Gets what is left of the time or of the flame, or how warm the lantern is, from 0 to 1.
    /// </summary>
    public float Share => IsDone ? 1 : MathHelper.Clamp(_left / _limit, 0, 1);

    public bool IsFound(int spot)
    {
        return kind switch
        {
            ErrandKind.Gather => _hits[spot] > 0,
            ErrandKind.Wake => _hits[spot] >= HitsOfBud,
            _ => IsDone || spot < Count
        };
    }

    /// <summary>
    /// Finds where the pilot has to go now.
    /// </summary>
    public Vector3 GetGoal(Vector3 ship)
    {
        if (IsDone || !IsSeen)
        {
            return flame;
        }

        return kind switch
        {
            ErrandKind.Race => _spots[Count],
            ErrandKind.Carry => IsCarrying ? flame : _spots[0],
            ErrandKind.Escort => Guide,
            ErrandKind.Gather or ErrandKind.Wake => _spots.Where((_, i) => !IsFound(i)).MinBy(spot => Vector3.Distance(spot, ship)),
            _ => flame
        };
    }

    public void Step(Vector3 ship, Land land, float elapsed, List<VoyageEvent> events)
    {
        _time += elapsed;
        IsSeen |= Vector3.Distance(ship, flame) < 800;
        if (IsDone || !IsSeen)
        {
            return;
        }

        switch (kind)
        {
            case ErrandKind.Race:
                Race(ship, elapsed, events);
                break;
            case ErrandKind.Carry:
                Carry(ship, elapsed, events);
                break;
            case ErrandKind.Gather:
                Gather(ship, elapsed, events);
                break;
            case ErrandKind.Escort:
                Lead(ship, land, elapsed, events);
                break;
            case ErrandKind.Hold:
                (_limit, _left) = (HoldTime, MathF.Max(0, _left + (Vector3.Distance(ship, flame) < HoldRange ? elapsed : -elapsed * 0.4f)));
                if (_left >= HoldTime)
                {
                    Finish(events);
                }

                break;
        }
    }

    /// <summary>
    /// Takes a shot, and tells if it hit a bud that still sleeps.
    /// </summary>
    public bool Hit(Func<Vector3, bool> isHit, List<VoyageEvent> events)
    {
        if (kind != ErrandKind.Wake || IsDone || !IsSeen)
        {
            return false;
        }

        for (var i = 0; i < _spots.Length; i++)
        {
            if (IsFound(i) || !isHit(_spots[i]))
            {
                continue;
            }

            _hits[i]++;
            if (IsFound(i))
            {
                Advance(events);
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// Takes a part of the flame when the ship is hit.
    /// </summary>
    public void Shake()
    {
        _left -= IsCarrying ? _limit * 0.2f : 0;
    }

    /// <summary>
    /// Starts again after the ship fainted. What was gathered or woken stays.
    /// </summary>
    public void Restart()
    {
        if (IsRunning && kind != ErrandKind.Escort)
        {
            (Count, IsCarrying, _left) = (0, false, 0);
        }
    }

    private void Race(Vector3 ship, float elapsed, List<VoyageEvent> events)
    {
        if (Vector3.Distance(ship, _spots[Count]) < RingRadius)
        {
            var before = _spots[Count];
            Advance(events);
            if (!IsDone)
            {
                // gives enough time at the usual speed, so that the boost is a joy and not a duty
                _left = _limit = (Vector3.Distance(before, _spots[Count]) / 48) + 5;
            }
        }
        else if (Count > 0)
        {
            Lose(elapsed, events);
        }
    }

    private void Carry(Vector3 ship, float elapsed, List<VoyageEvent> events)
    {
        if (!IsCarrying)
        {
            if (Vector3.Distance(ship, _spots[0]) < TakeReach)
            {
                IsCarrying = true;
                _left = _limit = (Vector3.Distance(_spots[0], flame) / 45) + 8;
                events.Add(VoyageEvent.ErrandStep);
            }
        }
        else if (Vector3.Distance(ship, flame) < Voyage.LightReach)
        {
            IsCarrying = false;
            Advance(events);
        }
        else
        {
            Lose(elapsed, events);
        }
    }

    private void Gather(Vector3 ship, float elapsed, List<VoyageEvent> events)
    {
        for (var i = 0; i < _spots.Length && !IsDone; i++)
        {
            if (IsFound(i))
            {
                continue;
            }

            var away = ship - _spots[i];
            var distance = away.Length();
            if (distance < DriftReach)
            {
                _hits[i] = 1;
                Advance(events);
            }
            else if (distance < DriftReach * 3)
            {
                // comes to the ship, because a light that is missed by a little is no fun
                _spots[i] += away / distance * MathF.Min(distance, 130 * elapsed);
            }
            else
            {
                // drifts around its place, as a petal does
                _spots[i] += new Vector3(MathF.Cos((_time * 0.5f) + i), 0.35f * MathF.Sin((_time * 0.9f) + (i * 2)), MathF.Sin((_time * 0.5f) + i)) * (9 * elapsed);
            }
        }
    }

    private void Lead(Vector3 ship, Land land, float elapsed, List<VoyageEvent> events)
    {
        var distance = Vector3.Distance(ship, Guide);
        if (Count == 0)
        {
            if (distance > 110)
            {
                return;
            }

            Count = 1;
            events.Add(VoyageEvent.ErrandStep);
        }

        // waits for a ship that is far, and keeps ahead of one that is near
        var speed = distance > GuideRange ? 0 : distance > 130 ? 52f : distance < 60 ? 96 : 76;
        var goal = Count < _spots.Length ? _spots[Count] : flame + new Vector3(0, 12, 0);
        var way = goal - Guide;
        var flat = new Vector3(way.X, 0, way.Z);
        if (flat.Length() < 30)
        {
            if (Count >= _spots.Length)
            {
                Finish(events);
                return;
            }

            Count++;
            events.Add(VoyageEvent.ErrandStep);
            return;
        }

        GuideWay = Vector3.Normalize(Vector3.Lerp(GuideWay, Vector3.Normalize(flat), 1 - MathF.Exp(-2.2f * elapsed)));
        var place = Guide + (GuideWay * speed * elapsed);
        // looks ahead at the ground, and is never lower than the way asks
        var floor = Enumerable.Range(0, 5).Max(i => land.GetFloor(new Vector2(place.X, place.Z) + (new Vector2(GuideWay.X, GuideWay.Z) * i * 30))) + 32;
        var height = Count >= _spots.Length && flat.Length() < 260 ? MathF.Max(floor, goal.Y) : floor;
        Guide = place with { Y = MathHelper.Lerp(Guide.Y, height, 1 - MathF.Exp(-1.8f * elapsed)) };
    }

    private void Lose(float elapsed, List<VoyageEvent> events)
    {
        _left -= elapsed;
        if (_left <= 0)
        {
            (Count, IsCarrying, _left) = (0, false, 0);
            events.Add(VoyageEvent.ErrandLost);
        }
    }

    private void Advance(List<VoyageEvent> events)
    {
        Count++;
        if (Count >= _spots.Length)
        {
            Finish(events);
        }
        else
        {
            events.Add(VoyageEvent.ErrandStep);
        }
    }

    private void Finish(List<VoyageEvent> events)
    {
        IsDone = true;
        events.Add(VoyageEvent.ErrandDone);
    }
}
