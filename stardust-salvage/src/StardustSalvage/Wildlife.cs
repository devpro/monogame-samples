using Microsoft.Xna.Framework;

namespace StardustSalvage;

public enum Animal
{
    Chick,
    Penguin,
    Gecko,
    Turtle,
    Raccoon,
    Boar
}

/// <summary>
/// Moves the small animals of a world. They walk around their home, and run away from the hero.
/// They are only looked at, so nothing in the rules of the game knows them.
/// </summary>
public sealed class Wildlife
{
    private const float FearReach = 4.5f;
    private const float HomeReach = 7;

    private readonly Zone _zone;
    private readonly Random _random;
    private readonly List<Beast> _beasts = [];

    public Wildlife(Zone zone, int chapter)
    {
        _zone = zone;
        _random = new Random(70 + chapter);
        Animal[] kinds = chapter switch
        {
            0 => [Animal.Gecko, Animal.Chick],
            1 => [Animal.Boar, Animal.Gecko],
            4 => [Animal.Turtle, Animal.Chick],
            5 => [Animal.Boar, Animal.Raccoon, Animal.Chick],
            6 => [Animal.Penguin],
            8 => [Animal.Raccoon, Animal.Gecko],
            9 => [Animal.Chick, Animal.Turtle],
            10 => [Animal.Raccoon, Animal.Chick],
            11 => [Animal.Gecko],
            _ => []
        };
        var (min, max) = zone.Extent;
        for (var i = 0; i < 900 && kinds.Length > 0 && _beasts.Count < 26; i++)
        {
            var home = zone.Drop(MathHelper.Lerp(min.X, max.X, _random.NextSingle()), MathHelper.Lerp(min.Y, max.Y, _random.NextSingle()));
            if (!CanStand(home) || Vector3.Distance(home, zone.Arena) < zone.ArenaRadius + 3)
            {
                continue;
            }

            // lets two or three of the same kind live together
            var kind = kinds[_random.Next(kinds.Length)];
            for (var j = _random.Next(1, 4); j > 0; j--)
            {
                var place = zone.Drop(home.X + (_random.NextSingle() * 3), home.Z + (_random.NextSingle() * 3));
                if (CanStand(place))
                {
                    _beasts.Add(new Beast(kind, home, 0.8f + (0.4f * _random.NextSingle())) { Place = place, Heading = _random.NextSingle() * MathHelper.TwoPi, Rest = _random.NextSingle() * 4 });
                }
            }
        }
    }

    public IReadOnlyList<Beast> Beasts => _beasts;

    public void Update(Vector3 hero, float elapsed)
    {
        foreach (var beast in _beasts)
        {
            var away = beast.Place - hero;
            var isAfraid = new Vector2(away.X, away.Z).Length() < FearReach;
            beast.Rest -= elapsed;
            if (isAfraid)
            {
                (beast.Target, beast.Speed, beast.Rest) = (MathF.Atan2(-away.X, -away.Z), 5.4f, 0.7f);
            }
            else if (beast.Rest <= 0)
            {
                // walks for a while, then looks around for a while
                var isWalking = beast.Speed <= 0;
                var home = beast.Home - beast.Place;
                beast.Target = home.Length() > HomeReach ? MathF.Atan2(-home.X, -home.Z) : _random.NextSingle() * MathHelper.TwoPi;
                (beast.Speed, beast.Rest) = isWalking ? (1.3f, 1 + (2 * _random.NextSingle())) : (0, 1.5f + (4 * _random.NextSingle()));
            }

            beast.Heading += MathHelper.WrapAngle(beast.Target - beast.Heading) * (1 - MathF.Exp(-(isAfraid ? 12 : 4) * elapsed));
            if (beast.Speed <= 0)
            {
                beast.Hop = 0;
                continue;
            }

            var way = new Vector3(-MathF.Sin(beast.Heading), 0, -MathF.Cos(beast.Heading));
            var next = beast.Place + (way * (beast.Speed * elapsed));
            next = _zone.Drop(next.X, next.Z);
            if (CanStand(next))
            {
                beast.Place = next;
                beast.Hop += elapsed * (3 + beast.Speed);
            }
            else
            {
                beast.Target += 1.9f;
            }
        }
    }

    private bool CanStand(Vector3 place)
    {
        return !float.IsInfinity(place.Y) && place.Y > (_zone.Water?.Level ?? -99) + 0.2f
            && !_zone.IsTooSteep(place, Vector3.Right, 0.8f) && !_zone.IsTooSteep(place, Vector3.Left, 0.8f) && !_zone.IsTooSteep(place, Vector3.Forward, 0.8f) && !_zone.IsTooSteep(place, Vector3.Backward, 0.8f)
            && !_zone.IsInside(place + new Vector3(0, 0.3f, 0));
    }

    public sealed class Beast(Animal kind, Vector3 home, float size)
    {
        public Animal Kind { get; } = kind;

        public Vector3 Home { get; } = home;

        public float Size { get; } = size;

        public Vector3 Place { get; set; }

        public float Heading { get; set; }

        public float Target { get; set; }

        public float Speed { get; set; }

        public float Rest { get; set; }

        /// <summary>
        /// Gets or sets how far the animal is in its small jumps.
        /// </summary>
        public float Hop { get; set; }
    }
}
