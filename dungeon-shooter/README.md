# Dungeon shooter

![A fight with the skeletons](screenshot.png)

A first-person shooter on three generated floors.
Find the key, open the door, and beat the Bone King, who keeps the last key.
The skeletons sleep until they see the hero or hear a shot, and a barrel explodes when it is hit.

The lights stay soft: there is no white flash, and a hit only reddens the borders of the screen.

## Controls

Key                | Xbox game pad        | Action
-------------------|----------------------|---------------------------------------
W, A, S, D         | Left stick           | Move
Mouse              | Right stick          | Aim
Left click, Space  | Right trigger        | Fire
1, 2, 3            |                      | Take the blaster, the repeater or the staff
E, mouse wheel     | Y or RB              | Take the next weapon
Page up, page down |                      | Change the speed of the mouse
Left, right        |                      | Turn, without a mouse
Enter              | Start                | Start again, once the hero is dead
F10                |                      | Set the picture
F11                | Right stick, pressed | Switch to full screen and back
Escape             | Back                 | Quit

The keys are read by their position: on an AZERTY keyboard, move with Z, Q, S, D and choose a weapon with &, é, ".

## Code

File                    | Role
------------------------|------------------------------------------------------------------
`Level.cs`              | Generates a floor, stops the bodies and the shots at the walls
`Entities.cs`           | Describes the monsters, the weapons and the objects
`Player.cs`             | Moves the player, holds the health and the weapons
`Battle.cs`             | Holds the rules: shots, monsters, explosions, key and door
`Torches.cs`            | Places the torches and computes their light
`LevelMesh.cs`          | Builds a floor from the models, with the light in its vertices
`MonsterView.cs`        | Animates a monster from its state
`ShooterSounds.cs`      | Plays the sounds, from the side where they are
`DungeonShooterGame.cs` | Reads the keys, the mouse and the game pad, and draws

In the tests, `Bot.cs` plays every floor to its end, which proves that a generated floor can be won.

## Credits

The models and the sounds are free to use under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/):

- The dungeon and the skeletons are made by [Kay Lousberg](https://www.kaylousberg.com),
  in [KayKit Dungeon Remastered](https://github.com/KayKit-Game-Assets/KayKit-Dungeon-Remastered-1.0) and [KayKit Skeletons](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0).
- The blasters and the sounds are made by [Kenney](https://kenney.nl), in [Starter Kit FPS](https://github.com/KenneyNL/Starter-Kit-FPS),
  as its README states.
  The sounds are converted from OGG to WAV, which MonoGame reads without a content pipeline.
