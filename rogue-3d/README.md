# Rogue 3D

![The hero in a dungeon](screenshot.png)

The hero goes down five levels to find the amulet.
Death is final, and every game has new levels.

## Controls

Key            | Xbox game pad        | Action
---------------|----------------------|---------------------------------------
Arrows or WASD | Left stick           | Move, or attack the monster in the way
Space          | A                    | Wait one turn
P              | X                    | Drink a potion
Enter          | Start                | Start again, once the game is over
F11            | Right stick, pressed | Switch to full screen and back
Escape         | Back                 | Quit

## Code

File             | Role
-----------------|---------------------------------------------------------------
`Dungeon.cs`     | Generates the rooms and corridors, measures distances
`RogueWorld.cs`  | Holds the rules of a turn
`Torches.cs`     | Places the torches and computes their light
`LevelMesh.cs`   | Builds a level from the models, with the light in its vertices
`Actor.cs`       | Moves and animates a creature
`StepPace.cs`    | Times the steps while a key is held
`Rogue3DGame.cs` | Reads the keys and draws

## Credits

The models are made by [Kay Lousberg](https://www.kaylousberg.com), and are free to use under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/):

- [KayKit Dungeon Remastered](https://github.com/KayKit-Game-Assets/KayKit-Dungeon-Remastered-1.0)
- [KayKit Adventurers](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0)
- [KayKit Skeletons](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0)
