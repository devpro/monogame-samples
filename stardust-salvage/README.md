# Stardust Salvage

![The fight for the hearth of Lantern Yard](screenshot.png)

An adventure of two robots, with a start, an end and three bosses.
Every world has a hearth, which keeps it warm.
Magnate Orlo Grasp steals them to build a perfect world for himself, and Tock and Dot go to bring them back.

- **Lantern Yard**: the home moon, where Tock learns to run, strike and shoot.
- **Ember Dunes**: an open desert to explore. Three power cells open the canyon, where Old Sawtooth swims under the sand.
- **Halcyon Heights**: a city above the clouds, with moving platforms and rails to ride. The Auditor guards it from the air.
- **The Perfect World**: the factory of Grasp, who waits in a machine of his own.

The light in the world and the arrow on the screen always show the next place to go.
The game saves after each goal, and a fall or a defeat only brings Tock back a few steps.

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

The colors stay soft, and nothing flashes.

## Controls

Key                 | Xbox game pad        | Action
--------------------|----------------------|----------------------------------------------------------------
W, A, S, D          | Left stick           | Run
Mouse, left, right  | Right stick          | Turn the camera
Space               | A                    | Jump, jump again in the air, then hold it to glide
Shift               | B                    | Dash, which passes through the shots
E                   | X                    | Strike with the wrench, or open the stall
Left click, F       | Right trigger        | Fire, also while it is held
Right click, C      | Left trigger         | Aim
Tab, held           | Y, held              | Choose a weapon, while the time almost stops
Q, R, wheel, 1 to 6 | LB, RB               | Change the weapon at once
Enter, Escape       | Start or Back        | Pause
F11                 | Right stick, pressed | Switch to full screen and back

The keys are read by their position: on an AZERTY keyboard, run with Z, Q, S, D.

## Saved game

The tale is a JSON file, and the game starts anew without it:

- Windows: `%LOCALAPPDATA%\monogame-samples\stardust-salvage.json`
- Linux: `~/.local/share/monogame-samples/stardust-salvage.json`

## Code

File                                    | Role
----------------------------------------|---------------------------------------------------------------
`Chapters.cs`, `Zone.cs`, `Rail.cs`     | Build the four worlds, their goals and their rails
`Story.cs`                              | Holds the talks
`Mission.cs`                            | Holds the rules: goals, shots, loot, health
`Hero.cs`                               | Moves the hero: run, jumps, glide, dash, wrench, rails
`Weapon.cs`, `Profile.cs`               | Describe the weapons, the prices and what the hero owns
`Foe.cs`, `Boss.cs`                     | Move the enemies and the three bosses
`Shot.cs`, `Target.cs`                  | Describe what flies, and what can be hit
`SaveFile.cs`                           | Keeps the profile on the disk
`ZoneView.cs`, `Cast.cs`, `Effects.cs`  | Draw the world, the characters, the shots and the sparks
`Rig.cs`                                | Gives a size to the models, whose packs use different units
`ChaseCamera.cs`                        | Follows the hero, and looks up at a boss that flies
`SalvageHud.cs`                         | Draws the health, the talks, the weapons and the stall
`Score.cs`, `SalvageSounds.cs`          | Write the music, and add the drums in a fight
`StardustSalvageGame.cs`                | Reads the keys, the mouse and the game pad, and draws

In the tests, `Pilot.cs` plays each world to its end at two frame rates, and beats the three bosses.

With `--screenshot`, the seed chooses the place: 23 is the world 2 and its goal 3, both counted from zero, and 423 does the same with the weapon 4.

## Credits

The models are unchanged, and their licences are next to them in `Assets`.
The robots of GDQuest are not for commercial use, so this sample is not either.

Model                                      | Author                                                                                                 | Licence
-------------------------------------------|--------------------------------------------------------------------------------------------------------|----------------
Tock, the body of the last boss            | Tomás Laulhé (Quaternius), [RobotExpressive](https://github.com/mrdoob/three.js/tree/dev/examples/models/gltf/RobotExpressive) | CC0 1.0
Dot, the soldiers, the beetles, the bees   | [GDQuest](https://github.com/gdquest-demos/godot-4-3D-Characters)                                      | CC-BY-NC-SA 4.0
The large robots                           | Juan Linietsky and Fernando Miguel Calabró, [Godot TPS demo](https://github.com/godotengine/tps-demo)  | CC-BY 3.0
The shark, the saucer, Grasp, the barrels  | [Babylon.js Assets](https://github.com/BabylonJS/Assets)                                               | CC-BY 4.0
The rocket, the mushrooms                  | [Polygonal Mind](https://github.com/ToxSam/cc0-models-Polygonal-Mind)                                  | CC0 1.0
The weapons, the sounds                    | [Kenney](https://kenney.nl), [Starter Kit FPS](https://github.com/KenneyNL/Starter-Kit-FPS) and [3D Platformer](https://github.com/KenneyNL/Starter-Kit-3D-Platformer) | CC0 1.0

The colors of the soldiers, the large robots and the bosses are changed when they are drawn.
The sounds are converted from OGG to WAV, which MonoGame reads without a content pipeline.
The music, the landscapes and the other objects are made by the code of the sample.
