namespace QuietVale;

/// <summary>
/// Holds the words of the White Road.
/// </summary>
public static partial class Story
{
    public const string Hild = "Hild";
    public const string Wend = "Wend";
    public const string Warden = "The Lamp Warden";
    public const string Flame = "A flame";

    public static IReadOnlyList<string> RoadWalks { get; } = ["Road 1", "Road 2", "Road 3", "Road 4", "Road 5"];

    public static Talk Leave { get; } = Tell(TalkEnd.Travel,
        (Maud, "The bread rose this morning. I burned it. It was the best bread of my life."),
        (Maud, "And look up, both of you. The first snow."),
        ("", "It falls slowly, on the well and on the roofs. Nobody in Hearthmere likes it, and nobody says so."),
        (Neve, "The lamps are out, up on the old road. I counted eleven last night. Tonight there are none."),
        (Rowan, "Somebody lit them, six winters ago. You found me under one of them."),
        (Maud, "A lamp needs a hand. If the hand is gone, go and see. The well will lend you the voices of its stones."),
        (Rowan, "I dream about that road. I would like to see it awake."));

    public static Talk Arrive { get; } = Tell(TalkEnd.Nothing,
        ("", "The White Road climbs between two mountains. The snow falls as if it had all the time in the world."),
        ("", "They pass eleven lamps. None of them burns."),
        ("", "Then there is a fire, and a smell of soup."));

    public static Talk MeetHild { get; } = Tell(TalkEnd.MeetHild,
        (Hild, "Come to the fire. You are the first ones to climb up here since the songs came home. We heard them, you know. I cried in the soup."),
        (Rowan, "Who puts out the lamps?"),
        (Hild, "The Warden. Tall, and all in ice. It walks from lamp to lamp, and closes them with two fingers."),
        (Hild, "Four great lamps hold this road. Light them, and the small ones follow, and the snow grows quiet. Your Ember can do that."),
        (Neve, "Did the lamps not have a keeper?"),
        (Hild, "Wend. My Wend. Six winters ago, in the great snow, there was somebody down on the road, with a child in their arms."),
        (Hild, "Wend took a light and went to meet them, lamp after lamp. I keep the soup warm. It is a habit."));

    public static Talk TakeGale { get; } = Tell(TalkEnd.Nothing,
        (Rowan, "This one does not sing. It whistles."),
        (Neve, "Gale. Travelers left it here, to turn the snow away from the road. It throws back whatever comes too near."),
        (Rowan, "Lis could whistle like that."),
        (Neve, "...Yes. Exactly like that."));

    public static Talk ClosedPass { get; } = Tell(TalkEnd.Nothing,
        (Neve, "Ice, as thick as a house. It will not melt before the four great lamps burn."));

    public static Talk OpenPass { get; } = Tell(TalkEnd.OpenGate,
        ("", "Behind them, four lights climb the mountain. The ice of the pass begins to drip."),
        (Neve, "I know what it is like, to count the ones who did not come back."),
        (Rowan, "And I am the one who did. Let me go first."));

    public static Talk MeetWarden { get; } = Tell(TalkEnd.StartFight,
        (Warden, "Go down. There is nothing up here but snow."),
        (Rowan, "Wend? Hild keeps the soup warm."),
        (Warden, "That name froze. I put out the lamps, so that nobody follows them. And you light them again."),
        (Rowan, "Because one of them..."),
        (Warden, "A lamp is a promise. I will not make it any more. Go down, or stay here with the others."));

    public static Talk WardenTruth { get; } = Tell(TalkEnd.DarkenLamps,
        (Rowan, "Wend! The hollow in the snow, under the last lamp. It was me."),
        (Warden, "The wind says such things. It has many voices. I learned not to listen."),
        (Neve, "It is too cold in there, Rowan. You are only a voice."),
        ("", "The Warden closes two fingers, and the three lamps of the summit go out."),
        (Neve, "The dark protects the Warden. Light the lamps again, all three!"));

    public static Talk WardenFarewell { get; } = Tell(TalkEnd.FreeWarden,
        ("", "The ice breaks. Inside, there is an old coat, and a tired face."),
        (Wend, "There is light in my eyes. ...Who are you?"),
        (Rowan, "I was under your last lamp, six winters ago. A woman called Maud saw it burn from her window, and came to look."),
        (Wend, "There was only a hollow in the snow. The size of a child."),
        (Rowan, "She had carried me home. I was eating soup. I have had six winters, Wend, because you lit a lamp."),
        (Wend, "...Soup. Hild will be furious."),
        (Neve, "Hild left the window open."),
        (Wend, "One lamp is still dark, the high one, behind me. My hands are too cold. Would you?"));

    public static Talk LightHighLamp { get; } = Tell(TalkEnd.FinishRoad,
        ("", "Rowan holds the Ember to the wick. Nothing. Then a small flame, which stands up and looks around."),
        ("", "Below, the lamps answer, one after the other: down to the inn, down to the wood, down to a well that sings."),
        (Wend, "One sees all of them from here. I forgot."),
        (Rowan, "I always counted eleven. This one is the twelfth."),
        (Neve, "Twelve. Like us."),
        ("", "It still snows. But now it is only snow."));

    private static readonly Talk[] s_lamps =
    [
        Tell(TalkEnd.Nothing,
            (Flame, "If you see this light, walk to it. I am at the next lamp, and I am coming down to you. Wend."),
            (Neve, "The keeper left words in the flames.")),
        Tell(TalkEnd.Nothing,
            (Flame, "Somebody carries a child down there. They fall, and they get up. Hold on. I light as fast as I can."),
            (Neve, "A child. In the great snow."),
            (Rowan, "...On my road.")),
        Tell(TalkEnd.Nothing,
            (Flame, "The last lamp burns. Under it there is a hollow in the snow, the size of a child. And steps that go away, with empty arms."),
            (Rowan, "Neve. That is where Maud found me."),
            (Neve, "She was there first. Wend came after, and saw nobody.")),
        Tell(TalkEnd.Nothing,
            (Flame, "I told them to walk to the light, and they did. No more lamps. Nobody will walk into the snow for me again."),
            (Rowan, "Wend thinks that I died."),
            (Neve, "Then somebody should go up there and say hello."))
    ];

    /// <summary>
    /// Gets what a great lamp remembers. The words follow the order in which the lamps are lit.
    /// </summary>
    public static Talk GetLamp(int index)
    {
        return s_lamps[index];
    }

    private static (string Key, Talk Talk)? GetRoadRest(string shrine, Chapter chapter)
    {
        var isInn = shrine == "Shrine of the inn";
        return chapter switch
        {
            Chapter.TheThaw when isInn => ("Rest after the snow", Tell(TalkEnd.Nothing,
                (Neve, "You slept without a dream. I watched."),
                (Rowan, "There was snow. But somebody was coming through it, with a light."),
                (Neve, "That is a good one. Keep it."))),
            Chapter.TheLamps or Chapter.ThePass when isInn => ("Rest at the inn", Tell(TalkEnd.Nothing,
                (Neve, "Listen to the snow."),
                (Rowan, "I hear nothing."),
                (Neve, "That was what I was afraid of, for six winters. But it is not the same nothing, is it? This one is only quiet."))),
            Chapter.ThePass or Chapter.TheWarden when !isInn => ("Rest before the high lamp", Tell(TalkEnd.Nothing,
                (Rowan, "Two people came out for me that night. Three, with Maud. And I was asleep the whole time."),
                (Neve, "You were eight. Or nine. We never knew."),
                (Rowan, "What does one say to somebody like that?"),
                (Neve, "In your place, I would say thank you. Loudly. It is windy up there."))),
            _ => null
        };
    }

    private static Talk GetRoadTalk(string name, Chapter chapter, Func<string, bool> has)
    {
        return name switch
        {
            Landmarks.Hild when chapter == Chapter.TheThaw => Tell(TalkEnd.Nothing,
                (Hild, "Six winters. And the first words were: is there any salt in this?"),
                (Hild, "I laughed so much that I had to sit down.")),
            Landmarks.Hild when chapter is Chapter.ThePass or Chapter.TheWarden => Tell(TalkEnd.Nothing,
                (Hild, "I see all four of them from the window. It has not looked like this since..."),
                (Rowan, "Hild. The Warden and Wend..."),
                (Hild, "I know, child. Who else would know every lamp by heart? Go up. And take care of those cold hands.")),
            Landmarks.Hild when has(Tale.KnowsHild) => Tell(TalkEnd.Nothing,
                (Hild, "The great lamps: one at the bend, one on the lake, one in the old camp to the west, and one in the hollow under the pines."),
                (Hild, "Look out for the ones who carry a shield. Get around them, or shake them.")),
            Landmarks.Hild => MeetHild,
            Landmarks.Wend => Tell(TalkEnd.Nothing,
                (Wend, "The oil of the lamps comes from under the mountain, from the old galleries. So do your stones."),
                (Wend, "At night I put my ear to the rock. Since your songs came home, something down there hums them back."),
                (Rowan, "An echo?"),
                (Wend, "An echo does not practice.")),
            Landmarks.Keeper => Tell(TalkEnd.Nothing, (Wend, "Go on. It is only a lamp. That is what I used to tell myself, too.")),
            Landmarks.Juna when has(Tale.Bell) => Tell(TalkEnd.Nothing,
                ("Juna", "There was one letter without a name. It said: to whoever lights the lamps. I think that you should not open it before spring.")),
            Landmarks.Juna when has(Landmarks.CampChest) => Tell(TalkEnd.GiveLetters,
                ("Juna", "My letters! A whole winter of them. Do you know how many people think that nobody writes to them?"),
                ("Juna", "Take the bell of my sled. When it rings, a good shield rises sooner.")),
            Landmarks.Juna => Tell(TalkEnd.Nothing,
                ("Juna", "I carry letters over the pass. I did, until the camp. We ran, and I left the chest there, to the west."),
                ("Juna", "The ones who came out of the snow did not want the letters. They only stood there and looked at them.")),
            Landmarks.Corin when has(Landmarks.LakeChest) => Tell(TalkEnd.Nothing,
                ("Corin", "You wear them well. Lean into it. The ice helps those who do not argue.")),
            _ => Tell(TalkEnd.Nothing,
                ("Corin", "Careful, the lake glides. One does not walk on it, one makes proposals to it."),
                ("Corin", "My skates are in a chest, on the far side. I am too old to fall. Take them, if you get there."))
        };
    }

    private static IReadOnlyList<Line> GetRoadBanter(string key)
    {
        return key switch
        {
            nameof(Place.GlassLake) => [new(Neve, "I can swim, a little. I cannot skate at all."), new(Rowan, "Hold my arm."), new(Neve, "Then we both fall.")],
            nameof(Place.LostCamp) => [new(Rowan, "They left in the middle of a meal."), new(Neve, "Do not eat it.")],
            nameof(Place.BowedPines) => [new(Neve, "Look how they bend. It is only the snow on their backs."), new(Rowan, "I know the feeling.")],
            nameof(Place.HighLamp) => [new(Rowan, "Somebody waits up there.")],
            "First snow fight" => [new(Neve, "The cold took these ones. Watch the shields: go around, or let a spell shake them.")],
            "Skates" => [new(Rowan, "Skates! They nearly fit."), new(Neve, "Please do not race me.")],
            "Letters" => [new(Rowan, "Letters. Hundreds of them. Juna will want these.")],
            "Road 1" => [new(Neve, "Is it like in the dream?"), new(Rowan, "In the dream, nobody talks. This is better.")],
            "Road 2" => [new(Rowan, "Your nose is red."), new(Neve, "Yours is blue. I win.")],
            "Road 3" => [new(Neve, "Pim asked me to bring back some snow."), new(Rowan, "There will be plenty at home."), new(Neve, "Pim wants the good one.")],
            "Road 4" => [new(Rowan, "I left footprints. Look. All the way back to the inn."), new(Neve, "Two rows of them.")],
            "Road 5" => [new(Neve, "I said that it would not snow before the new moon."), new(Rowan, "You did say that you are wrong about the weather.")],
            _ => []
        };
    }
}
