# Rogue 3D

![The hero in a dungeon](screenshot.png)

The hero goes down five levels to find the amulet.
Death is final, and every game has new levels.

## Controls

Key            | Action
---------------|-----------------------------------------
Arrows or WASD | Move, or attack the monster in the way
Space          | Wait one turn
P              | Drink a potion
Enter          | Start again, once the game is over
Escape         | Quit

## Code

File             | Role
-----------------|------------------------------------------------------
`Dungeon.cs`     | Generates the rooms and corridors, measures distances
`RogueWorld.cs`  | Holds the rules of a turn
`Rogue3DGame.cs` | Reads the keys and draws
