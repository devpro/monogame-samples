namespace QuietVale;

/// <summary>
/// Holds the words of Saltwick.
/// </summary>
public static partial class Story
{
    public const string Morwen = "Morwen";
    public const string Gorse = "Gorse";
    public const string Ysolt = "Ysolt";
    public const string Perrin = "Perrin";
    public const string Captain = "Captain Marrec";
    public const string Lost = "A lost voice";

    private const string Marrec = "Marrec";

    /// <summary>
    /// Is the number of the words during which the rain stops, in the last talk.
    /// </summary>
    public const int RainStops = 6;

    public static IReadOnlyList<string> RainWalks { get; } = ["Rain 1", "Rain 2", "Rain 3", "Rain 4", "Rain 5"];

    public static Talk FollowTheRiver { get; } = Tell(TalkEnd.Sail,
        (Tolla, "We say good morning to it now. It says good morning back, in forty voices."),
        (Tolla, "Not all the voices found their way, though. Some of them followed the river down there."),
        (Neve, "Where does it go?"),
        (Tolla, "Out. To Saltwick, a harbour. They write that it has not stopped raining since."),
        (Rowan, "Then somebody has to show them the way."),
        (Tolla, "Take the ore boat. It leaks, but slowly."));

    public static Talk ArriveRain { get; } = Tell(TalkEnd.Nothing,
        ("", "The river goes under the mountain for one night, and comes out under a grey sky."),
        ("", "It rains. Not hard, and not in anger. It rains like somebody who has started to talk and cannot find the end."),
        ("", "And between the drops, if one stands still, there are words."));

    public static Talk MeetMorwen { get; } = Tell(TalkEnd.MeetMorwen,
        (Morwen, "Come to the fire. You are wet, and you will stay wet, but it is nicer here."),
        (Neve, "The rain is talking."),
        (Morwen, "Since the new moon. They came down the river, and they knock at every window. We do not know whose they are, and they do not know it either."),
        (Rowan, "How do they find their home?"),
        (Morwen, "Somebody has to carry them. Three are still out there, where the silent ones walk. Three people put out a lantern, and wait: rose, blue, white."),
        (Morwen, "A voice shines with the color of the one who misses it. Do not ask me why. I sell soup."),
        (Neve, "And then they can leave?"),
        (Morwen, "No. The Captain keeps a chain across the harbour. Seven years. Nobody leaves Saltwick."));

    public static Talk TakeTide { get; } = Tell(TalkEnd.Nothing,
        (Neve, "This one does not push. It pulls."),
        (Rowan, "Like the sea when it goes out."),
        (Neve, "Tide. It brings them all to you. I hope that this is what you want."));

    public static Talk ClosedSeaGate { get; } = Tell(TalkEnd.Nothing,
        ("", "A paper is nailed to the gate. The rain has washed all of it away, except one word: NOBODY."),
        (Neve, "The voices first. They have waited longer than we have."));

    public static Talk OpenSeaGate { get; } = Tell(TalkEnd.OpenGate,
        ("", "Behind you, on the quay, three lanterns burn. Gorse is there, with a key as long as a hand."),
        (Gorse, "I had it all the time. Nobody asked. And I did not want to be the one who opens."),
        (Rowan, "And now?"),
        (Gorse, "Now I would like to see a sail again."));

    public static Talk MeetCaptain { get; } = Tell(TalkEnd.StartFight,
        (Marrec, "The harbour is closed."),
        (Rowan, "For how long?"),
        (Marrec, "Seven years. My crew sailed at dawn, and I was late. I ran all the way down the hill. They were already small."),
        (Marrec, "Nobody said goodbye. So nobody leaves. It is very simple."),
        (Neve, "And the rain?"),
        (Marrec, "The rain stays too."));

    public static Talk CaptainTruth { get; } = Tell(TalkEnd.ResumeFight,
        (Rowan, "The voices only want to go home. All of them."),
        (Marrec, "They go out, and they get small, and then there is only water. You never stood there!"),
        (Neve, "Everybody stood there, Captain. Everybody has a quay somewhere."),
        ("", "The Captain strikes the stones, and the sea answers."),
        (Neve, "Waves! Look for the gap, or dash through!"));

    public static Talk CaptainFarewell { get; } = Tell(TalkEnd.CalmCaptain,
        ("", "The axe falls on the stones, and nobody picks it up."),
        (Marrec, "I had it ready, you know. What I wanted to say. I had it ready, all the way down the hill."),
        (Rowan, "Say it now. The sea carries words. We have walked in them for days."),
        (Marrec, "...It is only a few words."),
        (Neve, "It always is."),
        (Marrec, "The wheel is behind me. I cannot turn it. My hands know only one way."));

    public static Talk LowerTheChain { get; } = Tell(TalkEnd.FinishRain,
        ("", "The wheel turns, and the chain goes down, one link after the other, into seven years of water."),
        ("", "The voices go first. They pass over the breakwater like birds that have remembered something."),
        ("", "One of them whistles through the teeth as it goes by, badly, like somebody who is nine."),
        (Neve, "...Lis. I never said it. Goodbye, Lis."),
        (Marrec, "Fair wind, you fools! You forgot the good rope! ...I was so proud of you. All of you."),
        ("", "Far out, where there is only water, somebody laughs. It might be a gull."),
        ("", "And the rain, which has said all that it had to say, stops."),
        (Marrec, "The ship is dry inside. Where do you want to go?"),
        (Neve, "Is there a place where it does not rain?"),
        (Marrec, "An island, in the south. They say that noon lasts all year there, and that the first stone came from its beach."),
        (Rowan, "The first one that ever sang?"),
        (Neve, "...We should bring a hat for you."));

    private static readonly Dictionary<string, Talk> s_voices = new()
    {
        ["Voice of the market"] = Tell(TalkEnd.Nothing,
            (Lost, "Herring, herring! Two for a coin, three for a smile! Herring, my little fish, hold my hand, there are carts..."),
            (Neve, "She is not talking to the customers."),
            (Rowan, "It shines like a rose. Come. Somebody waits for you.")),
        ["Voice of the beach"] = Tell(TalkEnd.Nothing,
            (Lost, "Keep the lamp low, love. I will be late. Do not wait for me with the soup."),
            (Rowan, "It is blue, like the smoke of a kitchen."),
            (Neve, "And I think that somebody did wait. With the soup.")),
        ["Voice of the rope walk"] = Tell(TalkEnd.Nothing,
            (Lost, "Over, under, and through. Over, under, and through. And one more for luck, because you always forget it."),
            (Neve, "White, like good rope. A teacher?"),
            (Rowan, "Or a pupil, who was right."))
    };

    /// <summary>
    /// Gets the words that a lost voice repeats.
    /// </summary>
    public static Talk GetVoice(string name)
    {
        return s_voices[name];
    }

    private static (string Key, Talk Talk)? GetRainRest(string shrine, Chapter chapter)
    {
        var isTown = shrine == "Shrine of the quay";
        return chapter switch
        {
            Chapter.TheSail when isTown => ("Rest after the rain", Tell(TalkEnd.Nothing,
                (Rowan, "I can hear my own feet again."),
                (Neve, "I had something to tell you, while it rained. It was easier when it rained."),
                (Rowan, "I can pour some water on your hat."),
                (Neve, "...On the ship. I will tell you on the ship."))),
            Chapter.TheRain or Chapter.TheChain when isTown => ("Rest in the rain", Tell(TalkEnd.Nothing,
                (Neve, "When all the songs are home. What will you do?"),
                (Rowan, "Go back. Maud, the well, the soup. And you?"),
                (Neve, "I asked first."),
                (Rowan, "And I answered."),
                (Neve, "...Yes. You did. It is a good answer."))),
            Chapter.TheChain or Chapter.TheCaptain when !isTown => ("Rest before the breakwater", Tell(TalkEnd.Nothing,
                (Rowan, "Did you ever say goodbye to somebody? Really?"),
                (Neve, "Once. To a whole village. I said: see you on Sunday."),
                (Rowan, "And then?"),
                (Neve, "Then I had to live a long time without a Sunday. Come. It will not get any drier."))),
            _ => null
        };
    }

    private static Talk GetRainTalk(string name, Chapter chapter, Func<string, bool> has)
    {
        if (Harbour.Voices.FirstOrDefault(voice => voice.Owner == name) is { } mine && chapter != Chapter.TheSail && !has(Tale.GetHome(mine)))
        {
            return has(mine.Name) ? GetReturn(name)
                : Harbour.Voices.Any(voice => has(voice.Name) && !has(Tale.GetHome(voice))) ? Tell(TalkEnd.Nothing, (name, GetRefusal(name)))
                : GetWait(name);
        }

        return name switch
        {
            Landmarks.Morwen when chapter == Chapter.TheSail => Tell(TalkEnd.Nothing,
                (Morwen, "Dry! I have washed all that I own, and it is drying. I had forgotten that things do that."),
                (Morwen, "The ship waits for the tide. The day after tomorrow, perhaps. Eat something first.")),
            Landmarks.Morwen when has(Tale.KnowsMorwen) => Tell(TalkEnd.Nothing,
                (Morwen, "One is at the fish market, to the west. One is on the beach of the wreck, to the east. One is at the rope walk, further out."),
                (Morwen, "Take one, and follow the color. You cannot carry two: they start to argue.")),
            Landmarks.Morwen => MeetMorwen,
            Landmarks.Marrec when chapter == Chapter.TheSail => Tell(TalkEnd.Nothing,
                (Marrec, "Seven years, and the sails have no hole. I must have mended them at night. I do not remember it.")),
            Landmarks.Marrec => Tell(TalkEnd.Nothing, (Marrec, "Go on. Turn it. I will hold on to something.")),
            Landmarks.Perrin when has(Tale.ToyBoat) => Tell(TalkEnd.Nothing,
                (Perrin, "She said: hold my hand. So I hold it. You cannot see it, but I do.")),
            Landmarks.Perrin when has(Landmarks.MarketChest) => Tell(TalkEnd.GiveBoat,
                (Perrin, "My boat! It sank! How did it not sink?"),
                (Perrin, "I will show you how I run on the wet stones. The trick is: do not stop between two steps.")),
            Landmarks.Perrin => Tell(TalkEnd.Nothing,
                (Perrin, "She said: hold my hand. I had forgotten how she says my little fish."),
                (Perrin, "I lost my toy boat too, at the market. But that is only a boat.")),
            Landmarks.Gorse => Tell(TalkEnd.Nothing,
                (Gorse, "I made the soup. Too much of it, as always. Then I told him about the seven years. It took all night, and he did not interrupt once.")),
            _ => Tell(TalkEnd.Nothing,
                (Ysolt, "One more for luck. I tie it now, at the end of every rope. It holds better. It always did."))
        };
    }

    private static Talk GetWait(string name)
    {
        return name switch
        {
            Landmarks.Perrin => Tell(TalkEnd.Nothing,
                (Perrin, "The rose lantern is mine. I put it out every night, and I do not sleep, but do not tell Morwen."),
                (Neve, "Who are you waiting for?"),
                (Perrin, "She sold herring. She was the loudest one.")),
            Landmarks.Gorse => Tell(TalkEnd.Nothing,
                (Gorse, "The blue lantern is not for a boat. I know that there is no boat."),
                (Gorse, "He said something at the door that day, and I was busy with the soup. I said: yes, yes. I did not listen.")),
            _ => Tell(TalkEnd.Nothing,
                (Ysolt, "We had words, my pupil and I. About a knot. Can you believe it? A knot."),
                (Ysolt, "I was going to say sorry at breakfast. The white lantern is there so that it can still be breakfast."))
        };
    }

    private static string GetRefusal(string name)
    {
        return name switch
        {
            Landmarks.Perrin => "That is not her. She was louder. But it is a nice one. Look for its color!",
            Landmarks.Gorse => "No. That one is not mine. Quick, somebody else holds their breath.",
            _ => "It is not for me. Follow the color, please. I know how long a minute is."
        };
    }

    private static Talk GetReturn(string name)
    {
        return name switch
        {
            Landmarks.Perrin => Tell(TalkEnd.GiveVoice,
                (Lost, "Herring, my little fish! Hold my hand, there are carts."),
                (Perrin, "...I am holding it. I was holding it the whole time."),
                ("", "The rose lantern burns higher. Perrin yawns, for the first time in many nights.")),
            Landmarks.Gorse => Tell(TalkEnd.GiveVoice,
                (Lost, "Keep the lamp low, love. I will be late."),
                (Gorse, "I know, you old fool. I know that you are late."),
                (Gorse, "Yes. Yes. I am listening now."),
                ("", "The blue lantern burns higher, and Gorse goes to look for a second bowl.")),
            _ => Tell(TalkEnd.GiveVoice,
                (Lost, "Over, under, and through. And one more for luck, because you always forget it."),
                (Ysolt, "I do. I always forget it. You were right, and I am sorry, and good morning."),
                ("", "The white lantern burns higher. Ysolt takes a rope, and ties one more."))
        };
    }

    private static IReadOnlyList<Line> GetRainBanter(string key)
    {
        return key switch
        {
            nameof(Place.FishMarket) => [new(Rowan, "It still smells of fish."), new(Neve, "Seven years, and the fish has won.")],
            nameof(Place.WreckBeach) => [new(Neve, "They did not go far, these ones."), new(Rowan, "Far enough to be missed.")],
            nameof(Place.RopeWalk) => [new(Rowan, "All this rope, and no ship."), new(Neve, "There is one ship. Look out there, by the lighthouse.")],
            nameof(Place.Breakwater) => [new(Rowan, "Somebody stands there, and looks at the sea.")],
            "First rain fight" => [new(Neve, "Two blades, and they run at you! Step aside, then strike.")],
            "Toy boat" => [new(Rowan, "A toy boat. There is a name on it: Not Yours."), new(Neve, "I like this child.")],
            "Captain" => [new(Neve, "Hold the shield up when the harpoon comes, or dash!"), new(Neve, "Wait until that axe stops turning!")],
            "Rain 1" => [new(Rowan, "Your hat is a good idea."), new(Neve, "My hat is always a good idea."), new(Rowan, "Is there room under it?"), new(Neve, "...A little.")],
            "Rain 2" => [new(Neve, "I heard somebody say good night, just now. To a dog."), new(Rowan, "Did the dog answer?"), new(Neve, "The dog is fine, I think.")],
            "Rain 3" => [new(Rowan, "I have never seen the sea."), new(Neve, "And? What do you think?"), new(Rowan, "It is a lot.")],
            "Rain 4" => [new(Neve, "Maud would say: put on a scarf."), new(Rowan, "Maud did say it. I put it in my bag."), new(Neve, "It is wet now."), new(Rowan, "Yes.")],
            "Rain 5" => [new(Rowan, "You are quiet."), new(Neve, "I am listening to the rain."), new(Rowan, "What does it say?"), new(Neve, "The same thing as I do.")],
            _ => []
        };
    }
}
