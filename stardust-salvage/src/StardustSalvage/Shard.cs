using Microsoft.Xna.Framework;

namespace StardustSalvage;

/// <summary>
/// Moves one piece of a broken robot: it falls, bounces, lies on the ground and fades.
/// </summary>
public class Shard
{
    private const float Life = 3.4f;
    private const float FadeTime = 0.8f;
    private const float Weight = 24;

    public Vector3 Place { get; set; }

    public Vector3 Speed { get; set; }

    public Vector3 Axis { get; init; } = Vector3.Up;

    public Quaternion Turn { get; private set; } = Quaternion.Identity;

    public float Spin { get; set; }

    public float Radius { get; init; }

    public float Age { get; private set; }

    public float Alpha => MathHelper.Clamp((Life - Age) / FadeTime, 0, 1);

    public bool IsGone => Age >= Life;

    public void Update(Zone zone, float elapsed)
    {
        Age += elapsed;
        Speed += new Vector3(0, -Weight * elapsed, 0);
        Place += Speed * elapsed;
        Turn = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Axis, Spin * elapsed) * Turn);
        var floor = zone.GetFloor(Place, 1) + Radius;
        if (Place.Y < floor && Speed.Y < 0)
        {
            // loses most of its speed at each contact, so that it lies still after two or three
            Place = Place with { Y = floor };
            var up = Speed.Y < -2.5f ? -Speed.Y * 0.36f : 0;
            Speed = new Vector3(Speed.X * 0.55f, up, Speed.Z * 0.55f);
            Spin *= up > 0 ? 0.6f : 0.2f;
        }
    }
}
