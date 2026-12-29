# Comet Karts

![The start of a race through the hills](screenshot.png)

Three laps against five drivers, in three worlds, with items to catch on the way.
The land, the karts and the worlds are made by the code of the sample.

## Worlds

World       | Road
------------|----------------------------------------
Fern Valley | Gentle hills between the pines
Rust Canyon | Long climbs, and jumps on the way down
Frost Ridge | A road of snow, where the karts slide

The best race and the best lap of each world are kept in `monogame-samples/comet-karts.json`, in the local data folder of the user.

## Controls

Key               | Xbox game pad        | Action
------------------|----------------------|--------------------------------
Up or W           | Right trigger or A   | Accelerate
Down or S         | Left trigger or B    | Brake, then reverse
Left, right, A, D | Left stick           | Steer
Space             | Left shoulder        | Hop, and drift while it is held
Left Ctrl         | Right shoulder       | Boost during a drift
E or right Shift  | X                    | Use the item
Escape            | Start                | Pause
F10               |                      | Set the picture
F11               | Right stick, pressed | Switch to full screen and back

To drift, hold the key and turn.
The dust and the bar change color as the boost grows.
The other key takes the boost and the drift goes on, and the end of the drift gives it too.
The two keys can change their roles.
An acceleration that starts just before the "Go!" also gives a boost.

## Items

Item      | Effect
----------|------------------------------------------------------------
Turbo     | A long boost, also on the grass
Comet     | Follows the road and hunts the kart ahead
Jelly     | Stays on the road, and makes a kart spin. A hop passes over it
Bubble    | Stops one blow
Hourglass | Slows all the others for a moment

The picture at the top of the screen shows the item that the player holds.
The last karts get more help to come back, and the first ones more protection.

## Code

File                | Role
--------------------|----------------------------------------------------------------
`World.cs`          | Describes the worlds: corners, hills, grip and colors
`Track.cs`          | Makes a smooth closed road over the hills
`RacingLine.cs`     | Finds the fast path of the drivers, and their speed in each corner
`Kart.cs`           | Moves a kart: grip, drift, boost, jumps and blows
`Items.cs`          | Holds the boxes, the comets and the jellies
`ItemIcons.cs`      | Paints the pictures of the items
`KartRace.cs`       | Holds the race, the items, the automatic drivers and the ranking
`LapCounter.cs`     | Counts the laps and refuses shortcuts
`Records.cs`        | Keeps the best times
`Solids.cs`         | Makes cones, wheels and balls from triangles
`ColorMesh.cs`      | Keeps a whole world on the video card
`Landscape.cs`      | Builds the land, the road, the trees and the sky
`KartView.cs`       | Draws a kart and its driver
`KartSounds.cs`     | Plays the engine, the tyres and the items
`CometKartsGame.cs` | Reads the keys, and draws the race and the menu

## Credits

The models and the sounds are free to use under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/):

- The drivers are made by [Kay Lousberg](https://www.kaylousberg.com),
  in [KayKit Adventurers](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0)
  and [KayKit Skeletons](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0).
- The sounds are made by [Kenney](https://kenney.nl),
  in [Starter Kit Racing](https://github.com/KenneyNL/Starter-Kit-Racing) and [Starter Kit 3D Platformer](https://github.com/KenneyNL/Starter-Kit-3D-Platformer), as their README states.
  They are converted from OGG to WAV, which MonoGame reads without a content pipeline.
