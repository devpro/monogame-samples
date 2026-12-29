# Planet hopper

![The first islands of a planet](screenshot.png)

A platform game over the floating islands of five planets.
Reach the ship on the last island, and collect the coins on the way.

- **Rust Reef**: a desert under the mountains, where the Grandmoss, an old and huge grumble, sleeps in front of the ship.
- **Galewood**: the wind lifts a hero that glides.
- **Hushmoon**: everything falls slowly, and the gaps are wide.
- **Whitehorn**: a mountain under the snow, where the ground is slippery.
- **Tidebloom**: an evening sea, whose jellyfish throw the hero back into the air.

The menu shows the best time and the most coins of each planet, and every planet is open from the start.
The crates hold more coins, and the red platforms fall soon after the hero lands on them.
A fall costs only time: the hero comes back to the last island.

The grumbles walk after the hero, and the puffcaps blow spores.
A bubble lifts a creature, which pops when the hero touches it, spins next to it or bounces on it.
The hero has four hearts, and ten coins give one back.

The stall of each planet sells a magnet, a beetle drone and one more heart.
The magnet pulls the coins from far away, and the creatures look at the drone instead of the hero.
A gadget grows when it is used: the bubbles become three, and the drone ends in a burst of bubbles.
The coins, the hearts, the gadgets and the records are saved for the next game.

The stomps of the Grandmoss send a wave to jump over, and it shakes small grumbles from its back.
A bounce on a bubble, then a second jump, reaches the flowers on its back: the ship leaves when they are all gone.

The colors stay soft, and nothing flashes.

## Controls

Key                | Xbox game pad        | Action
-------------------|----------------------|----------------------------------------------------------------
W, A, S, D         | Left stick           | Run
Mouse              | Right stick          | Turn the camera
Left, right        |                      | Turn the camera, without a mouse
Space, right click | A                    | Jump, jump again in the air, then hold it to glide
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
----------------------|---------------------------------------------------------------
`Planet.cs`           | Describes the planets: name, colors, weather, gravity, records
`Course.cs`           | Places the islands, the platforms, the winds, the jellyfish, the crates and the coins of each planet
`Hero.cs`             | Moves the hero: run, jumps, glide, spin
`Adventure.cs`        | Holds the rules: coins, crates, health, falls, end
`Backpack.cs`         | Holds the purse, the hearts, the gadgets and the prices
`Creature.cs`         | Describes the creatures, the bubbles, the spores and the drone
`Wildlife.cs`         | Moves the creatures, and holds the rules of the fights
`Boss.cs`             | Moves the Grandmoss and its waves, and holds the rules of its fight
`SaveFile.cs`         | Keeps the backpack on the disk
`CreatureView.cs`     | Draws the creatures, the stall and the drone with facets
`FollowCamera.cs`     | Follows the hero, and stays out of the walls
`HopperSounds.cs`     | Plays the sounds
`PlanetHopperGame.cs` | Reads the keys, the mouse and the game pad, and draws

In the tests, `Pilot.cs` plays each planet to its end at several frame rates, and `BossPilot.cs` calms the Grandmoss.
This proves that every jump is possible, and that the fight can be won.

## Credits

The creatures, the stall and the drone are drawn by the code of the sample.
The models and the sounds are free to use under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/):

- The hero and the space base are made by [Kay Lousberg](https://www.kaylousberg.com),
  in [KayKit Adventurers](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0) and [KayKit Space Base Bits](https://github.com/KayKit-Game-Assets/KayKit-Space-Base-Bits-1.0).
- The platforms, the coins and the sounds are made by [Kenney](https://kenney.nl),
  in [Starter Kit 3D Platformer](https://github.com/KenneyNL/Starter-Kit-3D-Platformer), as its README states.
  The sounds are converted from OGG to WAV, which MonoGame reads without a content pipeline.
