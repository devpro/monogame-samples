# Rogue 3D

![The hero in the Autumn Wood](screenshot.png)

The hero goes through eight places to find the amulet, some under the sky and some under the ground, and the skeletons attack at the same time.
Every game has new levels.

The menu gives two ways to play:

- **Adventure**: a death starts the level again.
- **One life**: a death ends the game.

The game is saved at the arrival on each new level.

A skeleton raises its weapon before it strikes.
A slash hits the skeletons ahead and stops their attack, except for the warriors.
A spin hits every skeleton around, even a warrior, then needs a moment.
A dash goes through a blow without harm.
The shield stops the blows and the bolts from the front, until its guard is empty.
A shield raised just before a blow costs nothing, and stuns the skeleton.

![The hero in the snow of the White Pass](outside.png)

Each level is another place, and four of them have a boss that keeps the way out closed:

Level | Place             | Danger
------|-------------------|-------------------------------------------------------------------------
1     | The Autumn Wood   | The first skeletons, among the trees
2     | The Cellar        | Corridors
3     | The Crypt         | The first archers, and the Warden, slow, whose sweep goes all around
4     | The Old Graveyard | Groups that come from several sides
5     | The White Pass    | The Reaver, who charges and turns with his axe
6     | The Drowned Caves | Pools that slow every creature
7     | The Ember Halls   | The Stalker, fast, who leaps across the room
8     | The Throne of Ash | The Ashen King, who throws bolts and calls skeletons

A slash or a spin breaks an arrow and the bolts of the king, and a shield raised at the last moment sends them back.
A charge of the Reaver that ends against a wall or a rock stuns him.

Each blow of a monster starts with a rising sound, which comes from its side.
The drums of the music tell that a monster hunts the hero.
Each level has its own music, the bosses share another one, and the king has his.

The way back leads to the last level, which stays as the hero left it.

The small map shows the known rooms, the way out in blue, the way back in purple, the potions in green and the treasures in gold.

## Controls

Key               | Xbox game pad        | Action
------------------|----------------------|-----------------------------------
Arrows or WASD    | Left stick           | Move
Space, left click | A                    | Slash, again and again while it is held
E, right click    | X                    | Spin
Ctrl              | Left shoulder        | Block while it is held
Shift             | B                    | Dash
F                 | Y                    | Drink a potion
F10               |                      | Set the picture
F11               | Right stick, pressed | Switch to full screen and back
Escape, Enter     | Back, Start          | Open the menu

## Code

File             | Role
-----------------|---------------------------------------------------------------
`Dungeon.cs`     | Generates the rooms and corridors, or the clearings and trails, and measures distances
`RogueWorld.cs`  | Holds the rules of the fights: blows, dash, monsters, items
`Creature.cs`    | Describes the creatures, and how each kind fights
`BossMove.cs`    | Describes the attacks of the bosses, and chooses the next one
`Place.cs`       | Describes the look of each level, and names its boss
`RogueMenu.cs`   | Holds the pages of the menu
`RunData.cs`     | Describes a saved game
`RunFile.cs`     | Writes the saved game on the disk
`Wilds.cs`       | Places the trees, rocks and graves outside, and shapes the ground
`Weather.cs`     | Draws the leaves, the mist and the snow
`Torches.cs`     | Places the torches and lanterns, and computes their light
`LevelLight.cs`  | Lights the tiles that the hero knows, without a flicker
`LevelMesh.cs`   | Builds a level from the models, with the light in its vertices
`Actor.cs`       | Animates a creature
`RogueSounds.cs` | Plays the noises of the place, the steps and the fights
`RogueMusic.cs`  | Plays the music, which grows with a fight
`Score.cs`       | Writes the music and the noises of the places
`Rogue3DGame.cs` | Reads the keys and draws

In the tests, `Fighter.cs` plays whole games at several frame rates.
This proves that a careful player can win, and that a careless one often dies.

## Credits

The models are made by [Kay Lousberg](https://www.kaylousberg.com), and are free to use under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/):

- [KayKit Dungeon Remastered](https://github.com/KayKit-Game-Assets/KayKit-Dungeon-Remastered-1.0)
- [KayKit Adventurers](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0)
- [KayKit Halloween Bits](https://github.com/KayKit-Game-Assets/KayKit-Halloween-Bits-1.0)
- [KayKit Medieval Hexagon Pack](https://github.com/KayKit-Game-Assets/KayKit-Medieval-Hexagon-Pack-1.0)
- [KayKit Skeletons](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0)

The music, the wind, the drops, the fire and the chimes are made by the code.
The other sounds are made by [Kenney](https://kenney.nl), in [Starter Kit FPS](https://github.com/KenneyNL/Starter-Kit-FPS)
and [Starter Kit 3D Platformer](https://github.com/KenneyNL/Starter-Kit-3D-Platformer), and are free to use under CC0 1.0, as their README states.
They are converted from OGG to WAV, which MonoGame reads without a content pipeline.
