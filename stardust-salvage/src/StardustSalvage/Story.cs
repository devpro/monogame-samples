namespace StardustSalvage;

public enum Speaker
{
    Narrator,
    Tock,
    Dot,
    Grasp
}

public sealed record Line(Speaker Speaker, string Text);

/// <summary>
/// The words of the tale.
/// </summary>
public static class Story
{
    private static readonly Dictionary<string, Line[]> s_talks = new()
    {
        ["intro"] =
        [
            new(Speaker.Narrator, "Every world has a hearth. It is small, and warm, and older than the maps."),
            new(Speaker.Narrator, "At the quiet end of the galaxy, a robot named Tock repairs what others throw away."),
            new(Speaker.Narrator, "Tonight, a very rich man has decided that the galaxy is untidy."),
        ],
        ["yard-start"] =
        [
            new(Speaker.Dot, "Tock! Are you awake? The ship is almost ready. Almost is my favorite word."),
            new(Speaker.Tock, "Did you put all the screws back this time?"),
            new(Speaker.Dot, "Most of them! Come and see me at the ship."),
        ],
        ["yard-crates"] =
        [
            new(Speaker.Dot, "We need cogs for the fuel. The old crates beside the ship are full of them."),
            new(Speaker.Tock, "And my wrench is full of ideas."),
        ],
        ["yard-shoot"] =
        [
            new(Speaker.Dot, "Look what I made from the toaster! I call it the Sparker."),
            new(Speaker.Tock, "What did you use to make the toast?"),
            new(Speaker.Dot, "We do not eat, Tock. Try it on the three targets, to the left of the ship."),
        ],
        ["yard-raid"] =
        [
            new(Speaker.Grasp, "Good evening, little moon! I am Magnate Orlo Grasp, and I am here to help."),
            new(Speaker.Grasp, "I am building the Perfect World. It needs hearths. You have one. How generous of you!"),
            new(Speaker.Tock, "That hearth keeps our moon alive!"),
            new(Speaker.Grasp, "And soon it will heat my swimming pool. Soldiers, be quick. Be polite, if there is time."),
        ],
        ["yard-leave"] =
        [
            new(Speaker.Dot, "They are beaten, but the hearth is gone. His ship took it while we were fighting."),
            new(Speaker.Tock, "Then we take it back. How long can the moon live without it?"),
            new(Speaker.Dot, "Until the lamps are cold. Come to the ship. I found the last screw!"),
        ],
        ["dunes-start"] =
        [
            new(Speaker.Dot, "Ember Dunes. The next hearth on the list of Grasp. Perhaps we are the first ones here."),
            new(Speaker.Tock, "I see tents, soldiers, and a flag with his face on it."),
            new(Speaker.Dot, "So, second. My stall is open, by the way. Friends pay the full price."),
        ],
        ["dunes-cells"] =
        [
            new(Speaker.Dot, "The hearth is behind that canyon, and the gate is shut. It needs three power cells."),
            new(Speaker.Dot, "One in the camp in the west. One in the den in the east. One on the high rocks in the north."),
            new(Speaker.Tock, "In which order?"),
            new(Speaker.Dot, "Yours! That is what they call freedom."),
        ],
        ["dunes-gate"] =
        [
            new(Speaker.Dot, "All three! The gate is open. There is a stall before it, if the ammo is low."),
            new(Speaker.Grasp, "Ah, the repair robot. I must warn you about my pet. He was here before the sand."),
        ],
        ["dunes-boss"] =
        [
            new(Speaker.Tock, "Dot, there is a fin. In the sand."),
            new(Speaker.Dot, "That is Old Sawtooth! He swims fast, but he does not look ahead."),
            new(Speaker.Dot, "Stand behind a stone pillar when he charges. His head will do the rest."),
        ],
        ["dunes-end"] =
        [
            new(Speaker.Tock, "Sleep well, old fish. Dot, the hearth is safe. And he left something behind."),
            new(Speaker.Dot, "Magnet boots! With these, you can ride a rail. Jump on one, and hold on to your head."),
        ],
        ["heights-start"] =
        [
            new(Speaker.Dot, "Halcyon Heights, the city above the clouds. Nobody here pays rent, because nobody can stay."),
            new(Speaker.Grasp, "Correct! I bought the city this morning. The people were too noisy, so I sent them home."),
            new(Speaker.Tock, "This was their home."),
            new(Speaker.Grasp, "Details."),
        ],
        ["heights-lift"] = [new(Speaker.Dot, "That platform moves by itself. Wait for it, then jump. Do not look down. I did, and I am still in the ship.")],
        ["heights-rail"] = [new(Speaker.Dot, "There is the rail, on the right side of the deck. Jump on it, and the boots do the rest. You can shoot while you ride.")],
        ["heights-climb"] = [new(Speaker.Tock, "The way is open. Up we go."), new(Speaker.Dot, "The signal tower holds the last gate. Climb!")],
        ["heights-boss"] =
        [
            new(Speaker.Grasp, "Meet the Auditor. It counts everything, and then it removes the difference."),
            new(Speaker.Dot, "Its shield comes from three pylons around the deck. Break them, and it falls down!"),
            new(Speaker.Tock, "I always wanted to discuss my taxes."),
        ],
        ["heights-end"] =
        [
            new(Speaker.Dot, "Two hearths are safe! But he has ours, and he has a hundred others."),
            new(Speaker.Grasp, "Enough. The Perfect World wakes up tonight. Every sun will pay its share."),
            new(Speaker.Tock, "Dot, find me that world."),
            new(Speaker.Dot, "It is the only one with a sign that says perfect."),
        ],
        ["foundry-start"] =
        [
            new(Speaker.Dot, "This is it. No trees, no wind, no dust. Only his name on every wall."),
            new(Speaker.Tock, "It is not a world. It is a machine that eats worlds."),
            new(Speaker.Dot, "Then it needs a repair. A big one. With the wrench."),
        ],
        ["foundry-guard"] = [new(Speaker.Grasp, "You broke my line of robots! Do you know how many forms I must fill in now?")],
        ["foundry-core"] =
        [
            new(Speaker.Dot, "The hearths are behind that gate. Buy what you need, because there is no stall after this one."),
            new(Speaker.Tock, "Dot, if this goes wrong..."),
            new(Speaker.Dot, "Then I want the wrench. Now go!"),
        ],
        ["foundry-boss"] =
        [
            new(Speaker.Grasp, "I looked at your blueprints, robot. Then I made them bigger, and I sat on top."),
            new(Speaker.Tock, "You copied me?"),
            new(Speaker.Grasp, "I improved you! I took out the friends."),
            new(Speaker.Dot, "Jump over his waves! When he is tired, he sits down. That is the moment!"),
        ],
        ["foundry-end"] =
        [
            new(Speaker.Grasp, "Stop! We can share! Sixty for me, forty for... all right, fifty five."),
            new(Speaker.Tock, "These were never yours to share."),
            new(Speaker.Dot, "The hearths, Tock. Open the core, and let them all go home."),
        ],
        ["ending"] =
        [
            new(Speaker.Narrator, "That night, a hundred small lights went home across the dark."),
            new(Speaker.Narrator, "The dunes were warm again. The people of the Heights came back, and they were very noisy."),
            new(Speaker.Narrator, "Magnate Grasp got a world of his own at last. It is four meters wide, and it has a window."),
            new(Speaker.Dot, "So. What do we repair tomorrow?"),
            new(Speaker.Tock, "The toaster."),
        ]
    };

    public static IReadOnlyList<Line> Get(string talk)
    {
        return s_talks[talk];
    }

    public static string GetName(Speaker speaker)
    {
        return speaker == Speaker.Grasp ? "Magnate Grasp" : speaker.ToString();
    }
}
