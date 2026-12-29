using Microsoft.Xna.Framework;

namespace LanternSky;

public enum RegionKind
{
    Sea,
    Canyon,
    Rain,
    Blossom,
    Snow,
    Night,
    Ember,
    Clouds
}

public enum BossKind
{
    None,

    /// <summary>Knots of the dark that turn around a lantern.</summary>
    Nest,

    /// <summary>A long body that swims through the air, with bright hearts along it.</summary>
    Serpent,

    /// <summary>A copy of the ship that is many times larger.</summary>
    Giant
}

/// <summary>
/// A lantern of a region, before it stands on its ground.
/// </summary>
/// <param name="Place">Where the tower stands.</param>
/// <param name="Copies">How many dark copies of the ship fly around it.</param>
/// <param name="Line">What the ship tells once it burns.</param>
/// <param name="Wardens">How many slow and strong ones stay with them.</param>
/// <param name="Thieves">How many flee with a part of its flame.</param>
/// <param name="Boss">Who holds it, if it is more than a guard.</param>
/// <param name="Errand">What it needs before it can burn.</param>
public sealed record LanternPlan(Vector2 Place, int Copies, string Line, int Wardens = 0, int Thieves = 0, BossKind Boss = BossKind.None, ErrandKind Errand = ErrandKind.None);

/// <summary>
/// One of the lands of the tale.
/// </summary>
public sealed record Region(RegionKind Kind, string Name, IReadOnlyList<string> Opening, IReadOnlyList<LanternPlan> Lanterns)
{
    public static IReadOnlyList<Region> All { get; } =
    [
        new(RegionKind.Sea, "The Still Sea",
            [
                "Once, tall lanterns lit the way between the islands of the sky.",
                "Then came the Hush, and they went out one after the other.",
                "One old ship still flies. It remembers how to carry light."
            ],
            [
                new(new Vector2(-260, -900), 0, "The first lantern burns. Somewhere, a harbour finds its boats again."),
                new(new Vector2(1050, -1350), 3, "The Hush does not like the light. Good."),
                new(new Vector2(-1250, -420), 1, "It stole a flame and ran. It was not fast enough.", Thieves: 1)
            ]),
        new(RegionKind.Canyon, "Ochre Reach",
            [
                "The river cut this land, and the wind polished it.",
                "Pilots raced through it once, from ring to ring."
            ],
            [
                new(new Vector2(420, -1000), 0, "The stones keep the warmth of the day. Now they keep a light too.", Errand: ErrandKind.Race),
                new(new Vector2(-980, -1150), 3, "Far below, a bell answers.", Wardens: 1),
                new(new Vector2(-1150, 520), 0, "The canyon glows from end to end.", Errand: ErrandKind.Race)
            ]),
        new(RegionKind.Rain, "The Green Pillars",
            [
                "It has rained here for so long that the rocks grew trees.",
                "A few old fires still burn. Carry one, before the rain puts it out."
            ],
            [
                new(new Vector2(-380, -980), 0, "The rain turns to gold around the light.", Errand: ErrandKind.Carry),
                new(new Vector2(960, -760), 2, "A ferry leaves the bank, and then another one.", Wardens: 2),
                new(new Vector2(-1180, 380), 2, "The rain goes on. Nobody minds it any more.", Errand: ErrandKind.Carry)
            ]),
        new(RegionKind.Blossom, "Petal Vale",
            [
                "Spring never left this valley. It only forgot who to bloom for.",
                "The Hush sent only thieves here. The small lights wait for a friend."
            ],
            [
                new(new Vector2(320, -1050), 0, "The petals dance around the lantern like moths.", Errand: ErrandKind.Gather),
                new(new Vector2(-1050, -760), 0, "Somebody hangs a paper lamp in a tree.", Thieves: 3),
                new(new Vector2(1180, 260), 0, "Tonight there is a feast in the valley.", Errand: ErrandKind.Gather)
            ]),
        new(RegionKind.Snow, "The White Shoulder",
            [
                "Up here the air is thin, and the night comes early.",
                "A bird of light still knows the way. It does not dare to fly alone."
            ],
            [
                new(new Vector2(-520, -1050), 0, "Light on the snow, for the first time in a hundred winters.", Errand: ErrandKind.Escort),
                new(new Vector2(1000, -720), 4, "The green fires in the sky dance a little lower.", Wardens: 1),
                new(new Vector2(780, 900), 2, "From this height, the dark has fewer places to hide.", Errand: ErrandKind.Escort)
            ]),
        new(RegionKind.Night, "The Glimmer Fen",
            [
                "No sun ever came to this place, so it learned to shine by itself.",
                "Something long moves between the stars. It ate the lights one by one."
            ],
            [
                new(new Vector2(420, -920), 0, "The fen answers the lantern, blue for gold.", Errand: ErrandKind.Wake),
                new(new Vector2(-1080, -640), 2, "The moon comes a little closer to look.", Errand: ErrandKind.Wake),
                new(new Vector2(-260, -1900), 0, "The long one is gone. All its lights fly home.", Boss: BossKind.Serpent)
            ]),
        new(RegionKind.Ember, "The Ember Crown",
            [
                "The earth keeps its own lanterns here, and they burn too well.",
                "The Hush looked at the small ship, and built one of its own. A large one."
            ],
            [
                new(new Vector2(-440, -940), 0, "A light that warms and does not burn. The mountain is surprised.", Errand: ErrandKind.Hold),
                new(new Vector2(1060, -620), 2, "Two sparks, home again.", Thieves: 2),
                new(new Vector2(200, -1950), 0, "It had the shape of the ship, but nothing to carry.", Boss: BossKind.Giant)
            ]),
        new(RegionKind.Clouds, "Above the Weather",
            [
                "The last lantern stands over the clouds.",
                "The Hush made its nest around it. It is afraid of one small ship."
            ],
            [
                new(new Vector2(0, -1300), 0, "The great lantern burns. The Hush is only a quiet night again.", Boss: BossKind.Nest)
            ])
    ];
}
