# Stardust Salvage

![Tock and Dot beside their ship in Lantern Yard](screenshot.png)

An adventure of two robots, with a start, an end, twelve worlds and eleven bosses.
Every world has a hearth, which keeps it warm.
Magnate Orlo Grasp steals them to build a perfect world for himself, and Tock and Dot go to bring them back.

- **Lantern Yard**: the home moon, where Tock learns to run, strike and shoot.
- **Ember Dunes**: an open desert to explore. Three power cells open the canyon, where Old Sawtooth swims under the sand.
- **Featherfall**: a small moon where everything is light, and a jump goes far. Boingo the frog jumps even higher.
- **Palmira Isles**: sun and a warm sea. Large flowers throw Tock up to the high rocks, and King Clack stops the shots with his claws.
- **Gullmere Valley**: rain over a drowned village. The keys of the dam let the water go away, and Mudwick rolls where the river was.
- **Halcyon Heights**: a city above the clouds, with moving platforms and rails to ride. The Auditor guards it from the air.
- **Merryweather Fair**: a fun fair at dusk. The large wheel is a lift, the roller coaster is a road, and Madame Trumpo charges between the podiums.
- **Frostbell**: snow, and a frozen lake to slide on. Fires open the pass to Grumblefrost, who does not like his own snowballs.
- **The Tempest Rigs**: platforms in a storm. Rising air carries a glide from one to the next, up to the dragon Skyrend.
- **Kettle Peak**: a volcano. A raft and hot air pass over the lava, where Cindertail swims.
- **Murmur Woods**: night. Each lamp that Tock strikes makes a bridge of light, and Hush the owl blows them out.
- **The Perfect World**: the factory of Grasp, who waits in a machine of his own.

The light in the world and the arrow on the screen always show the next place to go.
The game saves after each goal and at the stall, with a note on the screen, and a fall or a defeat only brings Tock back a few steps.

## Treasures

Each world hides a treasure at the end of a side path, which the tale never needs.
It gives something for the rest of the tale, such as a third jump, a longer glide or cogs that come from far away.
The first one, in Lantern Yard, shows the stars and the treasures that are near.

The page **Worlds and treasures**, in the menu and in the pause, shows what is found in each world.
It also brings Tock back to a world that he knows, and the tale waits for him.
The ship does the same: beside it, the strike button opens the list of the worlds.

## Quests

In each world, a friend near the ship waits for help, under a gold sign.
The strike button starts the talk, and a gold arrow shows the way: lost things to find, rings to run through, targets to shoot or enemies to stop.
A quest gives cogs and glass, and a race that is lost can start again.
A quest that is not finished starts anew after Tock leaves the world.
The help of all twelve friends turns the hammer to gold, and it hits harder.

## Weapons

The enemies and the crates drop cogs, which buy weapons, ammo and armor at the stall of Dot, under the green sign.
A weapon learns from each hit, and changes its name and its power at level five.
Pieces of glass buy more power, larger pockets or a faster pace: the enemies hide some, and each world has three hidden stars that give two.

Weapon  | Use
--------|--------------------------------------------------------------
Sparker | Fast and straight, for every day
Popper  | A bomb that flies in a curve, for groups
Jukebox | A music box that shoots records, and makes the enemies dance
Bee Jar | Bees that find the target by themselves
Ribbon  | A long light that jumps from one enemy to the next
Comet   | One slow shot with a very large blast

The hammer waits on the back of Tock, and three presses in a row make a combo: a swing, a blow from above, and a turn that hits everybody around.
In the air, the same button makes Tock turn over and slam the ground.
A shot finds the nearest enemy by itself, and a mark shows it while Tock fires.
A barrel explodes at the first hit, and hurts everybody near it, Tock too: it is safer to shoot it from far away.
While the aim button is held, it goes where the cross is, and the player chooses the target.

The colors stay soft, and nothing flashes.

## Controls

Key                 | Xbox game pad        | Action
--------------------|----------------------|----------------------------------------------------------------
W, A, S, D          | Left stick           | Run
Mouse, left, right  | Right stick          | Turn the camera
Space               | A                    | Jump, jump again in the air, then hold it to glide
Shift               | B                    | Dash, which passes through the shots
E                   | X                    | Strike with the hammer, talk, open the stall or take the ship
Left click, F       | Right trigger        | Fire, also while it is held
Right click, C      | Left trigger         | Aim freely with the cross
Tab, held           | Y, held              | Choose a weapon, while the time almost stops
Q, R, wheel, 1 to 6 | LB, RB               | Change the weapon at once
Enter, Escape       | Start or Back        | Pause
F10                 |                      | Set the picture
F11                 | Right stick, pressed | Switch to full screen and back

The keys are read by their position: on an AZERTY keyboard, run with Z, Q, S, D.

## Saved game

The tale is a JSON file, and the game starts anew without it:

- Windows: `%LOCALAPPDATA%\monogame-samples\stardust-salvage.json`
- Linux: `~/.local/share/monogame-samples/stardust-salvage.json`

## Code

File                                    | Role
----------------------------------------|---------------------------------------------------------------
`Chapters.cs`, `Zone.cs`, `Rail.cs`     | Build the worlds, their goals and their rails
`Chapters.Weather.cs`                   | Builds the worlds of the sun, the rain, the snow, the storm and the night
`Chapters.Far.cs`                       | Builds the moon, the fair and the volcano
`Treasure.cs`                           | Describes the treasures
`Quest.cs`                              | Holds the friends, their quests and the rules of a quest
`Story.cs`, `Story.Far.cs`              | Hold the talks
`Mission.cs`                            | Holds the rules: goals, shots, loot, health
`Hero.cs`                               | Moves the hero: run, jumps, glide, dash, hammer, rails
`Weapon.cs`, `Profile.cs`               | Describe the weapons, the prices and what the hero owns
`Foe.cs`, `Boss.cs`, `Guardians.cs`     | Move the enemies, the bosses and the five guardians
`Guardians.Far.cs`                      | Moves the frog, the elephant and the salamander
`Shot.cs`, `Target.cs`                  | Describe what flies, and what can be hit
`SaveFile.cs`                           | Keeps the profile on the disk
`ZoneView.cs`, `Cast.cs`, `Effects.cs`  | Draw the world, the characters, the shots and the sparks
`WeatherView.cs`                        | Draws the water, the rain, the snow, the wind, the fireflies, the lanterns and the embers
`Scenery.cs`                            | Fills a world with landmarks, plants and rocks, and leaves the way free
`PropModel.cs`                          | Reads the small models of the scenery
`Wildlife.cs`, `Traffic.cs`             | Move the animals, and the ships in the sky
`HeroBody.cs`                           | Mixes the animations of Tock, and points the arm at the target
`Blow.cs`, `BlowPose.cs`                | Describe the three blows, and put the moves of another character on the body of Tock
`Hammer.cs`                             | Draws the hammer
`Ship.cs`                               | Draws the ship
`Floors.cs`, `GroundMesh.cs`            | Compute and draw the matter of the ground: earth, sand, snow and metal plates
`Wreck.cs`, `Shard.cs`                  | Break a beaten enemy into pieces of its own body, and move them
`Shop.cs`                               | Holds the choices in the stall, and says what each press does
`Hints.cs`                              | Decides when the advice about a button is shown
`Creature.cs`                           | Bends the bones of the guardians and the friends, whose models have no animation
`Rig.cs`                                | Gives a size to the models, whose packs use different units
`ChaseCamera.cs`                        | Follows the hero, and looks up at a boss that flies
`Canvas.cs`                             | Draws the texts and the panels at the true size of the window
`SalvageHud.cs`                         | Draws the health, the talks, the weapons and the stall
`Score.cs`, `SalvageSounds.cs`          | Write the music, and add the drums in a fight
`StardustSalvageGame.cs`                | Reads the keys, the mouse and the game pad, and draws

In the tests, `Pilot.cs` plays each world to its end at two frame rates, beats the bosses, reaches the treasures and does the quests.

With `--screenshot`, the seed chooses the place: 23 is the world 2 and its goal 3, both counted from zero, and 423 does the same with the weapon 4.
The worlds 4 to 8 are the sun, the rain, the snow, the storm and the night, and 1000 more gives all the treasures.
The world 9 is the moon, and 10000 more counts ten worlds further: 10003 is the fair and 10013 is the volcano, both at the goal 3.

## Credits

The models are unchanged, and their licences are next to them in `Assets`.
The robots of GDQuest are not for commercial use, so this sample is not either.

Model                                                 | Author                                                                                                                                                                 | Licence
------------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------|----------------
The body of the last boss                             | Tomás Laulhé (Quaternius), [RobotExpressive](https://github.com/mrdoob/three.js/tree/dev/examples/models/gltf/RobotExpressive)                                         | CC0 1.0
Dot, the soldiers, the beetles, the bees              | [GDQuest](https://github.com/gdquest-demos/godot-4-3D-Characters)                                                                                                      | CC-BY-NC-SA 4.0
Tock, the large robots                                | Juan Linietsky and Fernando Miguel Calabró, [Godot TPS demo](https://github.com/godotengine/tps-demo)                                                                  | CC-BY 3.0
The shark, the saucer, Grasp, the barrels             | [Babylon.js Assets](https://github.com/BabylonJS/Assets)                                                                                                               | CC-BY 4.0
The moves of the hammer                               | Kay Lousberg, [KayKit Adventurers](https://kaylousberg.itch.io/kaykit-adventurers)                                                                                     | CC0 1.0
The mushrooms, guardians, friends, animals            | [Polygonal Mind](https://github.com/ToxSam/cc0-models-Polygonal-Mind)                                                                                                  | CC0 1.0
The weapons, the sounds                               | [Kenney](https://kenney.nl), [Starter Kit FPS](https://github.com/KenneyNL/Starter-Kit-FPS) and [3D Platformer](https://github.com/KenneyNL/Starter-Kit-3D-Platformer) | CC0 1.0

The scenery comes from the [Space Kit](https://kenney.nl/assets/space-kit) and the [Nature Kit](https://kenney.nl/assets/nature-kit) of Kenney, both CC0 1.0.
The font is [Kanit](https://github.com/cadsondemak/kanit), of the Kanit Project Authors, under the SIL Open Font License 1.1.
The texts are drawn with [FontStashSharp](https://github.com/FontStashSharp/FontStashSharp), under the Zlib licence.

The colors of the soldiers, the large robots and the bosses are changed when they are drawn.
The sounds are converted from OGG to WAV, which MonoGame reads without a content pipeline.
The music, the hammer, the ground and the other objects are made by the code of the sample.
