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

Key            | Xbox game pad        | Action
---------------|----------------------|-----------------------------------------
Arrows or WASD | Left stick           | Move the unit
F              | X                    | Found a city
Tab or Space   | A                    | Select the next unit
C              | Y                    | Select the next city
1 or 2         | LB or RB             | Train a warrior or a settler in the city
Left click     |                      | Select a unit or a city
Enter          | Start                | End the turn
F10            |                      | Set the picture
F11            | Right stick, pressed | Switch to full screen and back
Escape         | Back                 | Quit

## Code

File                      | Role
--------------------------|---------------------------------------
`Map.cs`                  | Generates the land
`Nation.cs`               | Describes the nations, cities and units
`CivilizationWorld.cs`    | Holds the rules of a turn
`RivalPlayer.cs`          | Plays the rival
`TinyCivilizationGame.cs` | Reads the keys and mouse, and draws
