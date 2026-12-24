namespace StardustSalvage;

public enum Speaker
{
    Narrator,
    Tock,
    Dot,
    Grasp,

    /// <summary>
    /// Is the friend who has a quest in this world.
    /// </summary>
    Friend
}

public sealed record Line(Speaker Speaker, string Text);

/// <summary>
/// The words of the tale.
/// </summary>
public static partial class Story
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
            new(Speaker.Tock, "And my hammer is full of ideas."),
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
            new(Speaker.Dot, "Four hearths are safe! But he has ours, and he has a hundred others."),
            new(Speaker.Grasp, "Then I will take the cold ones, the wet ones, and the dark ones. Nobody visits those!"),
            new(Speaker.Tock, "We do. Where does he go first?"),
            new(Speaker.Dot, "To the snow. I packed a scarf for the ship."),
        ],
        ["isles-start"] =
        [
            new(Speaker.Dot, "Palmira Isles! Sun, sand, and a warm sea. Can we stay for a year?"),
            new(Speaker.Tock, "Can we swim?"),
            new(Speaker.Dot, "We are made of iron, Tock. We can sink. Stay on the stones!"),
        ],
        ["isles-cells"] =
        [
            new(Speaker.Dot, "A gate closes the long pier. It drinks light, from three sun cells."),
            new(Speaker.Dot, "One in the west, one in the east, and one on the high rock. See that large flower? Step on it."),
            new(Speaker.Tock, "On a flower? That is not kind."),
            new(Speaker.Dot, "It likes to throw things. You are a thing."),
        ],
        ["isles-gate"] = [new(Speaker.Dot, "The pier is open! Somebody very large left footprints on the other side. They all go sideways.")],
        ["isles-boss"] =
        [
            new(Speaker.Tock, "He wears a mask. Grasp has put it on him!"),
            new(Speaker.Dot, "It gives him orders. King Clack was the gentle guardian of this place. Break the mask, not the crab."),
            new(Speaker.Dot, "His claws stop every shot from the front. When he charges, dash aside. The claws stay in the sand!"),
        ],
        ["isles-end"] =
        [
            new(Speaker.Dot, "The mask is off. Look, he waves at us! With both claws. Step back a little."),
            new(Speaker.Grasp, "You broke my mask! I have more of them. I bought them by weight."),
            new(Speaker.Tock, "So there are other guardians in trouble. Dot, warm up the ship."),
        ],
        ["valley-start"] =
        [
            new(Speaker.Dot, "Gullmere Valley. It rains here every day, but the village was never under water before."),
            new(Speaker.Grasp, "I closed the dam! Now it is a lake. A lake costs more than a village."),
            new(Speaker.Tock, "Where are the keys of the dam?"),
            new(Speaker.Dot, "On the three hills. The roofs are your bridges."),
        ],
        ["valley-drain"] =
        [
            new(Speaker.Dot, "The dam opens! The water goes away. Look, streets! And doors!"),
            new(Speaker.Dot, "What was under water can be reached now. There is an old tower in the west, for example."),
            new(Speaker.Tock, "And soldiers with wet boots."),
        ],
        ["valley-boss"] =
        [
            new(Speaker.Dot, "Mudwick, the oldest snail of the valley! He wears a mask too."),
            new(Speaker.Tock, "A snail. This will be slow."),
            new(Speaker.Dot, "He rolls, Tock. Dash out of his way, and wait until he is dizzy."),
        ],
        ["valley-end"] =
        [
            new(Speaker.Tock, "He sleeps in his shell now. The hearth is a little wet, but it burns."),
            new(Speaker.Dot, "The village is dry again. Three hearths safe, and my feet are full of mud."),
        ],
        ["frost-start"] =
        [
            new(Speaker.Dot, "Frostbell. When the bells ring, it snows. When they are silent, it also snows."),
            new(Speaker.Tock, "Soldiers in the village. They take the fire wood."),
            new(Speaker.Dot, "Then warm them up!"),
        ],
        ["frost-lake"] = [new(Speaker.Dot, "The lake is frozen. On ice you go faster, but you stop later. Start to turn early!")],
        ["frost-fires"] =
        [
            new(Speaker.Dot, "Ice closes the pass. The people here lit three fires to melt it, every winter."),
            new(Speaker.Tock, "How do I light a fire with a hammer?"),
            new(Speaker.Dot, "Hit it. That is how you do everything."),
        ],
        ["frost-boss"] =
        [
            new(Speaker.Dot, "Grumblefrost, the bear of the mountain! He should sleep until spring."),
            new(Speaker.Dot, "He rolls snowballs. Strike one with the hammer at the right moment, and it goes back to him!"),
            new(Speaker.Tock, "A game of ball. At last."),
        ],
        ["frost-end"] =
        [
            new(Speaker.Tock, "Good night, bear. Dot, turn off the lights of the ship."),
            new(Speaker.Dot, "Five hearths safe. There is a storm on the map that was not there yesterday."),
        ],
        ["rigs-start"] =
        [
            new(Speaker.Dot, "The Tempest Rigs. They catch the thunder and make light for ten moons."),
            new(Speaker.Grasp, "For one moon! Mine! Good light should not be shared."),
            new(Speaker.Tock, "Then I hope that you like the dark."),
        ],
        ["rigs-wind"] =
        [
            new(Speaker.Dot, "See the pale lines that rise? That is warm air. Jump twice into it, and hold the button to glide."),
            new(Speaker.Tock, "And it carries me?"),
            new(Speaker.Dot, "It carries cows. I have seen it."),
        ],
        ["rigs-mast"] = [new(Speaker.Dot, "The mast! Beat its guard, and the gate to the last rail opens. My stall is behind you.")],
        ["rigs-boss"] =
        [
            new(Speaker.Dot, "Skyrend, the dragon of the storm. It drinks from the three rods when it is thirsty."),
            new(Speaker.Dot, "Shoot while it drinks! If it falls, give it everything. If it does not fall, dash."),
            new(Speaker.Tock, "Is there a boss that I can simply talk to?"),
        ],
        ["rigs-end"] =
        [
            new(Speaker.Tock, "It flies again, and nobody gives it orders."),
            new(Speaker.Dot, "Six hearths safe! One more mask, Tock. It is in the woods where the sun never comes."),
        ],
        ["woods-start"] =
        [
            new(Speaker.Dot, "Murmur Woods. It is always night here. The trees make their own light."),
            new(Speaker.Tock, "The path ends at a gap."),
            new(Speaker.Dot, "Strike the lamp beside it. In these woods, light is a thing that you can walk on."),
        ],
        ["woods-grove"] =
        [
            new(Speaker.Dot, "Three lamps, and each one makes a piece of the next bridge. They say that some lamps are hidden."),
            new(Speaker.Tock, "Who says that?"),
            new(Speaker.Dot, "The trees. They murmur. It is in the name."),
        ],
        ["woods-boss"] =
        [
            new(Speaker.Tock, "I only see one eye."),
            new(Speaker.Dot, "That is Hush, the owl of the night. Light the four lamps together, and it cannot see you!"),
            new(Speaker.Dot, "But it blows them out. So be quick!"),
        ],
        ["woods-end"] =
        [
            new(Speaker.Dot, "Seven hearths safe, and all the masks are broken. Only ours is missing now, and the hundred others."),
            new(Speaker.Grasp, "Enough. The Perfect World wakes up tonight. Every sun will pay its share."),
            new(Speaker.Tock, "Dot, find me that world."),
            new(Speaker.Dot, "It is the only one with a sign that says perfect."),
        ],
        [TreasureSpec.GetTalk(Treasure.Compass)] =
        [
            new(Speaker.Tock, "A Star Compass! It still points at something."),
            new(Speaker.Dot, "It shows the hidden stars and the treasures that are near. Every world hides a treasure like this one."),
        ],
        [TreasureSpec.GetTalk(Treasure.Magnet)] = [new(Speaker.Dot, "A Lucky Magnet! Cogs will fly to you from far away, and more of them."), new(Speaker.Tock, "My knees fly to it too.")],
        [TreasureSpec.GetTalk(Treasure.Spring)] = [new(Speaker.Dot, "A Cloud Spring! Now you can jump three times."), new(Speaker.Tock, "One, two, cloud. Easy.")],
        [TreasureSpec.GetTalk(Treasure.Toaster)] = [new(Speaker.Tock, "Dot. It is a toaster. A golden one."), new(Speaker.Dot, "It makes ammo! Slowly, and a little brown. All your weapons fill themselves now.")],
        [TreasureSpec.GetTalk(Treasure.Sunstone)] = [new(Speaker.Dot, "A Sunstone! It is warm like a holiday."), new(Speaker.Dot, "It repairs you slowly when nobody fights.")],
        [TreasureSpec.GetTalk(Treasure.Umbrella)] = [new(Speaker.Tock, "An umbrella, made of one leaf."), new(Speaker.Dot, "Hold the jump button, and you glide much farther with it.")],
        [TreasureSpec.GetTalk(Treasure.Ember)] = [new(Speaker.Dot, "An Ember Heart! It never gets cold."), new(Speaker.Dot, "It saves you from one defeat, once for each goal. Please do not test it.")],
        [TreasureSpec.GetTalk(Treasure.Coil)] = [new(Speaker.Tock, "The hammer hums."), new(Speaker.Dot, "That is the Storm Coil! Now each blow also hits everybody around you.")],
        [TreasureSpec.GetTalk(Treasure.Lens)] = [new(Speaker.Dot, "A Moon Lens! Your weapons see their mistakes now."), new(Speaker.Dot, "They learn much faster with it.")],
        ["foundry-start"] =
        [
            new(Speaker.Dot, "This is it. No trees, no wind, no dust. Only his name on every wall."),
            new(Speaker.Tock, "It is not a world. It is a machine that eats worlds."),
            new(Speaker.Dot, "Then it needs a repair. A big one. With the hammer."),
        ],
        ["foundry-guard"] = [new(Speaker.Grasp, "You broke my line of robots! Do you know how many forms I must fill in now?")],
        ["foundry-core"] =
        [
            new(Speaker.Dot, "The hearths are behind that gate. Buy what you need, because there is no stall after this one."),
            new(Speaker.Tock, "Dot, if this goes wrong..."),
            new(Speaker.Dot, "Then I want the hammer. Now go!"),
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
            new(Speaker.Narrator, "A crab waved, a snail slept, and a bear asked for one more game of ball."),
            new(Speaker.Narrator, "Magnate Grasp got a world of his own at last. It is four meters wide, and it has a window."),
            new(Speaker.Dot, "So. What do we repair tomorrow?"),
            new(Speaker.Tock, "The toaster."),
        ]
    };

    public static IReadOnlyList<Line> Get(string talk)
    {
        return s_talks.TryGetValue(talk, out var lines) ? lines : s_far[talk];
    }

    public static string GetName(Speaker speaker)
    {
        return speaker == Speaker.Grasp ? "Magnate Grasp" : speaker.ToString();
    }
}
