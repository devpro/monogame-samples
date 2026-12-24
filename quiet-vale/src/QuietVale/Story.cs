namespace QuietVale;

public enum Chapter
{
    TheQuiet,
    TheSongs,
    TheGate,
    TheChoirmaster,
    TheWayHome,
    TheEnd,
    TheLamps,
    ThePass,
    TheWarden,
    TheLastLamp,
    TheThaw,
    TheDeep,
    TheDoor,
    TheListener,
    TheVerse,
    TheChorus,
    TheRain,
    TheChain,
    TheCaptain,
    TheTide,
    TheSail,
    TheNoon,
    TheStair,
    TheFirst,
    TheEvening,
    TheFeast,
    TheLastSong
}

public sealed record Line(string Speaker, string Text);

/// <summary>
/// What happens at the end of a talk.
/// </summary>
public enum TalkEnd
{
    Nothing,
    NeveJoins,
    OpenGate,
    StartFight,
    ResumeFight,
    FreeSongs,
    GiveSong,
    Finish,
    Sharpen,
    LearnTune,
    TakeCandle,
    LightCandle,
    ThankRowan,
    Travel,
    MeetHild,
    DarkenLamps,
    FreeWarden,
    FinishRoad,
    GiveLetters,
    Descend,
    MeetTolla,
    Split,
    CalmListener,
    FinishDeep,
    TuneSword,
    Sail,
    MeetMorwen,
    GiveVoice,
    GiveBoat,
    CalmCaptain,
    FinishRain,
    SailSouth,
    MeetAmma,
    GiveDuet,
    SetLens,
    GiveBlanket,
    CalmSolenne,
    GoHome,
    FinishTale
}

public sealed record Talk(IReadOnlyList<Line> Lines, TalkEnd End = TalkEnd.Nothing);

/// <summary>
/// Every word of the tale.
/// </summary>
public static partial class Story
{
    public const string Rowan = "Rowan";
    public const string Neve = "Neve";
    public const string Maud = "Maud";
    public const string Aldous = "The Choirmaster";
    public const string Echo = "An echo";

    /// <summary>
    /// Gets the talks of a calm walk, in their order.
    /// </summary>
    public static IReadOnlyList<string> Walks { get; } = ["Walk 1", "Walk 2", "Walk 3", "Walk 4", "Walk 5", "Walk 6"];

    public static IReadOnlyList<string> HomeWalks { get; } = ["Home 1", "Home 2"];

    public static Talk Opening { get; } = Tell(TalkEnd.Nothing,
        ("", "In the Vale, the stones sing. Low and warm, under the doors and under the fields, all day and all year."),
        ("", "Nobody hears the song any more. One only hears it stop."),
        ("", "It stopped last night."));

    public static Talk MeetMaud { get; } = Tell(TalkEnd.NeveJoins,
        (Maud, "Rowan. It woke you too, then. The well stone went quiet at midnight."),
        (Maud, "The babies cry. The bread does not rise. It is strange, all that a song holds up."),
        (Rowan, "Mine still sings."),
        (Maud, "So it does. It was singing the morning we found you in the snow, too. Six winters ago, and I still have no answer."),
        (Neve, "The wood and the pond had stones of their own. If somebody left them there, we can bring their songs home."),
        (Neve, "I learned the stones as a child. I would like to hear one again. I am coming with you, Rowan."),
        (Maud, "Then go together. And keep to the light: the ones who walk out there have no voice left."));

    public static Talk TakeFrost { get; } = Tell(TalkEnd.Nothing,
        (Neve, "This is where he taught us. Twelve places in the ring, one for each voice."),
        (Rowan, "Us?"),
        (Neve, "The choir of the Vale. I went home early that winter. I was the only one who did."),
        (Rowan, "What happened to the others?"),
        (Neve, "The winter happened. That is what we say here, and then we talk about the weather."),
        (Neve, "...That empty place is mine. Take the stone, Rowan. It should not be alone here."));

    public static Talk TakeDawn { get; } = Tell(TalkEnd.Nothing,
        (Neve, "Listen. It is a lullaby."),
        (Rowan, "Somebody dug here. A bigger stone is gone, and this one was left behind."),
        (Neve, "One does not steal a lullaby. Perhaps he could not."),
        (Rowan, "He?"),
        (Neve, "I hope that I am wrong."));

    public static Talk ClosedGate { get; } = Tell(TalkEnd.Nothing,
        (Neve, "The gate is held by silence. One voice will not open it. Three might."));

    public static Talk OpenGate { get; } = Tell(TalkEnd.OpenGate,
        (Neve, "Three songs. Let them sing together."),
        (Neve, "For six winters I told everybody that Aldous was dead. It was easier than wondering why nobody buried him."),
        (Rowan, "You do not have to come."),
        (Neve, "I went home early once. Never again."));

    public static Talk MeetAldous { get; } = Tell(TalkEnd.StartFight,
        (Aldous, "Neve. You are late for practice."),
        (Neve, "Master Aldous. Give them back."),
        (Aldous, "And you brought my first voice home. How tall you are now, Rowan."),
        (Rowan, "I do not know you."),
        (Aldous, "No. I asked the stone to be kind."));

    public static Talk Truth { get; } = Tell(TalkEnd.ResumeFight,
        (Aldous, "That winter took eleven children, Rowan. Count the graves in this yard."),
        (Rowan, "...Ten."),
        (Aldous, "One small song, from one small stone. And one pair of eyes opened again, in the snow."),
        (Neve, "Rowan..."),
        (Aldous, "It worked. So I need ten more. Do not tell me that it is wrong. Tell me that you would have stopped at one."));

    public static Talk LightCandle { get; } = Tell(TalkEnd.LightCandle,
        ("", "The name is cut small, by a hand that shook. Lis. Nine winters."),
        (Neve, "Lis could whistle through her teeth. He let her do it in the last verse, once, and she was proud for a week."),
        ("", "Rowan lights the candle. There is no wind. The flame stands very straight."),
        (Rowan, "Somebody says your name every day, Lis. He says it to the trees, because he does not know who else to tell."));

    /// <summary>
    /// Gets the last words of the Choirmaster. He says more to somebody who heard all that he left behind.
    /// </summary>
    public static Talk GetFarewell(bool hasHeardAll)
    {
        IEnumerable<Line> memory = hasHeardAll ? s_memory.Lines : [];
        return new Talk([.. s_farewell.Lines.Take(2), .. memory, .. s_farewell.Lines.Skip(2)], s_farewell.End);
    }

    private static readonly Talk s_memory = Tell(TalkEnd.Nothing,
        (Rowan, "I heard the words that you left in the valley. All of them. You carried me down to the lamps yourself."),
        (Aldous, "You weighed nothing. I sang all the way, so that you would not hear me cry."),
        (Rowan, "I think that I heard both."));

    private static readonly Talk s_farewell = Tell(TalkEnd.FreeSongs,
        (Aldous, "Ten more songs. That was all. I thought that the Vale would not notice."),
        (Neve, "It noticed. The bread did not rise."),
        (Aldous, "They were so good, Neve. You should have heard them, that last evening."),
        (Neve, "I hear them every evening. Let them sleep, master. Please."),
        (Aldous, "...Yes. It is late. From the first verse, then, all together. And then to bed."),
        ("", "The stones of the graveyard wake, one after the other, and the songs turn toward home."),
        (Rowan, "Mine has to go home too, has it not?"),
        (Neve, "I do not know what happens to you if it does."),
        (Rowan, "Neither do I. Walk with me?"));

    public static Talk AtTheWell { get; } = Tell(TalkEnd.GiveSong,
        (Maud, "They are all back. All but one."),
        (Rowan, "This one was taken from the Vale, to wake me up. I had six winters. They were good ones."),
        (Neve, "Rowan, wait."),
        (Rowan, "You said it yourself. It is strange, all that a song holds up."),
        ("", "Rowan lays the last stone in the well. And the Vale goes quiet."));

    private static readonly Talk[] s_echoes =
    [
        Tell(TalkEnd.Nothing,
            (Echo, "Again, my little ones, from the first verse. Eleven of you, and one breath."),
            (Neve, "I know that voice.")),
        Tell(TalkEnd.Nothing,
            (Echo, "It snowed until the doors would not open. Two of them coughed. Then five."),
            (Rowan, "The winter when you found me.")),
        Tell(TalkEnd.Nothing,
            (Echo, "I only borrowed it. One small song, from one small stone. And one pair of eyes opened."),
            (Neve, "Whose eyes?")),
        Tell(TalkEnd.Nothing,
            (Echo, "One voice is not a choir. Nobody can ask me to stop at one."),
            (Rowan, "He was not cruel, was he?"),
            (Neve, "No. That is what frightens me.")),
        Tell(TalkEnd.Nothing,
            (Echo, "I left the child by the road, where the lamps are. Forget me, little one. Sleep, and be found."),
            (Neve, "Rowan. The road with the lamps. That is where Maud..."),
            (Rowan, "I know."))
    ];

    public static Talk GetEcho(int index)
    {
        return s_echoes[index];
    }

    /// <summary>
    /// Gets the words of a rest, with the name under which they are remembered.
    /// </summary>
    public static (string Key, Talk Talk)? GetRest(string shrine, Chapter chapter)
    {
        var isVillage = shrine == "Shrine of the village";
        return chapter switch
        {
            Chapter.TheEnd when isVillage => ("Rest at the end", Tell(TalkEnd.Nothing,
                (Neve, "What will you do, now that you can do anything?"),
                (Rowan, "Sleep. And then wake up. I want to do that many times."),
                (Neve, "The choir begins again with the first snow. Pim asked. Then all of them asked."),
                (Rowan, "And who will teach them?"),
                (Neve, "Look in my left pocket."),
                ("", "It is full of bread."))),
            Chapter.TheGate or Chapter.TheChoirmaster when !isVillage => ("Rest before the gate", Tell(TalkEnd.Nothing,
                (Neve, "One more rest. After this, there is only the gate."),
                (Rowan, "What was he like? Before."),
                (Neve, "He knew when somebody had not eaten. There was always bread in his left pocket, and nobody ever had to ask."),
                (Neve, "That winter I wanted to go home. I lied. I said that my father was ill, and he walked me to my door, through all that snow."),
                (Neve, "So I am alive because of a lie, and because he was kind. I never told anybody."),
                (Rowan, "Then we do not go there to hunt him. We go to see him."),
                (Neve, "...Yes. That is better."))),
            Chapter.TheSongs or Chapter.TheGate when isVillage => ("Rest in the village", Tell(TalkEnd.Nothing,
                (Neve, "Sit for a moment. These stones kept the travelers warm, when we had travelers."),
                (Rowan, "Does it not tire you, that I never remember anything?"),
                (Neve, "You remember that I hate onions. We can start from there."))),
            _ => GetRoadRest(shrine, chapter)
        };
    }

    public static Talk GetEnd(bool hasFlute, bool hasCandle)
    {
        return Tell(TalkEnd.Finish,
            ("", hasFlute ? "Then, very small, a flute. Pim plays the first verse, with one wrong note." : "Then, very small, somebody hums. Pim does not know the words."),
            ("", hasCandle
                ? "Brann joins in, too low. Then Maud. Then Osk, who came down from the wood, and who sings for two. Then every door of Hearthmere."
                : "Brann joins in, too low. Then Maud. Then every door of Hearthmere."),
            ("", "And under the doors, under the fields, something answers."),
            (Maud, "Rowan? Child, open your eyes."),
            (Rowan, "...It is still singing. Why is it still singing?"),
            (Maud, "Because it was taken, before. Now it is given."),
            (Neve, "Welcome home."));
    }

    /// <summary>
    /// Gets what somebody says.
    /// </summary>
    public static Talk GetTalk(string name, Chapter chapter, Func<string, bool> has)
    {
        return name switch
        {
            _ when chapter >= Chapter.TheFeast => GetFeastTalk(name, chapter),
            Landmarks.Amma or Landmarks.Bastian or Landmarks.Ilo or Landmarks.BeachMarrec or Landmarks.Solenne => GetNoonTalk(name, chapter, has),
            Landmarks.Maud when chapter == Chapter.TheQuiet => MeetMaud,
            Landmarks.Maud when chapter == Chapter.TheWayHome => AtTheWell,
            Landmarks.Hild or Landmarks.Wend or Landmarks.Juna or Landmarks.Corin or Landmarks.Keeper => GetRoadTalk(name, chapter, has),
            Landmarks.Tolla or Landmarks.Odo or Landmarks.Sefa => GetDeepTalk(name, chapter, has),
            Landmarks.Morwen or Landmarks.Gorse or Landmarks.Ysolt or Landmarks.Perrin or Landmarks.Marrec => GetRainTalk(name, chapter, has),
            Landmarks.Maud when chapter == Chapter.TheEnd => Leave,
            Landmarks.Maud when chapter == Chapter.TheChoirmaster => Tell(TalkEnd.Nothing,
                (Maud, "Aldous, alive? He built the roof of this well. He sang while he did it, and half of the village came to hold the ladder."),
                (Maud, "Stop him, child. And if something is left of him, be gentle with it.")),
            Landmarks.Maud when chapter == Chapter.TheGate => Tell(TalkEnd.Nothing,
                (Maud, "Three songs, and you look at your feet. What is it?"),
                (Rowan, "The morning when you found me. Was there anybody else on the road?"),
                (Maud, "...Footprints. They came down as far as the lamps. They stood there for a long time. Then they went back up."),
                (Rowan, "You never told me."),
                (Maud, "You opened your eyes and asked for soup. I was so happy that I forgot to be afraid."),
                (Neve, "The road with the lamps comes down from the wood, and the wood goes up to Stillgrave.")),
            Landmarks.Maud when has(Landmarks.FrostStone) || has(Landmarks.DawnStone) => Tell(TalkEnd.Nothing,
                (Maud, "One song came home, and the babies slept for an hour. We all stood in the street, to listen to them sleep."),
                (Maud, "One more, Rowan. The gold mark on your compass knows the way.")),
            Landmarks.Maud => Tell(TalkEnd.Nothing,
                (Maud, "The wood is to the north, and the pond to the east. Rest at the shrines, in the green light: they remember those who sit there.")),
            Landmarks.Neve => Tell(TalkEnd.Nothing, (Neve, "Maud wants to talk to you. She is by the well, and she has not slept.")),
            Landmarks.Brann when chapter == Chapter.TheEnd => Tell(TalkEnd.Nothing, ("Brann", "They say that I sing too low. I say that they sing too high.")),
            Landmarks.Brann when has("Sharp sword") => Tell(TalkEnd.Nothing, ("Brann", "Mind the edge. It cuts the wind now.")),
            Landmarks.Brann when has(Landmarks.WoodChest) => Tell(TalkEnd.Sharpen,
                ("Brann", "Star iron! My father looked for it all his life. Give me your sword, and look away: it is a secret of the trade."),
                ("Brann", "There. It will bite twice as deep.")),
            Landmarks.Brann => Tell(TalkEnd.Nothing,
                ("Brann", "My hammer rings wrong since last night. If you find star iron in the wood, bring it. I can still make a sword sharp.")),
            Landmarks.Pim when chapter == Chapter.TheEnd => Tell(TalkEnd.Nothing, ("Pim", "I played one wrong note. Nobody saw. Did you see?")),
            Landmarks.Pim when has("Tune") => Tell(TalkEnd.Nothing, ("", "Pim waves the flute, and plays three notes. The second one is wrong.")),
            Landmarks.Pim when has(Landmarks.TowerChest) => Tell(TalkEnd.LearnTune,
                ("", "Pim takes the silver flute with both hands, and does not let go."),
                ("", "Pim plays a tune, slowly, again and again, until Rowan knows it."),
                (Rowan, "It makes me brave. Thank you, Pim.")),
            Landmarks.Pim => Tell(TalkEnd.Nothing,
                ("", "Pim opens a mouth without a sound, then draws a tower in the dust, and a flute on top of it."),
                (Neve, "The flute? The fallen watchtower is to the west. We could have a look.")),
            Landmarks.Osk when has(Tale.OskThanks) && chapter == Chapter.TheEnd => Tell(TalkEnd.Nothing,
                ("Osk", "I went to see her this morning. I stayed until the candle was out. Then I lit another one.")),
            Landmarks.Osk when has(Tale.OskThanks) => Tell(TalkEnd.Nothing, ("Osk", "Hear that? Somebody whistles, over there. It is only a bird. I know that it is only a bird.")),
            Landmarks.Osk when has(Landmarks.LisGrave) => Tell(TalkEnd.ThankRowan,
                ("Osk", "There was a light behind the ridge. I told myself that it was a star."),
                (Rowan, "It was not a star."),
                ("Osk", "...Did it stand straight?"),
                (Rowan, "Very straight."),
                ("Osk", "That is her. She never could sit still, but she stood very straight when she sang.")),
            Landmarks.Osk when has(Tale.Candle) => Tell(TalkEnd.Nothing,
                ("Osk", "Behind the gate, on the left, near the fence. That is what they told me. A small light is enough."),
                ("Osk", "She was never afraid of the dark. I was.")),
            Landmarks.Osk when chapter >= Chapter.TheWayHome => Tell(TalkEnd.TakeCandle,
                ("Osk", "Hear that? Birds. I forgot that we had birds."),
                ("Osk", "The pass is open, they say. My Lis is up there. She sang in the choir, third place from the lantern."),
                ("Osk", "I made this candle six winters ago. My legs know the way, and will not go. Would you?")),
            _ => Tell(TalkEnd.TakeCandle,
                ("Osk", "Quiet hunting is good hunting, I used to say. I will never say it again."),
                ("Osk", "The old choir is to the west of the path, where the lantern burns. The pass to Stillgrave is to the north. Nobody comes back from it."),
                (Neve, "Osk. You had a daughter in the choir. Lis."),
                ("Osk", "Third place from the lantern. She is up there, behind the gate, with the others. I never went. I stand here, and I say that I hunt."),
                ("Osk", "I made this candle six winters ago. If you do go through, light it for me. Please."))
        };
    }

    /// <summary>
    /// Gets the words that are said on the way, while the hero walks.
    /// </summary>
    public static IReadOnlyList<Line> GetBanter(string key)
    {
        return key switch
        {
            nameof(Place.Millpond) => [new(Neve, "I learned to swim here. Badly.")],
            nameof(Place.Watchtower) => [new(Neve, "The tower fell the year I was born. Father said that it was tired."), new(Rowan, "So am I.")],
            nameof(Place.MurmurWood) => [new(Neve, "It has a name for a reason. It should be murmuring."), new(Rowan, "It is holding its breath.")],
            nameof(Place.Stillgrave) => [new(Neve, "Count with me, Rowan. When I am afraid, I count.")],
            "First fight" => [new(Neve, "They were people. Do not hate them. But do not let them touch you.")],
            "Star iron" => [new(Rowan, "It hums. Brann will want this.")],
            "Flute" => [new(Rowan, "A silver flute. Somebody small will be happy.")],
            "Walk 1" => [new(Neve, "What did you dream about, before the quiet?"), new(Rowan, "Snow. Always snow."), new(Neve, "Me too.")],
            "Walk 2" => [new(Rowan, "Were you the best singer?"), new(Neve, "I was the loudest. He was very patient.")],
            "Walk 3" => [new(Neve, "You hum when you walk. You always stop at the same place."), new(Rowan, "I do not know what comes after it."),
                new(Neve, "I do. I will tell you when we are home.")],
            "Walk 4" => [new(Rowan, "What do you do, when you do not look for songs?"), new(Neve, "I mend nets. And I am wrong about the weather.")],
            "Walk 5" => [new(Neve, "They turn their heads when your stone sings. Did you see?"), new(Rowan, "They look like somebody who tries to remember a name.")],
            "Walk 6" => [new(Rowan, "Six winters, and I still count the lamps on the road."), new(Neve, "How many are there?"), new(Rowan, "Enough to find me.")],
            "Home 1" => [new(Neve, "There. You stopped humming, at the same place again."), new(Rowan, "You said that you would tell me."),
                new(Neve, "It goes down, like a stair, and then it is over. It is a song to go home.")],
            "Home 2" => [new(Rowan, "If I do not wake up, give my boots to Pim."), new(Neve, "They are far too big."), new(Rowan, "Not for ever.")],
            "Way home" => [new(Neve, "Do you hear? Every field."), new(Rowan, "I hear. Slowly, Neve. I want to walk slowly.")],
            _ => GetRoadBanter(key)
        };
    }

    private static Talk Tell(TalkEnd end, params (string Speaker, string Text)[] lines)
    {
        return new Talk([.. lines.Select(line => new Line(line.Speaker, line.Text))], end);
    }
}
