namespace QuietVale;

public enum Chapter
{
    TheQuiet,
    TheSongs,
    TheGate,
    TheChoirmaster,
    TheWayHome,
    TheEnd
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
    LearnTune
}

public sealed record Talk(IReadOnlyList<Line> Lines, TalkEnd End = TalkEnd.Nothing);

/// <summary>
/// Every word of the tale.
/// </summary>
public static class Story
{
    public const string Rowan = "Rowan";
    public const string Neve = "Neve";
    public const string Maud = "Maud";
    public const string Aldous = "The Choirmaster";
    public const string Echo = "An echo";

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

    public static Talk Farewell { get; } = Tell(TalkEnd.FreeSongs,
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

    public static Talk GetEnd(bool hasFlute)
    {
        return Tell(TalkEnd.Finish,
            ("", hasFlute ? "Then, very small, a flute. Pim plays the first verse, with one wrong note." : "Then, very small, somebody hums. Pim does not know the words."),
            ("", "Brann joins in, too low. Then Maud. Then every door of Hearthmere."),
            ("", "And under the doors, under the fields, something answers."),
            (Maud, "Rowan? Child, open your eyes."),
            (Rowan, "...It is still singing. Why is it still singing?"),
            (Maud, "Because it was taken, before. Now it is given."),
            (Neve, "Welcome home."));
    }

    /// <summary>
    /// Gets what somebody of the valley says.
    /// </summary>
    public static Talk GetTalk(string name, Chapter chapter, Func<string, bool> has)
    {
        return name switch
        {
            Landmarks.Maud when chapter == Chapter.TheQuiet => MeetMaud,
            Landmarks.Maud when chapter == Chapter.TheWayHome => AtTheWell,
            Landmarks.Maud when chapter == Chapter.TheEnd => Tell(TalkEnd.Nothing, (Maud, "The bread rose this morning. I burned it. It was the best bread of my life.")),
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
            Landmarks.Osk when chapter >= Chapter.TheWayHome => Tell(TalkEnd.Nothing, ("Osk", "Hear that? Birds. I forgot that we had birds.")),
            _ => Tell(TalkEnd.Nothing,
                ("Osk", "Quiet hunting is good hunting, I used to say. I will never say it again."),
                ("Osk", "The old choir is to the west of the path, where the lantern burns. The pass to Stillgrave is to the north. Nobody comes back from it."))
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
            "Way home" => [new(Neve, "Do you hear? Every field."), new(Rowan, "I hear. Slowly, Neve. I want to walk slowly.")],
            _ => []
        };
    }

    private static Talk Tell(TalkEnd end, params (string Speaker, string Text)[] lines)
    {
        return new Talk([.. lines.Select(line => new Line(line.Speaker, line.Text))], end);
    }
}
