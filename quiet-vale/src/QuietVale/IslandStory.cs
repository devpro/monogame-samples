namespace QuietVale;

/// <summary>
/// Holds the words of Longnoon, and of the last evening of the tale.
/// </summary>
public static partial class Story
{
    public const string Amma = "Amma";
    public const string Bastian = "Bastian";
    public const string Ilo = "Ilo";
    public const string Solenne = "Solenne";
    public const string Pim = "Pim";

    /// <summary>
    /// Is the number of the words during which the last song is over, before somebody asks for it again.
    /// </summary>
    public const int SongIsOver = 7;

    public static IReadOnlyList<string> NoonWalks { get; } = ["Noon 1", "Noon 2", "Noon 3", "Noon 4", "Noon 5"];

    public static Talk SailSouth { get; } = Tell(TalkEnd.SailSouth,
        (Marrec, "Seven years, and the sails have no hole. And the tide is here, and I am on time, for once in my life."),
        (Rowan, "Neve. You have wanted to tell me something since the rain."),
        (Neve, "I have. Then I saw how Marrec steers, and I forgot every word."),
        (Marrec, "Hold on to something!"));

    public static Talk ArriveNoon { get; } = Tell(TalkEnd.Nothing,
        ("", "They sail for nine days. On the last three of them, the sun does not go down."),
        ("", "The island is green and gold, and so quiet that one can hear the light."),
        ("", "Nothing here has a long shadow. Nothing here has ever been late."));

    public static Talk MeetAmma { get; } = Tell(TalkEnd.MeetAmma,
        (Amma, "Good noon! That is what we say here. We used to have another word, for later in the day, but nobody has needed it."),
        (Rowan, "How long has it been noon?"),
        (Amma, "My peaches have been nearly ripe for forty years. They need one cool night. I need one cool night."),
        (Neve, "And who holds the sun up there?"),
        (Amma, "Solenne. She sang the first stone awake, long before anybody. All your songs are pieces of hers."),
        (Amma, "And she never sang the end. Every stone in the world stops at the same place, because she did."),
        (Rowan, "...So that is where it comes from."),
        (Amma, "Three dials keep the noon in its place. Turn the mirrors, until the light goes into the pale crystal. Then the dial sleeps, and the sun moves a little."));

    public static Talk ClosedStair { get; } = Tell(TalkEnd.Nothing,
        ("", "The air behind the gate is made of light. It is not hot. It is only very sure of itself."),
        (Neve, "The three dials first. One does not argue with noon."));

    public static Talk OpenStair { get; } = Tell(TalkEnd.OpenGate,
        ("", "For the first time in ages, the gate has a long shadow. It lies on the ground like a carpet."),
        (Neve, "Aldous could not stand the silence. Wend did not want to lose anybody again. The Captain never said goodbye."),
        (Rowan, "They all tried to stop something."),
        (Neve, "And she was the first one. I am not angry any more, Rowan. I only want to go home, and I want it to be evening."));

    public static Talk MeetSolenne { get; } = Tell(TalkEnd.StartFight,
        (Solenne, "You carry one of my children. It has grown."),
        (Rowan, "It wants to know how the song ends."),
        (Solenne, "It does not end. Look around you. Nobody is old here. Nobody goes home. It is the best moment of the best day."),
        (Neve, "There is a child on the beach who has never slept."),
        (Solenne, "Then the child has never woken up sad. Dance with me, or go."));

    public static Talk SolenneTruth { get; } = Tell(TalkEnd.ResumeFight,
        (Solenne, "Why is the light so red?"),
        (Rowan, "It is only late."),
        (Solenne, "I know what comes after. I sang it once, very softly. Everybody stood up and went away."),
        (Neve, "They went home, Solenne. They were humming."),
        (Solenne, "Nobody told me that."));

    public static Talk SolenneFarewell { get; } = Tell(TalkEnd.CalmSolenne,
        ("", "The great sword stands in the ground. It has a shadow now, and she looks at it for a long time."),
        (Solenne, "It was such a good song. If it is over, what do I have?"),
        (Neve, "A song that somebody can sing again tomorrow."),
        (Rowan, "I gave mine back once, at the well. I was sure that it was the end of me."),
        (Solenne, "And?"),
        (Rowan, "There was a morning. There was bread. It was burned."),
        (Solenne, "...I would like to see a morning. Sing the end for me. I have forgotten how to go down."));

    public static Talk LastEvening { get; } = Tell(TalkEnd.GoHome,
        ("", "Rowan puts a hand on the first stone, and Neve sings. It goes down, like a stair, and then it is over."),
        ("", "Nobody goes away. The sun touches the sea, and the sea does not mind."),
        (Solenne, "Oh. It has colors."),
        ("", "On the beach, Ilo has fallen asleep in the middle of a word. Bastian points at the sky with both hands: there is one star, then four, then too many."),
        (Neve, "Now. Before I find another reason."),
        (Neve, "Every evening, for six winters, I counted the ones who did not come home. Ten. It was always ten."),
        (Neve, "Since the snow, I count something else. The days that we walked. And today I lost count, and I was not even afraid."),
        (Rowan, "Is that what you wanted to tell me in the rain?"),
        (Neve, "In the rain it was shorter."),
        (Rowan, "How short?"),
        (Neve, "Stay."),
        ("", "The wind turns. It smells of salt, and a little of peaches."),
        (Rowan, "I told you to give my boots to Pim, if I did not wake up."),
        (Neve, "I remember."),
        (Rowan, "Pim cannot have them. I need them. We walk home together."));

    public static Talk ArriveFeast { get; } = Tell(TalkEnd.Nothing,
        ("", "One goes a long way to come back to a village. The road is shorter in that direction, and full of people."),
        ("", "Hild closed the inn. Tolla took the lift. Captain Marrec left the ship in good order, and ran down the hill, and was not late."),
        ("", "In Hearthmere, somebody has put tables around the well."));

    private static readonly Talk s_lastSong = Tell(TalkEnd.FinishTale,
        (Maud, "There you are. Sit. No, wait, stand up, let me look at you. ...Sit."),
        (Maud, "Six winters ago somebody opened their eyes and asked for soup. I thought: this one will stay a week."),
        (Rowan, "Is there soup?"),
        (Maud, "There is always soup."),
        ("", "Pim plays the first note, and it is the right one. Then Neve, and Brann too low, and Hild, and Tolla very softly, out of habit."),
        ("", "Wend knows the second verse. The Captain does not know any of it, and is the loudest. Osk whistles through his teeth, badly, on purpose."),
        ("", "It goes on for a long time. At the end it goes down, like a stair."),
        ("", "And then it is over."),
        (Pim, "Again!"));

    private static readonly Talk[] s_dials =
    [
        Tell(TalkEnd.Nothing,
            ("", "The light goes into the crystal, and stays there. High up, for the first time in ages, the sun takes one step."),
            (Rowan, "I have a shadow!"),
            (Neve, "It is very short."),
            (Rowan, "It is mine.")),
        Tell(TalkEnd.Nothing,
            ("", "The second dial sleeps. A bird stops in the middle of its song, looks at the sky, and begins to think of its nest."),
            (Neve, "Three in the afternoon, perhaps. I had forgotten how kind this hour is.")),
        Tell(TalkEnd.GiveDuet,
            ("", "The last dial sleeps. The light turns to honey, and all the palms have long arms on the sand."),
            (Rowan, "You are humming."),
            (Neve, "I am not."),
            (Rowan, "You are. It is the choir song. You have not sung it since that winter."),
            ("", "Neve opens her mouth to say no, and sings. It is a little rusty. Then it is not."),
            (Neve, "...When you play your Crescendo, I will sing with you. Somebody has to keep you in tune."))
    ];

    /// <summary>
    /// Gets what is said when a dial falls asleep, in the order in which they do.
    /// </summary>
    public static Talk GetDial(int index)
    {
        return s_dials[index];
    }

    private static (string Key, Talk Talk)? GetNoonRest(string shrine, Chapter chapter)
    {
        var isBeach = shrine == "Shrine of the beach";
        return chapter switch
        {
            Chapter.TheNoon or Chapter.TheStair when isBeach => ("Rest at noon", Tell(TalkEnd.Nothing,
                (Neve, "I cannot sleep. It is too bright, and it smells too good."),
                (Rowan, "You could tell me the thing from the ship."),
                (Neve, "Look, a crab."),
                (Rowan, "There is no crab."),
                (Neve, "It was very fast."))),
            Chapter.TheStair or Chapter.TheFirst when !isBeach => ("Rest before the first stone", Tell(TalkEnd.Nothing,
                (Rowan, "The Vale, the snow, the deep, the rain. And now this. Were you afraid?"),
                (Neve, "Every time. I counted."),
                (Rowan, "What do you count now?"),
                (Neve, "I will tell you when the sun goes down. That is a promise, so it has to go down."))),
            Chapter.TheFeast => ("Rest at home", Tell(TalkEnd.Nothing,
                (Neve, "Close your eyes. What do you hear?"),
                (Rowan, "Plates. Odo. The well."),
                (Neve, "And under it?"),
                (Rowan, "...I do not hear it any more. It just holds everything up."),
                (Neve, "That is how one knows that it is there."))),
            _ => null
        };
    }

    private static Talk GetNoonTalk(string name, Chapter chapter, Func<string, bool> has)
    {
        return name switch
        {
            Landmarks.Amma when !has(Tale.KnowsAmma) => MeetAmma,
            Landmarks.Amma when chapter >= Chapter.TheStair => Tell(TalkEnd.Nothing,
                (Amma, "It is getting late! Do you hear how good that sounds? Late!"),
                (Amma, "The gate is open for you, on the north side. Be kind to her. She only liked the party too much.")),
            Landmarks.Amma => Tell(TalkEnd.Nothing,
                (Amma, "One dial by the warm pools, to the east. One in the palms, to the west. One in my old garden, further north."),
                (Amma, "Follow the light. The last mirror that shines is the one to turn.")),
            Landmarks.Bastian when has(Tale.SunSword) => Tell(TalkEnd.Nothing,
                (Bastian, "I have a chair, a blanket, and a list of four hundred names. I only need the sky to cooperate.")),
            Landmarks.Bastian when has(Landmarks.LensChest) => Tell(TalkEnd.SetLens,
                (Bastian, "My big lens! With this I could count the hairs on a star. If I had a star."),
                (Bastian, "Keep the small one. Here, in the hilt of your sword. It gathers the light, and gives it back all at once.")),
            Landmarks.Bastian => Tell(TalkEnd.Nothing,
                (Bastian, "I study the stars. I have never seen one. My teacher had not seen one either, but she was sure of it."),
                (Bastian, "I lost my lens in the ruins, to the east of the old garden. The guards there do not care for science.")),
            Landmarks.Ilo when has(Tale.Blanket) => Tell(TalkEnd.Nothing,
                (Ilo, "I tried. I closed one eye. Then I wanted to see if it was still noon. It was.")),
            Landmarks.Ilo when has(Landmarks.BlanketChest) => Tell(TalkEnd.GiveBlanket,
                (Ilo, "My blanket! You found it! Is it for sleeping? What do you do, when you sleep?"),
                (Rowan, "Nothing. It is wonderful."),
                (Ilo, "I will practice. Take my shell. When you are tired, it makes the sound of the sea, and then you are less tired.")),
            Landmarks.Ilo => Tell(TalkEnd.Nothing,
                (Ilo, "I am seven, and nobody has ever told me to go to bed. I would like it, just once. I am so tired."),
                (Ilo, "I have a blanket. I left it in the palms, to the west, and then the sleepy ones came.")),
            Landmarks.BeachMarrec => Tell(TalkEnd.Nothing,
                (Marrec, "Take your time. I have seven years of practice."),
                (Marrec, "A tide that does not move, a sun that does not move. It is a terrible place for a sailor. I like it very much.")),
            _ => Tell(TalkEnd.Nothing,
                (Solenne, "Put your hand on the stone. It is warm. It was always warm."))
        };
    }

    /// <summary>
    /// Gets what everybody says on the last evening.
    /// </summary>
    private static Talk GetFeastTalk(string name, Chapter chapter)
    {
        var isOver = chapter == Chapter.TheLastSong;
        return name switch
        {
            Landmarks.Maud when isOver => Tell(TalkEnd.Nothing,
                (Maud, "Go to bed, both of you. Or do not. It will be morning anyway. It does that now.")),
            Landmarks.Maud => s_lastSong,
            Landmarks.Brann => Tell(TalkEnd.Nothing, ("Brann", "A lens in the hilt, crystal in the edge. Who touched my sword? ...It is good work. Do not tell them.")),
            Landmarks.Pim => Tell(TalkEnd.Nothing, (Pim, "I know the first note. I know it, I know it, I know it. Is it time yet?")),
            Landmarks.Osk => Tell(TalkEnd.Nothing,
                ("Osk", "They tell me that she went by, over the sea. That she whistled."),
                (Neve, "Badly. Like somebody who is nine."),
                ("Osk", "...That is her. I will do it tonight, in the last verse. I have been practicing on the birds.")),
            "Hild at the feast" => Tell(TalkEnd.Nothing,
                (Hild, "I brought the soup. Maud says that there was soup already. We looked at each other for a while, and now there are two soups.")),
            "Wend at the feast" => Tell(TalkEnd.Nothing,
                (Wend, "I left all the lamps on. Every one. If somebody walks up there tonight, they will think that it is a wedding.")),
            "Tolla at the feast" => Tell(TalkEnd.Nothing,
                (Tolla, "The Listener asked me to remember everything, and to tell it slowly. So: how many tables are there?")),
            "Odo at the feast" => Tell(TalkEnd.Nothing,
                (Odo, "I may talk with my mouth full. I lost my voice for two weeks. I have some words left over.")),
            "Morwen at the feast" => Tell(TalkEnd.Nothing,
                (Morwen, "It rained on the way. Two drops. I nearly wept.")),
            "Perrin at the feast" => Tell(TalkEnd.Nothing,
                (Perrin, "Ilo can sleep standing up. Look! Ilo! ...See?")),
            "Marrec at the feast" => Tell(TalkEnd.Nothing,
                (Marrec, "I leave in the morning. I have told everybody already, twice. You would not believe how good it feels.")),
            "Ilo at the feast" => Tell(TalkEnd.Nothing,
                ("", "Ilo is asleep, standing, with one hand in the bread."),
                (Neve, "Seven years. Let us whisper.")),
            "Solenne at the feast" => Tell(TalkEnd.Nothing,
                (Solenne, "I saw nine mornings, on the ship. No two were the same. Why did nobody tell me?"),
                (Solenne, "They will sing it to the end tonight, and then they will all go home. I think that I can bear it. Will you stand next to me?")),
            _ => Tell(TalkEnd.Nothing, (Neve, "Come. Everybody is waiting."))
        };
    }

    private static IReadOnlyList<Line> GetNoonBanter(string key)
    {
        return key switch
        {
            nameof(Place.WarmPools) => [new(Rowan, "The water is warm!"), new(Neve, "Boots, Rowan. Take them off first.")],
            nameof(Place.PalmGrove) => [new(Neve, "What kind of tree has all its leaves on its head?"), new(Rowan, "A tree with your hat.")],
            nameof(Place.OldGarden) => [new(Neve, "Forty years of nearly."), new(Rowan, "They smell ripe."), new(Neve, "Nearly.")],
            nameof(Place.FirstStone) => [new(Rowan, "I know this place. I have never been here.")],
            "First noon fight" => [new(Neve, "They dozed off in the sun, and forgot who they were. Get around the big shields!")],
            "Lens" => [new(Rowan, "Look, your nose is enormous."), new(Neve, "Give me that.")],
            "Blanket" => [new(Rowan, "A blanket. It has never been used.")],
            "Solenne" => [new(Neve, "She strikes in threes. One, two, three, then it is your turn!"), new(Neve, "When the light turns around her, walk with it!")],
            "Noon 1" => [new(Neve, "What time is it?"), new(Rowan, "Noon."), new(Neve, "And now?")],
            "Noon 2" => [new(Rowan, "So. On the ship, you wanted to..."), new(Neve, "What a beautiful rock.")],
            "Noon 3" => [new(Rowan, "Would you stay in one moment, if you could?"), new(Neve, "I tried. It was a sad one. I would not try it with a good one either.")],
            "Noon 4" => [new(Neve, "Pim would like it here."), new(Rowan, "Pim would like it for one day."), new(Neve, "It is one day.")],
            "Noon 5" => [new(Rowan, "Beautiful rock?"), new(Neve, "It was the first thing that I saw.")],
            _ => []
        };
    }
}
