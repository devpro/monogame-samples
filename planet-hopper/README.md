# Planet hopper

![The Lanternmaw, the boss of Deepglow](screenshot.png)

A platform game over the floating islands of six planets, with three levels each.
Reach the ship on the last island, and collect the coins on the way.

Planet    | Levels                                           | What is new                                                    | Foe      | Boss
----------|--------------------------------------------------|----------------------------------------------------------------|----------|-----------------------------------------------------------------
Rust Reef | Ferry Road, Geyser Field, The Old Garden         | Ferries over the void, geysers that throw the hero             | Tumbler  | Grandmoss: bounce on a bubble up to its flowers
Galewood  | First Wind, The Wind Road, The Moth's Nest       | Winds that lift a glide, or carry it aside                     | Flutter  | Duskwing: rise in a wind, then land on its back
Hushmoon  | Far Stones, Twin Moons, The Silent Quarry        | Low gravity, stones that change with each jump from the ground | Shade    | Hornhush: make it run into a crystal, then spin
Whitehorn | The Long Climb, Snowball Slope, The Giant's Door | Slippery snow, snowballs that roll down                        | Curler   | Old Rime: spin to send its snowballs back
Tidebloom | Jelly Bay, The Slow Tide, The Crab's Throne      | Jellyfish, a sea that goes up and down with its rafts          | Clam     | Baron Pinch: spin at its stuck claw, then climb before the flood
Deepglow  | The First Dive, The Bell Gates, The Dark Lantern | A world under water: swim, and ring the bells of the gates     | Puffling | Lanternmaw: blow a bubble into its mouth, then spin

The menu shows the best time and the most coins of each level, and every level is open from the start.
The crates hold more coins, and the red platforms fall soon after the hero lands on them.
A fall costs only time: the hero comes back to the last island.

The grumbles walk after the hero, and the puffcaps blow spores.
The tumblers roll straight, the flutters dive, and the shades come only behind the back of the hero.
A spin sends a curler over the ground, a clam is weak while it is open, and a puffling while it has no spikes.
A bubble lifts a creature, which pops when the hero touches it, spins next to it or bounces on it.
The hero has four hearts, and ten coins give one back.

The stall of each level sells a magnet, a beetle drone and one more heart.
The magnet pulls the coins from far away, and the creatures look at the drone instead of the hero.
A gadget grows when it is used: the bubbles become three, and the drone ends in a burst of bubbles.
The coins, the hearts, the gadgets and the records are saved for the next game.

The ship leaves when the boss is calm, and each boss needs three hits.

The colors stay soft, and nothing flashes.

## Controls

Key                | Xbox game pad        | Action
-------------------|----------------------|----------------------------------------------------------------------------------
W, A, S, D         | Left stick           | Run
Mouse              | Right stick          | Turn the camera
Left, right        |                      | Turn the camera, without a mouse
Space, right click | A                    | Jump, jump again in the air, then hold it to glide. In the water, hold it to rise
Left click, E      | X or B               | Spin, which breaks the crates and hits the creatures
F                  | Right trigger or RB  | Blow a bubble, toward the nearest creature ahead
R                  | Left trigger or LB   | Send the drone ahead
E, at the stall    | X or B               | Look at the goods: up, down, then Space or A to buy
Enter, Escape      | Start or Back        | Pause
F10                |                      | Set the picture
F11                | Right stick, pressed | Switch to full screen and back

Many keyboards cannot send the space bar with several directions: the right click then makes the glide easier to steer.
The keys are read by their position: on an AZERTY keyboard, run with Z, Q, S, D.

## Saved game

The backpack is a JSON file, and the game starts anew without it:

- Windows: `%LOCALAPPDATA%\monogame-samples\planet-hopper.json`
- Linux: `~/.local/share/monogame-samples/planet-hopper.json`

## Code

File                  | Role
----------------------|--------------------------------------------------------------------------------------------------------------------
`Planet.cs`           | Describes the planets: name, colors, weather, gravity
`Level.cs`            | Lists the levels of each planet
`Course.cs`           | Holds the islands, the winds, the crates and the coins of a level, with one more file for the levels of each planet
`Blocks.cs`           | Moves the ferries, the rafts, the moon stones, the gates, the geysers and the snowballs
`Hero.cs`             | Moves the hero: run, jumps, glide, spin, swim
`Adventure.cs`        | Holds the rules: coins, crates, health, falls, end
`Backpack.cs`         | Holds the purse, the hearts, the gadgets and the prices
`Creature.cs`         | Describes the creatures, the bubbles, the spores and the drone
`Wildlife.cs`         | Holds the rules of the fights, and `Wildlife.Foes.cs` the moves of each creature
`Boss.cs`             | Holds what all bosses share, and each boss has its own file, such as `Hornhush.cs`
`SaveFile.cs`         | Keeps the backpack on the disk
`CreatureView.cs`     | Draws the creatures, the stall and the drone with facets
`BossView.cs`         | Draws the bosses
`Flora.cs`            | Draws the plants and the stones of each planet
`WaterView.cs`        | Draws the sea and the ground under it
`LightView.cs`        | Draws the soft lights: lamps, rays, moons, northern lights
`FollowCamera.cs`     | Follows the hero, and stays out of the walls
`HopperSounds.cs`     | Plays the sounds
`PlanetHopperGame.cs` | Reads the keys, the mouse and the game pad, and draws

In the tests, `Pilot.cs` plays each level to its end at several frame rates, and `BossPilots.cs` calms the bosses.
This proves that every jump is possible, and that every fight can be won.

## Credits

The creatures, the bosses, the plants, the stall and the drone are drawn by the code of the sample.
The models and the sounds are free to use under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/):

- The hero and the space base are made by [Kay Lousberg](https://www.kaylousberg.com),
  in [KayKit Adventurers](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0) and [KayKit Space Base Bits](https://github.com/KayKit-Game-Assets/KayKit-Space-Base-Bits-1.0).
- The platforms, the coins and the sounds are made by [Kenney](https://kenney.nl),
  in [Starter Kit 3D Platformer](https://github.com/KenneyNL/Starter-Kit-3D-Platformer), as its README states.
  The sounds are converted from OGG to WAV, which MonoGame reads without a content pipeline.
