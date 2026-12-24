namespace QuietVale;

/// <summary>
/// Holds the words of the Old Galleries.
/// </summary>
public static partial class Story
{
    public const string Tolla = "Tolla";
    public const string Odo = "Odo";
    public const string Listener = "The Listener";
    public const string Kept = "A kept voice";

    public static IReadOnlyList<string> DeepWalks { get; } = ["Deep 1", "Deep 2", "Deep 3", "Deep 4", "Deep 5"];

    public static Talk GoDown { get; } = Tell(TalkEnd.Descend,
        (Wend, "The oil of the lamps comes from under the mountain, from the old galleries. So do your stones."),
        (Wend, "At night I put my ear to the rock. Since your songs came home, something down there hums them back."),
        (Rowan, "An echo?"),
        (Wend, "An echo does not practice. It begins, it goes along, and it stops. Always at the same place."),
        (Rowan, "...I know that place."),
        (Neve, "You stop there too. Every time."),
        (Wend, "There is a lift behind the inn. It goes down. Most days, it also goes up."));

    public static Talk ArriveDeep { get; } = Tell(TalkEnd.Nothing,
        ("", "The lift goes down for as long as it takes to be afraid, and then to be bored."),
        ("", "No wind, no snow. Far above, small lights hang under the rock. They are worms, and they look like stars."),
        ("", "Then, very far away, somebody hums."));

    public static Talk MeetTolla { get; } = Tell(TalkEnd.MeetTolla,
        (Tolla, "Softly! Do not shout down here. It keeps what you say."),
        (Rowan, "Who does?"),
        (Tolla, "We call it the Listener. Since the songs came home, it hums. It is not even bad. But it always stops, and then it comes up to look for the rest."),
        (Tolla, "Last week it kept the voice of Odo. All of it. Odo only went down to sing at lunch."),
        (Tolla, "There are three crystal bells. The first miners made them, to talk with the deep. Touch a bell, listen, and play the same notes on the crystals around it."),
        (Tolla, "When the three of them ring, the lower door opens. Then you can tell it to be quiet."),
        (Neve, "Or how the song ends."));

    public static Talk TakeChime { get; } = Tell(TalkEnd.Nothing,
        (Neve, "Listen to this one. It says everything twice."),
        (Rowan, "Everything?"),
        (Neve, "Chime. Strike once, and it rings twice."));

    public static Talk ClosedDoor { get; } = Tell(TalkEnd.Nothing,
        (Neve, "No lock, and no handle. Tolla said it: three bells."));

    public static Talk OpenDoor { get; } = Tell(TalkEnd.OpenGate,
        ("", "The three bells ring together, very low. The door listens, and gives way."),
        (Rowan, "It heard the song through my stone. Six winters of me, humming on the way to the well."),
        (Neve, "And you never knew the end. So it does not know it either."),
        (Rowan, "I know it now. You told me, on the way home."));

    public static Talk MeetListener { get; } = Tell(TalkEnd.StartFight,
        (Listener, "Mine still sings."),
        (Rowan, "That is my voice. And my face."),
        (Listener, "I do not know what comes after it."),
        (Neve, "You said that to me, in the wood."),
        (Listener, "What comes after it. What comes after it. What comes after it!"));

    public static Talk ListenerTruth { get; } = Tell(TalkEnd.Split,
        (Rowan, "Wait! I can tell you what comes after it."),
        (Listener, "Wait. Wait. Wait."),
        ("", "The Listener takes a step aside, and also stays where it was. Now there are three of them."),
        (Neve, "Two of them are only reflections. Break them first!"));

    public static Talk ListenerFarewell { get; } = Tell(TalkEnd.CalmListener,
        ("", "The crystal cracks, and does not fall. It sits down, like somebody who is tired of a question."),
        (Listener, "It was very quiet, down here. Then somebody sang."),
        (Rowan, "How long did you wait for the rest?"),
        (Listener, "I do not count. I only listen."),
        (Neve, "Nobody finishes a song for the one who listens behind the wall."),
        (Rowan, "Then we finish it now. It goes down, like a stair, and then it is over."));

    public static Talk LastVerse { get; } = Tell(TalkEnd.FinishDeep,
        ("", "Four notes, going down. The Listener waits for what comes after them. Nothing does. Nothing has to."),
        (Listener, "...Oh."),
        (Listener, "It is a song to go home."),
        ("", "And all that it ever kept goes home: a song for lunch, a loose step, ten thousand good mornings, up through the rock and out into the snow."),
        ("", "Far away, in a wood, Osk hears somebody whistle. This time it is not a bird."),
        (Rowan, "Will you be lonely now?"),
        (Listener, "Will you come back, and sing the next one?"),
        (Neve, "There is always a next one."));

    private static readonly Talk[] s_bells =
    [
        Tell(TalkEnd.Nothing,
            (Kept, "Mind the ladder, the third step is loose. Mind the ladder, the third step..."),
            (Neve, "Somebody said that once, a long time ago."),
            (Rowan, "It keeps words as Maud keeps buttons.")),
        Tell(TalkEnd.Nothing,
            (Kept, "Mine still sings."),
            (Rowan, "That is me. I said that to Maud, by the well."),
            (Neve, "It hears what your stone hears. It has listened to you for six winters, Rowan.")),
        Tell(TalkEnd.Nothing,
            ("", "No words, this time. A whistle through the teeth, proud and a little too loud."),
            (Neve, "Lis. That is the last verse. That is the day when he let her."),
            (Rowan, "It kept her."),
            (Neve, "Everybody else forgot how it sounded. Even me."))
    ];

    /// <summary>
    /// Gets what is heard when a bell rings, in the order in which they ring.
    /// </summary>
    public static Talk GetBell(int index)
    {
        return s_bells[index];
    }

    private static (string Key, Talk Talk)? GetDeepRest(string shrine, Chapter chapter)
    {
        var isCamp = shrine == "Shrine of the camp";
        return chapter switch
        {
            Chapter.TheChorus when isCamp => ("Rest after the song", Tell(TalkEnd.Nothing,
                (Rowan, "It is humming again. Do you hear?"),
                (Neve, "The whole song. Then a pause. Then the whole song."),
                (Rowan, "The pause is the best part."))),
            Chapter.TheDeep or Chapter.TheDoor when isCamp => ("Rest at the camp", Tell(TalkEnd.Nothing,
                (Rowan, "You are whispering."),
                (Neve, "I have one voice. I would like to keep it."),
                (Rowan, "What would you want it to remember, if it took one word?"),
                (Neve, "Not onions."))),
            Chapter.TheDoor or Chapter.TheListener when !isCamp => ("Rest before the heart", Tell(TalkEnd.Nothing,
                (Neve, "Aldous took songs, because he could not stand the silence. This one does the same."),
                (Rowan, "Aldous knew what he was missing."),
                (Neve, "And Wend put out the lights, not to lose anybody again. Do you notice something about the people we fight?"),
                (Rowan, "They all wait for somebody to come."))),
            _ => null
        };
    }

    private static Talk GetDeepTalk(string name, Chapter chapter, Func<string, bool> has)
    {
        return name switch
        {
            Landmarks.Tolla when chapter == Chapter.TheChorus => Tell(TalkEnd.Nothing,
                (Tolla, "We say good morning to it now. It says good morning back, in forty voices."),
                (Tolla, "Not all the voices found their way, though. Some of them followed the river down there. It comes out in a harbour, where it always rains.")),
            Landmarks.Tolla when has(Tale.KnowsTolla) => Tell(TalkEnd.Nothing,
                (Tolla, "One bell in the old workings, one by the still water, one in the shaft that whistles."),
                (Tolla, "Take your time. A bell never gets angry. If you are wrong, it plays again, and it shows you the colors.")),
            Landmarks.Tolla => MeetTolla,
            Landmarks.Odo when chapter == Chapter.TheChorus => Tell(TalkEnd.Nothing,
                (Odo, "My first word was: ouch. I had waited two weeks for it, and then I hit my thumb.")),
            Landmarks.Odo when has(Tale.TunedSword) => Tell(TalkEnd.Nothing,
                ("", "Odo eats a very old sandwich, and nods at the sword.")),
            Landmarks.Odo when has(Landmarks.WorkingsChest) => Tell(TalkEnd.TuneSword,
                ("", "Odo opens the lunch box, looks at the sandwich, and nearly cries without a sound."),
                ("", "Then Odo takes the sword, taps it with a small hammer, listens, and taps once more. The blade answers.")),
            Landmarks.Odo => Tell(TalkEnd.Nothing,
                ("", "Odo opens a mouth, and closes it again. Then a drawing, in the dust: a box, a sandwich, and the old workings."),
                (Neve, "It took your voice, and you miss your lunch?"),
                ("", "Odo nods, very seriously.")),
            _ when chapter == Chapter.TheChorus => Tell(TalkEnd.Nothing,
                ("Sefa", "I wrote for eleven years that crystals cannot learn. I will need a new book.")),
            _ => Tell(TalkEnd.Nothing,
                ("Sefa", "The stones grow here, like onions. A song goes in, and goes around, and never finds the door."),
                (Neve, "Why did it have to be onions."),
                ("Sefa", "There is a new one in the shaft that whistles. It says everything twice. Take it, please. I cannot sleep."))
        };
    }

    private static IReadOnlyList<Line> GetDeepBanter(string key)
    {
        return key switch
        {
            nameof(Place.OldWorkings) => [new(Rowan, "They dug all of this by hand."), new(Neve, "And they sang. One digs in time, or one digs on a foot.")],
            nameof(Place.StillWater) => [new(Neve, "No fish, no wind. It has never moved."), new(Rowan, "Do not swim, please.")],
            nameof(Place.WhistlingShaft) => [new(Neve, "Did you hear that?"), new(Rowan, "The air, in the shaft."), new(Neve, "...Yes. The air.")],
            nameof(Place.Heart) => [new(Rowan, "It stopped humming.")],
            "First deep fight" => [new(Neve, "They answered it, and never came back."), new(Neve, "Mind the violet ones: they step behind you.")],
            "Listener" => [new(Neve, "It does what you do! Strike, then step away.")],
            "Lunch" => [new(Rowan, "A lunch box. It is still warm. How is it still warm?")],
            "Deep 1" => [new(Rowan, "Are you all right? You are counting."), new(Neve, "Lights. There are more of them than of us. I find that I like it.")],
            "Deep 2" => [new(Neve, "If you were a stone, what would you sing?"), new(Rowan, "I was one, nearly."), new(Neve, "That is not an answer. It is a good one.")],
            "Deep 3" => [new(Rowan, "There it is again. It stopped."), new(Neve, "And you took a breath, to go on. Did you notice?")],
            "Deep 4" => [new(Neve, "Pim would lick the crystals."), new(Rowan, "..."), new(Neve, "You licked one."), new(Rowan, "Salt.")],
            "Deep 5" => [new(Rowan, "Hild gave me soup for the road. I gave it to Wend."), new(Neve, "And?"), new(Rowan, "There was no salt in it.")],
            _ => []
        };
    }
}
