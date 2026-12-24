namespace StardustSalvage;

/// <summary>
/// Holds the words of the far worlds, and of the friends who ask for help.
/// </summary>
public static partial class Story
{
    private static readonly Dictionary<string, Line[]> s_far = new()
    {
        ["moon-start"] =
        [
            new(Speaker.Dot, "Featherfall! The smallest moon with a hearth. It forgot how to be heavy."),
            new(Speaker.Tock, "My feet feel like balloons."),
            new(Speaker.Dot, "So jump! That gap looks wide, but here it is only a long step."),
        ],
        ["moon-cells"] =
        [
            new(Speaker.Dot, "Three crystals feed the bridge of light. Somebody put them on top of the rocks."),
            new(Speaker.Tock, "Somebody tall?"),
            new(Speaker.Dot, "Somebody who jumps. Jump twice, and the top of a rock is nothing."),
        ],
        ["moon-bridge"] = [new(Speaker.Dot, "The bridge is awake! Walk to the other side. Slowly, or you will fly over it.")],
        ["moon-boss"] =
        [
            new(Speaker.Tock, "Dot. The hill has eyes."),
            new(Speaker.Dot, "That is Boingo, the guardian! And that is a mask of Grasp on its face."),
            new(Speaker.Dot, "It lands hard, so jump over its waves. After a few hops it has no breath left. Then shoot!"),
        ],
        ["moon-end"] = [new(Speaker.Dot, "Boingo is free! Look, it is smiling. I think it is smiling."), new(Speaker.Tock, "The hearth is still here. It weighs nothing at all.")],
        ["fair-start"] =
        [
            new(Speaker.Dot, "The Merryweather Fair! I came here when I was a very small robot."),
            new(Speaker.Tock, "Where is everybody?"),
            new(Speaker.Dot, "Grasp calls fun a waste of time. Win the shooting gallery, and the fair wakes up again!"),
        ],
        ["fair-wheel"] =
        [
            new(Speaker.Dot, "The wheel turns! Wait on the wooden step, and jump on a cabin when it is low."),
            new(Speaker.Dot, "At the top, walk off to the stage. Do not look down. I always look down."),
        ],
        ["fair-stage"] = [new(Speaker.Grasp, "This show is closed! My soldiers will now play a sad song, very badly."), new(Speaker.Tock, "Then I play the drums.")],
        ["fair-boss"] =
        [
            new(Speaker.Dot, "Madame Trumpo, the star of the circus! The mask makes her angry."),
            new(Speaker.Tock, "She is large, for a star."),
            new(Speaker.Dot, "She never passes a podium without a bow. Stand behind one when she runs, and shoot while she bows!"),
        ],
        ["fair-end"] = [new(Speaker.Dot, "She remembers her whole show! She wants you to come back for it."), new(Speaker.Tock, "Two tickets, please. And the hearth.")],
        ["peak-start"] =
        [
            new(Speaker.Dot, "Kettle Peak. The lava here is as warm as soup, if the soup is very angry."),
            new(Speaker.Tock, "Can we swim in it?"),
            new(Speaker.Dot, "Once. Take the raft. It waits a little on each side."),
        ],
        ["peak-forge"] = [new(Speaker.Tock, "Somebody uses the old forge."), new(Speaker.Dot, "Grasp makes his masks here! Clear the place, and there will be no new ones.")],
        ["peak-air"] = [new(Speaker.Dot, "Hot air goes up, and so do you. Jump into it, jump again, and hold the button to glide.")],
        ["peak-boss"] =
        [
            new(Speaker.Dot, "Cindertail swims in the lava, and shots do little there."),
            new(Speaker.Tock, "Then I wait."),
            new(Speaker.Dot, "It jumps out to bite you. After that it has to cool on the rock. This is your moment!"),
        ],
        ["peak-end"] = [new(Speaker.Tock, "It curls up like a cat."), new(Speaker.Dot, "A cat that is eleven meters long. Take the hearth, and mind the tail.")],
        [TreasureSpec.GetTalk(Treasure.Slippers)] = [new(Speaker.Tock, "Slippers. With small moons on them."),
            new(Speaker.Dot, "Moon Slippers! Your first jump goes higher now, in every world.")],
        [TreasureSpec.GetTalk(Treasure.Drum)] = [new(Speaker.Dot, "The Big Drum of the parade! Jump, then strike with the hammer."),
            new(Speaker.Dot, "The slam reaches much farther with it. BOOM! I love it.")],
        [TreasureSpec.GetTalk(Treasure.Shell)] = [new(Speaker.Dot, "A Cinder Shell! It is hard, and still warm."), new(Speaker.Dot, "Every hit hurts you less with it.")],

        ["quest-0-early"] = [new(Speaker.Friend, "Oh, hello, Tock. I lost something. But you look busy, so come back a little later.")],
        ["quest-0-ask"] =
        [
            new(Speaker.Friend, "Tock! I sneezed, and all the buttons of my coat flew away. Five buttons!"),
            new(Speaker.Tock, "You do not wear a coat, Morel."),
            new(Speaker.Friend, "Of course not. It has no buttons! They must be somewhere on the grass around the yard."),
        ],
        ["quest-0-wait"] = [new(Speaker.Friend, "Five buttons, Tock. Follow the golden light. I will wait here. I am a mushroom.")],
        ["quest-0-done"] = [new(Speaker.Friend, "My buttons! All five! Take this, I grew it myself."), new(Speaker.Tock, "You grew cogs?"),
            new(Speaker.Friend, "It was a strange spring.")],
        ["quest-0-after"] = [new(Speaker.Friend, "Look how well my coat closes! You cannot see it, but it does.")],
        ["quest-1-ask"] =
        [
            new(Speaker.Friend, "Psst. Robot. My cousins in the dunes are thirsty, and I cannot leave my pot."),
            new(Speaker.Friend, "Carry the water through the nine rings before it dries! The time starts at the first ring."),
        ],
        ["quest-1-wait"] = [new(Speaker.Friend, "Go to the first ring. The water waits, but the sun does not.")],
        ["quest-1-done"] = [new(Speaker.Friend, "They drank all of it! One of them made a flower. He is ninety years old!")],
        ["quest-1-after"] = [new(Speaker.Friend, "I would hug you. You would not like it.")],
        ["quest-2-ask"] =
        [
            new(Speaker.Friend, "You there, with the hammer. I ordered no balloons for my party, and I have eight."),
            new(Speaker.Friend, "Shoot them all, quickly. They clash with my feathers. The time starts at the first one."),
        ],
        ["quest-2-wait"] = [new(Speaker.Friend, "I still see balloons. Everybody sees balloons.")],
        ["quest-2-done"] = [new(Speaker.Friend, "Finally, an empty sky with only me in front of it. Splendid."), new(Speaker.Tock, "You are welcome.")],
        ["quest-2-after"] = [new(Speaker.Friend, "You may look at my feathers for one more minute.")],
        ["quest-3-ask"] =
        [
            new(Speaker.Friend, "I am Number Seven. I guard this door. I do not like this door."),
            new(Speaker.Friend, "I want to go home, but three large guards watch me. Can you talk to them? With the hammer?"),
        ],
        ["quest-3-wait"] = [new(Speaker.Friend, "They are still here. I pretend that I do not know you.")],
        ["quest-3-done"] = [new(Speaker.Friend, "No more guards! I have a name, you know. It is Biscuit."), new(Speaker.Dot, "Biscuit! There is room for you in the ship.")],
        ["quest-3-after"] = [new(Speaker.Friend, "I will wait at the ship, Tock. A good dog waits well.")],
        ["quest-4-ask"] =
        [
            new(Speaker.Friend, "Ahoy! Captain Shelby, forty years at sea, and today a wave took my collection."),
            new(Speaker.Friend, "Five shells, on this island and the next one. I would swim, but I just had lunch."),
        ],
        ["quest-4-wait"] = [new(Speaker.Friend, "Five shells, sailor! Mind the water. It is full of water.")],
        ["quest-4-done"] = [new(Speaker.Friend, "All five, and not one is broken! You are an honorary turtle now.")],
        ["quest-4-after"] = [new(Speaker.Friend, "Listen to this shell. You can hear me in it, complaining.")],
        ["quest-5-ask"] =
        [
            new(Speaker.Friend, "I built that dam. Nine years! And now robots steal my wood to make chairs."),
            new(Speaker.Tock, "Chairs for whom?"),
            new(Speaker.Friend, "They are robots, they never sit! Chase them away, please. There, behind you!"),
        ],
        ["quest-5-wait"] = [new(Speaker.Friend, "I hear them chew on my best log!")],
        ["quest-5-done"] = [new(Speaker.Friend, "Ha! They ran like water. I will name the next dam after you: the Tock Dam."), new(Speaker.Dot, "Do not say it too fast.")],
        ["quest-5-after"] = [new(Speaker.Friend, "Nine more years, and it will be even better.")],
        ["quest-6-ask"] =
        [
            new(Speaker.Friend, "You walk like somebody who has never slid. Want to learn from the champion?"),
            new(Speaker.Friend, "Nine rings, from the village and over the lake. On the ice, turn early! The time starts at the first ring."),
        ],
        ["quest-6-wait"] = [new(Speaker.Friend, "The first ring is right there. My grandmother is faster, and she is an egg.")],
        ["quest-6-done"] = [new(Speaker.Friend, "What a run! I was the champion for six winters. Now I am the trainer of the champion!")],
        ["quest-6-after"] = [new(Speaker.Friend, "Bend your knees. Do you have knees?")],
        ["quest-7-ask"] =
        [
            new(Speaker.Friend, "Squeak! The storm blew my toolbox open. Four tools, on this deck and the next ones!"),
            new(Speaker.Friend, "Without them, this rig falls into the clouds. Not today. Perhaps on Tuesday."),
        ],
        ["quest-7-wait"] = [new(Speaker.Friend, "One tool is high, where the wind goes. I am small, the wind likes me too much.")],
        ["quest-7-done"] = [new(Speaker.Friend, "My wrench! My other wrench! The rig is safe until next year!"), new(Speaker.Tock, "I had the same wrench. It was a good wrench.")],
        ["quest-7-after"] = [new(Speaker.Friend, "Do not touch that bolt. That one is important. All of them are.")],
        ["quest-8-ask"] =
        [
            new(Speaker.Friend, "Oh. A visitor. I was sleeping. No, I was trying to."),
            new(Speaker.Friend, "Five robots make a terrible noise over there. Could you make them... quiet?"),
        ],
        ["quest-8-wait"] = [new(Speaker.Friend, "I still hear them. Clank. Clank. Yawn.")],
        ["quest-8-done"] = [new(Speaker.Friend, "Listen. Nothing. What a beautiful song."), new(Speaker.Dot, "He is asleep already!")],
        ["quest-8-after"] = [new(Speaker.Friend, "Zzz... five more minutes... zzz.")],
        ["quest-9-ask"] =
        [
            new(Speaker.Friend, "Hop, hello! I threw a carrot in the air this morning, and it never came down!"),
            new(Speaker.Friend, "So I threw four more, to look for it. Can you find my five moon carrots? Some are on the rocks."),
        ],
        ["quest-9-wait"] = [new(Speaker.Friend, "Here, high is easy! One carrot is on a rock in the west, and one across the gap.")],
        ["quest-9-done"] = [new(Speaker.Friend, "Five carrots! Tonight there is soup. It will float, so bring a net!")],
        ["quest-9-after"] = [new(Speaker.Friend, "I tied my carrots to a stone. Now the stone floats too.")],
        ["quest-10-ask"] =
        [
            new(Speaker.Friend, "Ladies, gentlemen and robots! The great parade needs somebody to lead it. You!"),
            new(Speaker.Friend, "Nine rings around the tents, before the music ends. The time starts at the first ring!"),
        ],
        ["quest-10-wait"] = [new(Speaker.Friend, "The public is waiting! I am the public today, but I am waiting.")],
        ["quest-10-done"] = [new(Speaker.Friend, "Bravo! What a parade! I laughed, I cried, I ate a banana!")],
        ["quest-10-after"] = [new(Speaker.Friend, "Same time tomorrow? And the day after tomorrow?")],
        ["quest-11-ask"] =
        [
            new(Speaker.Friend, "Mind the washing, dear! It dries in one minute here. It also burns in two."),
            new(Speaker.Friend, "Those eight fire balloons fly much too near. Shoot them before my sheets catch fire!"),
        ],
        ["quest-11-wait"] = [new(Speaker.Friend, "The balloons, dear! I have only one good sheet left.")],
        ["quest-11-done"] = [new(Speaker.Friend, "Not one black spot! You are a good robot. Here, for your pocket."), new(Speaker.Tock, "I have no pocket."),
            new(Speaker.Friend, "I will knit you one, dear.")],
        ["quest-11-after"] = [new(Speaker.Friend, "Put on something warm, dear. No, wait. Do not.")],
        ["quest-all"] =
        [
            new(Speaker.Dot, "Tock! You helped a friend in every world. They all put their cogs together, and they sent you this."),
            new(Speaker.Tock, "My hammer. It is made of gold!"),
            new(Speaker.Dot, "The Golden Hammer! It hits half as hard again. I cried on it a little, but it does not rust."),
        ]
    };
}
