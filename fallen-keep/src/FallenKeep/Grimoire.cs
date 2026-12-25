using Microsoft.Xna.Framework.Input;
using SampleKit;

namespace FallenKeep;

/// <summary>
/// What a knight learns on his way.
/// </summary>
public enum Lesson
{
    Strikes,
    Lock,
    NextFoe,
    Parry,
    Shield,
    Crouch,
    Stab,
    Souls,
    Fires
}

/// <summary>
/// Keeps the advice. Each one is shown when it is of use, until it is done once or read for some seconds, and stays in the pages.
/// </summary>
public sealed class Grimoire(IEnumerable<string>? known = null)
{
    public const int PageLines = 3;

    private const float ReadTime = 8;

    private readonly HashSet<Lesson> _known = [.. (known ?? []).Where(name => Enum.TryParse<Lesson>(name, out _)).Select(Enum.Parse<Lesson>)];
    private readonly Dictionary<Lesson, float> _times = [];
    private Lesson? _shown;

    // uses names, so that a new lesson between two others does not change the old files
    public IReadOnlyList<string> Known => [.. _known.Order().Select(lesson => lesson.ToString())];

    public static IReadOnlyList<(Lesson Lesson, string Title, string Text)> GetPages(bool hasPad)
    {
        return
        [
            (Lesson.Strikes, "Strikes",
                $"{(hasPad ? "RB" : "Click")}: quick, three in a row.\n" +
                $"{(hasPad ? "RT" : "Right click")}: heavy, slow, makes a soldier stagger.\nA strike out of a run leaps forward."),
            (Lesson.Lock, "Keep a foe in view", $"{(hasPad ? "Press the right stick" : KeyPositions.GetLabel(Keys.C))}: lock a foe, near or far.\nThe same again lets him go."),
            (Lesson.NextFoe, "Several foes", $"{(hasPad ? "Push the right stick" : "Move the mouse")} to a side while a foe is\nlocked: look at the next one there."),
            (Lesson.Parry, "Parry", $"{(hasPad ? "LB or LT" : KeyPositions.GetLabel(Keys.Q))}: just before a blade comes down.\nThe foe is open for two seconds: stab him."),
            (Lesson.Shield, "A shield",
                $"It stops the quick strikes from the front.\n{(hasPad ? "RT" : "Right click")}: a heavy strike tears it aside.\nThe foe is open then: stab him."),
            (Lesson.Crouch, "Come without a sound", $"{(hasPad ? "Press the left stick" : KeyPositions.GetLabel(Keys.X))}: crouch.\nA foe with his back turned does not hear it."),
            (Lesson.Stab, "The stab",
                $"A red pointer over a foe: his back is free, or he\nis open. {(hasPad ? "RB" : "Click")}: the sword goes through him.\nA boss never lets his back be taken."),
            (Lesson.Souls, "Souls", "Foes leave souls, which make the knight stronger\nat a fire. After a fall they wait in a green light,\nuntil the next fall."),
            (Lesson.Fires, "Fires", "A rest saves, heals and fills the drinks.\nThe foes come back too, but not the bosses.")
        ];
    }

    /// <summary>
    /// Tells if an advice is still of use, and counts it as shown until the next step.
    /// </summary>
    public bool Offer(Lesson lesson)
    {
        if (_known.Contains(lesson))
        {
            return false;
        }

        _shown = lesson;
        return true;
    }

    public void Learn(Lesson lesson)
    {
        _known.Add(lesson);
    }

    public void Step(float elapsed)
    {
        if (_shown is { } lesson && (_times[lesson] = _times.GetValueOrDefault(lesson) + elapsed) > ReadTime)
        {
            Learn(lesson);
        }

        _shown = null;
    }
}
