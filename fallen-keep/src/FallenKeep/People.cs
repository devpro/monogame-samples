using Microsoft.Xna.Framework;

namespace FallenKeep;

/// <summary>
/// Those who do not fight the knight.
/// </summary>
public enum Friend
{
    Wanderer,
    Smith,
    Vow
}

/// <summary>
/// A friend and the place where he stands.
/// </summary>
/// <param name="ShortName">The name in the advice at the bottom of the screen.</param>
public sealed record Person(Friend Friend, string Name, string ShortName, Vector2 Place, float Heading);

/// <summary>
/// Lists the friends on the way.
/// </summary>
public static class People
{
    private const float Reach = 2.4f;
    private const float Notice = 5;

    public static IReadOnlyList<Person> All { get; } =
    [
        // stands at the first fires, and looks at the one who comes
        new(Friend.Wanderer, "Osric the Wanderer", "Osric", new Vector2(-10.5f, 195), -0.25f),
        new(Friend.Smith, "Brannoc the Smith", "Brannoc", new Vector2(5, 11), -0.5f),
        // waits at the quiet fire of the chapel, because the patrols of the road would stop each talk
        new(Friend.Vow, "Ser Edric of the Rose", "Ser Edric", new Vector2(-14, 126), 1.2f)
    ];

    /// <summary>
    /// Turns a friend slowly to the knight who comes near, and back when he leaves.
    /// </summary>
    /// <param name="heading">Where he looks now.</param>
    public static float Turn(Person person, float heading, Vector2 knight, float elapsed)
    {
        var way = knight - person.Place;
        var goal = way.Length() < Notice ? MathF.Atan2(way.X, way.Y) : person.Heading;
        return heading + (MathHelper.WrapAngle(goal - heading) * (1 - MathF.Exp(-elapsed * 1.8f)));
    }

    public static Person? FindNear(Vector2 place)
    {
        return All.FirstOrDefault(person => Vector2.Distance(person.Place, place) < Reach);
    }
}
