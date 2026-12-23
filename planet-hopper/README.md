# Planet hopper

![The hero jumps to the second island](screenshot.png)

A platform game over floating islands.
Reach the ship on the last island, and collect the coins on the way.
The crates hold more coins, and the red platforms fall soon after the hero lands on them.
A fall costs only time: the hero comes back to the last island.

The colors stay soft, and nothing flashes.

## Controls

Key                | Xbox game pad        | Action
-------------------|----------------------|----------------------------------------------------------------
W, A, S, D         | Left stick           | Run
Mouse              | Right stick          | Turn the camera
Left, right        |                      | Turn the camera, without a mouse
Space, right click | A                    | Jump, jump again in the air, then hold it to glide
Left click, E      | X or B               | Spin, which breaks the crates
Enter              | Start                | Play again, once the ship is reached
F11                | Right stick, pressed | Switch to full screen and back
Escape             | Back                 | Quit

Many keyboards cannot send the space bar with several directions: the right click then makes the glide easier to steer.
The keys are read by their position: on an AZERTY keyboard, run with Z, Q, S, D.

## Code

File                  | Role
----------------------|---------------------------------------------------------------
`Course.cs`           | Places the islands, the platforms, the crates and the coins
`Hero.cs`             | Moves the hero: run, jumps, glide, spin
`Adventure.cs`        | Holds the rules: coins, crates, falls, end
`FollowCamera.cs`     | Follows the hero, and stays out of the walls
`HopperSounds.cs`     | Plays the sounds
`PlanetHopperGame.cs` | Reads the keys, the mouse and the game pad, and draws

In the tests, `Pilot.cs` plays the course to its end at several frame rates, which proves that every jump is possible.

## Credits

The models and the sounds are free to use under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/):

- The hero and the space base are made by [Kay Lousberg](https://www.kaylousberg.com),
  in [KayKit Adventurers](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0) and [KayKit Space Base Bits](https://github.com/KayKit-Game-Assets/KayKit-Space-Base-Bits-1.0).
- The platforms, the coins and the sounds are made by [Kenney](https://kenney.nl),
  in [Starter Kit 3D Platformer](https://github.com/KenneyNL/Starter-Kit-3D-Platformer), as its README states.
  The sounds are converted from OGG to WAV, which MonoGame reads without a content pipeline.
