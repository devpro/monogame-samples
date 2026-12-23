# Rogue 3D

![The hero in a dungeon](screenshot.png)

The hero goes down five levels to find the amulet, and the skeletons attack at the same time.
Death is final, and every game has new levels.

A skeleton raises its weapon before it strikes.
A slash hits the skeletons ahead and stops their attack, except for the warriors.
A spin hits every skeleton around, even a warrior, then needs a moment.
A dash goes through a blow without harm.
The shield stops the blows and the bolts from the front, until its guard is empty.
A shield raised just before a blow costs nothing, and stuns the skeleton.

Each level is another place, and three of them have a boss that keeps the way out closed:

Level | Place             | Danger
------|-------------------|-----------------------------------------------------
1     | The Cellar        | The first skeletons
2     | The Crypt         | The Warden, slow, whose sweep goes all around
3     | The Drowned Caves | Pools that slow every creature
4     | The Ember Halls   | The Stalker, fast, who leaps across the room
5     | The Throne of Ash | The Ashen King, who throws bolts and calls skeletons

A slash or a spin breaks the bolts of the king.

A ladder goes back to the level above, which stays as the hero left it.

The small map shows the known rooms, the stairs in blue, the ladder in purple, the potions in green and the treasures in gold.

## Controls

Key               | Xbox game pad        | Action
------------------|----------------------|-----------------------------------
Arrows or WASD    | Left stick           | Move
Space, left click | A                    | Slash, again and again while it is held
E, right click    | X                    | Spin
Ctrl              | Left shoulder        | Block while it is held
Shift             | B                    | Dash
F                 | Y                    | Drink a potion
Enter             | Start                | Start again, once the game is over
F11               | Right stick, pressed | Switch to full screen and back
Escape            | Back                 | Quit

## Code

File             | Role
-----------------|---------------------------------------------------------------
`Dungeon.cs`     | Generates the rooms and corridors, measures distances
`RogueWorld.cs`  | Holds the rules of the fights: blows, dash, monsters, items
`Creature.cs`    | Describes the creatures, and how each kind fights
`BossMove.cs`    | Describes the attacks of the bosses, and chooses the next one
`Place.cs`       | Describes the look of each level
`Torches.cs`     | Places the torches and computes their light
`LevelLight.cs`  | Lights the tiles that the hero knows, without a flicker
`LevelMesh.cs`   | Builds a level from the models, with the light in its vertices
`Actor.cs`       | Animates a creature
`RogueSounds.cs` | Plays the sounds
`Rogue3DGame.cs` | Reads the keys and draws

In the tests, `Fighter.cs` plays whole games at several frame rates.
This proves that a careful player can win, and that a careless one often dies.

## Credits

The models are made by [Kay Lousberg](https://www.kaylousberg.com), and are free to use under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/):

- [KayKit Dungeon Remastered](https://github.com/KayKit-Game-Assets/KayKit-Dungeon-Remastered-1.0)
- [KayKit Adventurers](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0)
- [KayKit Medieval Hexagon Pack](https://github.com/KayKit-Game-Assets/KayKit-Medieval-Hexagon-Pack-1.0)
- [KayKit Skeletons](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0)

The sounds are made by [Kenney](https://kenney.nl), in [Starter Kit FPS](https://github.com/KenneyNL/Starter-Kit-FPS)
and [Starter Kit 3D Platformer](https://github.com/KenneyNL/Starter-Kit-3D-Platformer), and are free to use under CC0 1.0, as their README states.
They are converted from OGG to WAV, which MonoGame reads without a content pipeline.
