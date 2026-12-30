using Microsoft.Xna.Framework;
using SampleKit;

namespace PlanetHopper;

/// <summary>
/// Draws the small plants and stones of a planet, so that its islands are not empty. They stop nobody.
/// </summary>
public sealed class Flora
{
    private const float ViewRange = 75;

    private readonly PlanetKind _planet;
    private readonly Plant[] _plants;

    public Flora(Course course, PlanetKind planet)
    {
        _planet = planet;
        // uses its own numbers, so that a level always has the same plants
        var random = new Random(7);
        var places = new List<Vector3>();
        foreach (var top in course.Tops)
        {
            for (var i = 0; i < 6; i++)
            {
                places.Add(top + new Vector3((random.NextSingle() - 0.5f) * 3.5f, 0, (random.NextSingle() - 0.5f) * 3.5f));
            }
        }

        if (course.Gorge is { } gorge)
        {
            for (var i = 0; i < 420; i++)
            {
                places.Add(new Vector3(MathHelper.Lerp(gorge.Min.X, gorge.Max.X, random.NextSingle()), gorge.Min.Y, MathHelper.Lerp(gorge.Min.Z, gorge.Max.Z, random.NextSingle())));
            }
        }

        // leaves the trees out of the place of a boss, whose moves must be seen
        _plants = [.. places.Where(place => IsFree(course, place))
            .Select(place => new Plant(place, 0.7f + (random.NextSingle() * 0.7f), random.NextSingle() * MathHelper.TwoPi, random.Next(100)))
            .Where(plant => !IsTree(plant) || course.BossHome is not { } home || Vector3.Distance(home, plant.Place) > 16)];
    }

    private readonly record struct Plant(Vector3 Place, float Size, float Turn, int Kind);

    /// <summary>
    /// Gets the plants that shine near a place, for their halos.
    /// </summary>
    public IEnumerable<(Vector3 Place, Color Color)> GetLights(Vector3 eye)
    {
        foreach (var plant in _plants)
        {
            if (Vector3.DistanceSquared(plant.Place, eye) > 50 * 50)
            {
                continue;
            }

            if (_planet == PlanetKind.Moon && plant.Kind < 22)
            {
                yield return (plant.Place + new Vector3(0, 0.4f * plant.Size, 0), new Color(110, 140, 210));
            }
            else if (_planet == PlanetKind.Deep && plant.Kind is >= 62 and < 82)
            {
                yield return (plant.Place + new Vector3(0, 0.9f * plant.Size, 0), plant.Kind % 2 == 0 ? new Color(90, 200, 180) : new Color(200, 120, 180));
            }
            else if (_planet == PlanetKind.Rust && plant.Kind < 7)
            {
                yield return (plant.Place + new Vector3(0, 0.35f * plant.Size, 0), new Color(220, 140, 70));
            }
        }
    }

    public void Draw(Shapes shapes, Facets facets, Vector3 eye, Vector3 hero, float time)
    {
        foreach (var plant in _plants)
        {
            // makes a plant small next to the camera, where it would hide the hero
            var distance = Vector3.Distance(plant.Place + new Vector3(0, plant.Size, 0), eye);
            var share = MathHelper.Clamp((distance - 2.5f) / 2.5f, 0, 1) * GetRoom(plant.Place, eye, hero);
            if (distance > ViewRange || share == 0)
            {
                continue;
            }

            var sway = MathF.Sin((time * 1.3f) + plant.Place.X + (plant.Place.Z * 0.7f));
            var world = Matrix.CreateScale(plant.Size * share) * Matrix.CreateRotationY(plant.Turn) * Matrix.CreateTranslation(plant.Place);
            switch (_planet)
            {
                case PlanetKind.Rust:
                    DrawRust(shapes, facets, plant, world, sway);
                    break;
                case PlanetKind.Gale:
                    DrawGale(shapes, facets, plant, world, sway);
                    break;
                case PlanetKind.Moon:
                    DrawMoon(shapes, facets, plant, world);
                    break;
                case PlanetKind.Snow:
                    DrawSnow(shapes, facets, plant, world);
                    break;
                case PlanetKind.Sea:
                    DrawSea(shapes, facets, plant, world, sway);
                    break;
                default:
                    DrawDeep(shapes, facets, plant, world, sway);
                    break;
            }
        }
    }

    private bool IsTree(Plant plant)
    {
        return (_planet == PlanetKind.Snow && plant.Kind < 16) || (_planet == PlanetKind.Sea && plant.Kind < 6);
    }

    /// <summary>
    /// Gives 0 on the line from the camera to the hero, where a plant would hide the hero, and 1 beside it.
    /// </summary>
    private static float GetRoom(Vector3 place, Vector3 eye, Vector3 hero)
    {
        var line = new Vector2(hero.X - eye.X, hero.Z - eye.Z);
        var offset = new Vector2(place.X - eye.X, place.Z - eye.Z);
        var amount = Vector2.Dot(offset, line) / MathF.Max(line.LengthSquared(), 0.01f);
        return amount is < 0 or > 1.05f ? 1 : MathHelper.Clamp(((offset - (line * amount)).Length() - 0.5f) / 0.7f, 0, 1);
    }

    /// <summary>
    /// Keeps the plants out of the houses, the ship and the geysers, and off the stones under them.
    /// </summary>
    private static bool IsFree(Course course, Vector3 place)
    {
        const float margin = 0.4f;
        var body = new BoundingBox(place + new Vector3(-margin, 0.1f, -margin), place + new Vector3(margin, 1, margin));
        return !course.Solids.Any(solid => solid.Intersects(body)) && !course.Geysers.Any(geyser => Vector3.Distance(geyser.Position, place) < 1.9f);
    }

    private static void DrawRust(Shapes shapes, Facets facets, Plant plant, Matrix world, float sway)
    {
        switch (plant.Kind)
        {
            case < 7:
                facets.Cone(world, Vector3.Zero, new Vector3(0.05f, 0.7f, 0), 0.16f, new Color(232, 168, 104), 5);
                facets.Cone(world, new Vector3(0.18f, 0, 0), new Vector3(0.36f, 0.42f, 0.05f), 0.11f, new Color(214, 142, 90), 5);
                break;
            case < 17:
                // is a round cactus with a flower
                facets.Ball(world, new Vector3(0, 0.28f, 0), new Vector3(0.26f, 0.32f, 0.26f), new Color(98, 122, 92));
                facets.Ball(world, new Vector3(0, 0.6f, 0), new Vector3(0.1f, 0.07f, 0.1f), new Color(206, 122, 124));
                break;
            case < 55:
                Tuft(shapes, world, 4, 0.5f, sway, new Color(178, 134, 84));
                break;
            default:
                Pebble(facets, world, new Color(122, 76, 56));
                break;
        }
    }

    private static void DrawGale(Shapes shapes, Facets facets, Plant plant, Matrix world, float sway)
    {
        if (plant.Kind < 74)
        {
            Tuft(shapes, world, 6, 0.6f, sway * 1.6f, plant.Kind % 2 == 0 ? new Color(104, 152, 92) : new Color(124, 164, 96));
        }

        if (plant.Kind < 22)
        {
            Color[] petals = [new(214, 150, 160), new(224, 200, 130), new(168, 164, 212)];
            facets.Bar(world, Vector3.Zero, new Vector3(sway * 0.06f, 0.62f, 0), 0.03f, new Color(104, 140, 86));
            facets.Ball(world, new Vector3(sway * 0.06f, 0.66f, 0), new Vector3(0.13f, 0.06f, 0.13f), petals[plant.Kind % petals.Length]);
            facets.Ball(world, new Vector3(sway * 0.06f, 0.71f, 0), new Vector3(0.05f), new Color(226, 206, 140));
        }
        else if (plant.Kind > 88)
        {
            Pebble(facets, world, new Color(108, 118, 112));
        }
    }

    private static void DrawMoon(Shapes shapes, Facets facets, Plant plant, Matrix world)
    {
        if (plant.Kind < 22)
        {
            var color = plant.Kind % 2 == 0 ? new Color(142, 172, 224) : new Color(172, 158, 224);
            facets.Cone(world, Vector3.Zero, new Vector3(0, 0.9f, 0), 0.17f, color, 5);
            facets.Cone(world, new Vector3(0.14f, 0, 0.05f), new Vector3(0.4f, 0.55f, 0.1f), 0.12f, color, 5);
            facets.Cone(world, new Vector3(-0.12f, 0, 0), new Vector3(-0.32f, 0.45f, -0.1f), 0.1f, color, 5);
        }
        else if (plant.Kind < 60)
        {
            Pebble(facets, world, new Color(132, 120, 122));
        }
        else if (plant.Kind < 68)
        {
            // is the ring of a small crater
            for (var i = 0; i < 8; i++)
            {
                var angle = i * MathHelper.TwoPi / 8;
                facets.Ball(world, new Vector3(MathF.Cos(angle) * 0.5f, 0, MathF.Sin(angle) * 0.5f), new Vector3(0.24f, 0.08f, 0.24f), new Color(144, 130, 128));
            }
        }
    }

    private static void DrawSnow(Shapes shapes, Facets facets, Plant plant, Matrix world)
    {
        switch (plant.Kind)
        {
            case < 16:
                facets.Bar(world, Vector3.Zero, new Vector3(0, 0.4f, 0), 0.1f, new Color(98, 80, 78));
                for (var i = 0; i < 3; i++)
                {
                    var foot = 0.25f + (i * 0.38f);
                    var radius = 0.5f - (i * 0.13f);
                    facets.Cone(world, new Vector3(0, foot, 0), new Vector3(0, foot + 0.62f, 0), radius, new Color(74, 108, 106), 8);
                    // lies on the upper half of each branch
                    facets.Cone(world, new Vector3(0, foot + 0.24f, 0), new Vector3(0, foot + 0.65f, 0), radius * 0.66f, new Color(196, 204, 218), 8);
                }

                break;
            case < 50:
                facets.Ball(world, Vector3.Zero, new Vector3(0.45f, 0.13f, 0.36f), new Color(200, 206, 220));
                break;
            case < 60:
                facets.Cone(world, Vector3.Zero, new Vector3(0.05f, 0.6f, 0), 0.14f, new Color(142, 176, 206), 5);
                break;
            default:
                Tuft(shapes, world, 3, 0.35f, 0, new Color(152, 146, 134));
                break;
        }
    }

    private static void DrawSea(Shapes shapes, Facets facets, Plant plant, Matrix world, float sway)
    {
        switch (plant.Kind)
        {
            case < 6:
                Vector3 bow = new(0.25f, 1.2f, 0), top = new(0.6f + (sway * 0.08f), 2.2f, 0);
                facets.Bar(world, Vector3.Zero, bow, 0.17f, new Color(134, 104, 82));
                facets.Bar(world, bow, top, 0.13f, new Color(146, 114, 88));
                for (var i = 0; i < 7; i++)
                {
                    var angle = i * MathHelper.TwoPi / 7;
                    var way = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
                    var side = new Vector3(-way.Z, 0, way.X) * 0.2f;
                    var middle = top + (way * 0.65f) + new Vector3(0, 0.16f, 0);
                    var tip = top + (way * 1.25f) - new Vector3(0, 0.3f + (sway * 0.06f), 0);
                    var green = new Color(new Vector3(0.36f, 0.54f, 0.38f) * (i % 2 == 0 ? 1 : 0.85f));
                    facets.Sheet(world, top, middle - side, middle + side, green);
                    facets.Sheet(world, tip, middle - side, middle + side, green);
                }

                break;
            case < 44:
                Tuft(shapes, world, 5, 0.65f, sway, new Color(146, 154, 94));
                break;
            case < 58:
                facets.Ball(world, new Vector3(0, 0.05f, 0), new Vector3(0.16f, 0.09f, 0.13f), new Color(218, 178, 164));
                break;
            default:
                Pebble(facets, world, new Color(156, 122, 88));
                break;
        }
    }

    private static void DrawDeep(Shapes shapes, Facets facets, Plant plant, Matrix world, float sway)
    {
        switch (plant.Kind)
        {
            case < 40:
                // is a long weed, which bends more at its top
                var height = plant.Kind < 14 ? 4.5f : 1.8f;
                for (var blade = -1; blade <= 1; blade++)
                {
                    var last = new Vector3(blade * 0.18f, 0, 0);
                    for (var i = 1; i <= 5; i++)
                    {
                        var share = i / 5f;
                        var next = new Vector3((blade * 0.18f * (1 + share)) + (sway * share * share * height * 0.2f), height * share, MathF.Sin((share * 5) + blade) * 0.12f);
                        // turns each blade another way, because a blade seen from its side is only a line
                        var side = new Vector3(MathF.Sin(blade * 1.05f), 0, MathF.Cos(blade * 1.05f)) * 0.13f * (1 - (share * 0.8f));
                        var color = new Color(new Vector3(0.24f, 0.48f, 0.38f) * (0.7f + (share * 0.6f)));
                        facets.Sheet(world, last - side, last + side, next + side, color);
                        facets.Sheet(world, last - side, next + side, next - side, color);
                        last = next;
                    }
                }

                break;
            case < 62:
                // is a branch of coral
                var coral = plant.Kind % 3 == 0 ? new Color(196, 112, 112) : plant.Kind % 3 == 1 ? new Color(202, 146, 98) : new Color(156, 116, 172);
                for (var i = 0; i < 5; i++)
                {
                    var angle = i * MathHelper.TwoPi / 5;
                    var tip = new Vector3(MathF.Cos(angle) * 0.45f, 0.75f + (i % 2 * 0.3f), MathF.Sin(angle) * 0.45f);
                    facets.Bar(world, Vector3.Zero, tip, 0.13f, coral);
                    facets.Ball(world, tip, new Vector3(0.12f), new Color(coral.ToVector3() * 1.15f));
                }

                break;
            case < 82:
                // is a lamp flower, the light of this place
                facets.Bar(world, Vector3.Zero, new Vector3(sway * 0.08f, 0.8f, 0), 0.05f, new Color(74, 118, 116));
                facets.Ball(world, new Vector3(sway * 0.08f, 0.92f, 0), new Vector3(0.17f, 0.2f, 0.17f), plant.Kind % 2 == 0 ? new Color(136, 206, 186) : new Color(206, 148, 184));
                break;
            default:
                Pebble(facets, world, new Color(104, 116, 122));
                break;
        }
    }

    private static void Tuft(Shapes shapes, Matrix world, int blades, float height, float sway, Color color)
    {
        for (var i = 0; i < blades; i++)
        {
            var angle = i * 2.4f;
            var foot = new Vector3(MathF.Cos(angle) * 0.13f, 0, MathF.Sin(angle) * 0.13f);
            var tip = (foot * 2.4f) + new Vector3(sway * 0.09f, height * (0.7f + (i % 3 * 0.15f)), 0);
            var side = new Vector3(-foot.Z, 0, foot.X) * 0.35f;
            // is dark at the foot, which joins the blades to the ground
            shapes.Triangle(
                Vector3.Transform(foot - side, world), Vector3.Transform(foot + side, world), Vector3.Transform(tip, world),
                new Color(color.ToVector3() * 0.55f), new Color(color.ToVector3() * 0.55f), color);
        }
    }

    private static void Pebble(Facets facets, Matrix world, Color color)
    {
        facets.Ball(world, new Vector3(0, 0.04f, 0), new Vector3(0.22f, 0.14f, 0.18f), color);
        facets.Ball(world, new Vector3(0.26f, 0.02f, 0.1f), new Vector3(0.11f, 0.08f, 0.1f), color);
    }
}
