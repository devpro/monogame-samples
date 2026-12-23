# Space shooter

![The ship fires at the enemies](screenshot.png)

The waves get longer and faster until the ship is lost.
A green bonus repairs the shield, and a gold one adds a gun.

## Controls

Key            | Action
---------------|------------------------------------
Arrows or WASD | Move
Space          | Fire
Enter          | Start again, once the ship is lost
F11            | Switch to full screen and back
Escape         | Quit

## Code

File                  | Role
----------------------|-------------------------------------------------
`Entities.cs`         | Describes the enemies, shots and bonuses
`Battle.cs`           | Holds the rules: waves, collisions and damage
`SpaceShooterGame.cs` | Reads the keys, draws and animates the particles
