# Tiny civilization

![A city and its warriors](screenshot.png)

Two nations share one land.
The winner takes every enemy city, or has the best score after 100 turns.

## Rules

- A settler founds a city, at least 3 tiles away from any other.
- A city works the best tiles around it: food makes it grow, and production trains units.
- A settler costs one population.
- The population gives science, which discovers Agriculture, Mining, Bronze, then Masonry.
- A warrior attacks when it moves onto an enemy.
  Hills, forests and cities help the defender.

## Controls

Key            | Action
---------------|---------------------------------------------
Arrows or WASD | Move the unit
F              | Found a city
Tab or Space   | Select the next unit
C              | Select the next city
1 or 2         | Train a warrior or a settler in the city
Left click     | Select a unit or a city
Enter          | End the turn
F11            | Switch to full screen and back
Escape         | Quit

## Code

File                      | Role
--------------------------|---------------------------------------
`Map.cs`                  | Generates the land
`Nation.cs`               | Describes the nations, cities and units
`CivilizationWorld.cs`    | Holds the rules of a turn
`RivalPlayer.cs`          | Plays the rival
`TinyCivilizationGame.cs` | Reads the keys and mouse, and draws
