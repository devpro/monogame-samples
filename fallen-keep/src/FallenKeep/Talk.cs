namespace FallenKeep;

/// <summary>
/// One thing to say to a friend.
/// </summary>
/// <param name="Label">What the knight asks for.</param>
/// <param name="Answer">What the friend says, in three short lines at the most.</param>
/// <param name="Value">What stands at the end of the line, such as a price.</param>
/// <param name="Act">What it changes, or nothing for a simple question.</param>
/// <param name="IsOpen">Tells if it can be chosen now.</param>
public sealed record Topic(string Label, string Answer, string Value = "", Action? Act = null, bool IsOpen = true);

/// <summary>
/// Knows what the friends say, ask for and sell. It depends on what the knight has done.
/// </summary>
public static class Talk
{
    public const int WolvesToSlay = 5;
    public const int HuntSouls = 600;

    public static IReadOnlyList<Topic> GetTopics(Friend friend, Journey journey)
    {
        return friend switch
        {
            Friend.Wanderer => GetWanderer(journey),
            Friend.Smith => GetSmith(journey),
            _ => GetVow(journey)
        };
    }

    private static List<Topic> GetWanderer(Journey journey)
    {
        List<Topic> topics = [];
        if (!journey.Has(Deed.HuntPaid))
        {
            var wolves = Math.Min(journey.Wolves, WolvesToSlay);
            topics.Add(!journey.Has(Deed.HuntAsked)
                ? new Topic("The wolves",
                    "Grey wolves took my mule, east of the road.\nKill five of them, and I will pay you well.\nDo I have your word?",
                    "Give your word", () => journey.Do(Deed.HuntAsked))
                : wolves < WolvesToSlay
                    ? new Topic("The wolves",
                        "They hunt in the open meadow, east of the road.\nThey come together, and one is older and bigger.\nKeep them all in front of you.",
                        $"{wolves} of {WolvesToSlay}")
                    : new Topic("The wolves are dead", "Five of them! Then the road is open again.\nTake this, and my thanks with it.", $"Take {HuntSouls} souls", () =>
                    {
                        journey.Do(Deed.HuntPaid);
                        journey.Gain(HuntSouls);
                    }));
        }

        topics.Add(new Topic("Who are you?", "Osric. I carry what the dead no longer need.\nFew who walk to that keep walk back down.\nMay you be one of them."));
        topics.Add(journey.Has(Deed.BeastSlain)
            ? new Topic("The watchtower", "You killed it? I heard the howl stop.\nIt was a man once. He wore the Queen's colours.\nLet us say no more about him.")
            : new Topic("The watchtower", "Do not go near it. It stands by the gorge, west\nof the road. A beast lives there, on two legs.\nThe wolves are afraid of it too."));
        topics.Add(journey.Has(Deed.VeilFallen)
            ? new Topic("The Queen",
                "So it is done. The bells are silent tonight.\nThey say that she took the veil to hide her tears.\nI will tell her story, and I will tell yours.")
            : new Topic("The keep",
                "Queen Ysolde shut its gates one winter night.\nHer soldiers still stand where she left them.\nNobody told them that the war is over."));
        topics.Add(journey.Has(Deed.SecondFlask) ? new Topic("A flask", "I have no more. You carry all that I had.", "Sold", null, false)
            : Offer(journey, "A flask",
                "One more drink after each rest.", journey.Has(Deed.FirstFlask) ? 1200 : 500, journey.Has(Deed.FirstFlask) ? Deed.SecondFlask : Deed.FirstFlask));
        topics.Add(journey.Has(Deed.Root) ? new Topic("A bitter root", "It is in your flask already. I can smell it.", "Sold", null, false)
            : Offer(journey, "A bitter root", $"Each drink heals {Journey.RootDrink:0} instead of {Build.Hero.Drink:0}.", 800, Deed.Root));
        return topics;
    }

    private static List<Topic> GetSmith(Journey journey)
    {
        List<Topic> topics = [];
        if (!journey.Has(Deed.HammerGiven))
        {
            topics.Add(journey.Has(Deed.HammerFound)
                ? new Topic("Your hammer",
                    "The weight of it! You went down there for this?\nCome, give me that blade.\nNow I can do real work.", "Give it back", () => journey.Do(Deed.HammerGiven))
                : journey.Has(Deed.HammerAsked)
                    ? new Topic("Your hammer",
                        "The cave opens under the western cliff,\nnot far from the first fire.\nThe big one sleeps at its very end, on my hammer.", "Not found")
                    : new Topic("Where is your hammer?",
                        "I once took shelter in the cave under the cliff.\nA thing with eight legs kept my hammer.\nBring it back, and I will forge like before.",
                        "Give your word", () => journey.Do(Deed.HammerAsked)));
        }

        var level = journey.Blade;
        topics.Add(level >= Journey.MostBlade ? new Topic("Sharpen the sword",
            "There is no better edge than this one.\nNot from my hand, and not from another.", "Done", null, false)
            : level >= Journey.BladeWithoutHammer && !journey.Has(Deed.HammerGiven)
                ? new Topic("Sharpen the sword", "With a stone I can do no more.\nI need my hammer for the rest.", $"{level} of {Journey.MostBlade}", null, false)
                : new Topic("Sharpen the sword",
                    $"Each strike hurts a tenth more. Now {level} of {Journey.MostBlade}.\n{GetPurse(journey, journey.BladePrice)}", $"{journey.BladePrice} souls",
                    () => journey.Sharpen(), journey.Souls >= journey.BladePrice));
        topics.Add(new Topic("Who are you?", "Brannoc. I forged half of the swords that stand\nin this grass. I know each one by its edge.\nI do not count them any more."));
        topics.Add(journey.IsGuardianBeaten
            ? journey.Has(Deed.VeilFallen)
                ? new Topic("The Queen", "I made her crown. It weighed almost nothing.\nShe said that it was the heaviest thing she had.\nLeave it where it lies.")
                : new Topic("The Queen", "The hall behind the court is open now.\nAt half of her life she calls her two knights.\nHer blade is long. Stay close, or stay far.")
            : new Topic("The guardian", "Aldric holds the court behind the gate.\nHe strikes slowly, but far. Roll through it,\nand never away from it."));
        return topics;
    }

    private static List<Topic> GetVow(Journey journey)
    {
        List<Topic> topics = [];
        if (!journey.Has(Deed.VowPaid))
        {
            topics.Add(journey.IsBlackKnightBeaten
                ? new Topic("Your brother rests",
                    "Then it is over. I felt it in the roses.\nTake our oath, it is yours now. Your stab will\ngo deeper, as his did.",
                    "Take the oath", () => journey.Do(Deed.VowPaid))
                : journey.Has(Deed.VowAsked)
                    ? new Topic("The Black Knight",
                        "He guards the door of the crypt, to the east.\nHe does not know me any more.\nParry him, or he will never let you breathe.", "He still stands")
                    : new Topic("The Black Knight",
                        "The knight among the graves was my brother.\nThe earth will not take him while he stands.\nGive him rest. I cannot.",
                        "Give your word", () => journey.Do(Deed.VowAsked)));
        }
        else
        {
            topics.Add(new Topic("Your brother", "He was the better sword, and the worse singer.\nI will stay until the roses fall."));
        }

        topics.Add(new Topic("Who are you?", "Ser Edric, of the Rose. We were two who swore.\nI kept the oath. He kept the sword."));
        topics.Add(journey.Has(Deed.VeilFallen)
            ? new Topic("The roses", "Look, the first one has fallen.\nShe is free, and so is my brother.\nI think that I will learn to walk again.")
            : new Topic("The roses", "They grew in the year when she took the veil.\nHer child had died, and she would see no face.\nSince that day, nobody has seen hers."));
        return topics;
    }

    private static Topic Offer(Journey journey, string label, string use, int price, Deed deed)
    {
        return new Topic(label, $"{use}\n{GetPurse(journey, price)}", $"{price} souls", () =>
        {
            if (journey.Pay(price))
            {
                journey.Do(deed);
            }
        }, journey.Souls >= price);
    }

    private static string GetPurse(Journey journey, int price)
    {
        return journey.Souls >= price ? $"The knight has {journey.Souls} souls." : $"The knight has {journey.Souls} souls, which is not enough.";
    }
}
