# War of Realms

![The realms in blue and green against the enemy in red](screenshot.png)

Armies hold the line, while a few heroes carry the star.
A turn-based war on a map of hexagons, in a world made for this sample.

## Goal

The Hollow wakes on turn 5, and gets more gold each turn.
Two ways lead to the victory:

- The heroes gather the three shards of the star, in Thornwood, Kingsrest and Redhill, then wait two turns at the Star Well.
- The armies take Hollow Keep, which is much harder.

The war is lost when the capital of the player falls.

Blue is always the player, green the allies, grey the free towns and red the enemy.

A guide teaches the orders in the first turns, then an adviser suggests the next move until the end of the war.
One button prepares this move, and another one confirms it.
The menu can turn the guide off.
The screen names the buttons of the device that is used: game pad, keyboard or mouse.
The map shows the chance to win on each target, the risk for the heroes and their best way.
A red border marks a region that the Hollow can take.

## Rules

- A region gives 1 gold each turn, a capital 3, and a whole land 3 more.
- An army moves to a region next to it, and can cross the land of an ally.
  One soldier always stays behind.
  Soldiers who moved or who were just hired rest until the next turn.
- A fight goes on until one side has nobody left, and the game shows the chance before.
  Capitals, hills and forts help the defender.
- Mountains close some ways between two regions.
- The heroes move one region each turn.
  The Hollow can find them in a region that it holds, and more soldiers there see more.
  The heroes get a heart back when they rest in a region of the player or of an ally.
- The two other realms are allies, and play by themselves.

Realm     | Strength
----------|---------------------------------------------
Aldermark | Defends better
Skarholm  | Attacks better
Solmere   | Gets 5 more gold, but starts near the front

The challenge, Calm, Fair or Grim, sets the gold of the Hollow.
The war is saved at the start of each turn in `monogame-samples/war-of-realms.json`, in the local data folder of the user.

## Controls

Key              | Mouse              | Xbox game pad        | Action
-----------------|--------------------|----------------------|-------------------------------
Arrows or WASD   | Move               | Left stick           | Point at a region
Space            | Left click         | A                    | Pick an army, then its target
Q, E             |                    | LB, RB               | Send fewer or more soldiers
C                | Button             | Y                    | Lead the heroes
1, 2, 3, 4       | Button             | D-pad                | Hire a soldier, or build
X                | Click on the guide | X                    | Prepare the move of the guide
Backspace        | Right click        | B                    | Cancel
Enter            | Button             | Start                | End the turn
Page Up and Down | Wheel              | Triggers             | Zoom
None             | Right button, drag | Right stick          | Move the map
Escape           | Button             | Back                 | Pause, help and quit
F10              |                    |                      | Set the picture
F11              |                    | Right stick, pressed | Switch to full screen and back

## Code

File                 | Role
---------------------|------------------------------------------------------------
`Board.cs`           | Makes the map: regions, grounds and the ways between them
`Realm.cs`           | Describes the realms and the buildings
`Battle.cs`          | Fights, and computes the chance of a fight
`War.cs`             | Holds the rules of a turn
`Commander.cs`       | Plays the allies and the Hollow
`Advisor.cs`         | Suggests the next move to the player
`Guide.cs`           | Teaches the orders, one at a time
`WarSave.cs`         | Keeps the war on the disk
`LandMesh.cs`        | Keeps the land on the video card
`MapView.cs`         | Draws the towns, the armies, the heroes and the borders
`WarSounds.cs`       | Plays the sounds
`WarOfRealmsGame.cs` | Reads the orders, and draws the panels and the menus

## Credits

The models are made by [Kay Lousberg](https://www.kaylousberg.com), and are free to use under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/):

- [KayKit Medieval Hexagon Pack](https://github.com/KayKit-Game-Assets/KayKit-Medieval-Hexagon-Pack-1.0)
- [KayKit Halloween Bits](https://github.com/KayKit-Game-Assets/KayKit-Halloween-Bits-1.0)
- [KayKit Adventurers](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0)
- [KayKit Skeletons](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0)

The sounds are made by [Kenney](https://kenney.nl), in [Starter Kit FPS](https://github.com/KenneyNL/Starter-Kit-FPS)
and [Starter Kit 3D Platformer](https://github.com/KenneyNL/Starter-Kit-3D-Platformer), and are free to use under CC0 1.0, as their README states.
