using Microsoft.Xna.Framework;

namespace WindyCity;

/// <summary>
/// A black piece of rubber on the road, between two moments of a wheel.
/// </summary>
public readonly record struct TyreMark(Vector2 From, Vector2 To, float Strength, float Height);

/// <summary>
/// A cloud of smoke of a tyre, with an age from 0 to 1.
/// </summary>
public readonly record struct TyreSmoke(Vector3 Place, float Age, float Strength);

/// <summary>
/// Remembers what the sliding tyres leave behind, which shows the driver what the car does.
/// </summary>
public sealed class TyreTraces
{
    public const int MostMarks = 1600;
    private const float SmokeTime = 1.3f;

    // is where a wheel stands from the middle of the car: ahead and to the right
    private static readonly Vector2[] s_wheels = [new(1.26f, -0.76f), new(1.26f, 0.76f), new(-1.32f, -0.76f), new(-1.32f, 0.76f)];

    private readonly Queue<TyreMark> _marks = [];
    private readonly List<(Vector3 Place, Vector3 Speed, float Time, float Strength)> _smoke = [];
    private readonly Vector2?[] _last = new Vector2?[4];
    private float _wait;

    public IReadOnlyCollection<TyreMark> Marks => _marks;

    public IEnumerable<TyreSmoke> Smoke => _smoke.Select(cloud => new TyreSmoke(cloud.Place, cloud.Time / SmokeTime, cloud.Strength));

    public void Clear()
    {
        _marks.Clear();
        _smoke.Clear();
        Array.Clear(_last);
    }

    public void Update(Car car, float elapsed)
    {
        for (var i = 0; i < _smoke.Count; i++)
        {
            var (place, speed, time, strength) = _smoke[i];
            _smoke[i] = (place + (speed * elapsed), speed * MathF.Exp(-2 * elapsed), time + elapsed, strength);
        }

        _smoke.RemoveAll(cloud => cloud.Time >= SmokeTime);
        for (var i = 0; i < 4; i++)
        {
            var place = car.Position + (car.Forward * s_wheels[i].X) + (car.Right * s_wheels[i].Y);
            var strength = GetStrength(car, i < 2 ? car.FrontSlide : car.RearSlide);
            if (strength <= 0)
            {
                _last[i] = null;
                continue;
            }

            _last[i] ??= place;
            // makes pieces of the same length at every frame rate
            if (Vector2.Distance(_last[i]!.Value, place) < 0.35f)
            {
                continue;
            }

            _marks.Enqueue(new TyreMark(_last[i]!.Value, place, strength, car.WheelHeights[i]));
            _last[i] = place;
            if (_marks.Count > MostMarks)
            {
                _marks.Dequeue();
            }
        }

        var heat = GetStrength(car, (car.RearSlide - 1) * 0.8f);
        _wait -= elapsed;
        if (heat > 0 && _wait <= 0)
        {
            _wait = 0.045f;
            foreach (var wheel in s_wheels.Skip(2))
            {
                var place = car.Position + (car.Forward * wheel.X) + (car.Right * wheel.Y);
                _smoke.Add((MeshBuilder.At(place, 0.25f), MeshBuilder.At(car.Velocity * 0.25f, 0.5f), 0, heat));
            }
        }
    }

    private static float GetStrength(Car car, float slide)
    {
        var pace = MathF.Max(car.Velocity.Length(), MathF.Abs(car.RearSpin));
        return MathHelper.Clamp((slide - 1.25f) / 1.5f, 0, 1) * MathHelper.Clamp((pace - 2) / 4, 0, 1);
    }
}
