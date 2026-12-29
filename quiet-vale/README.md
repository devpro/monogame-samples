# Quiet Vale

![A shrine in the village of Hearthmere](screenshot.png)

In the Vale, the stones sing, and one night they stop.
A role-playing tale in five lands, in a world made for this sample.

## Goal

Rowan has the last stone that sings, and Neve knows the stones.
Together they look for the songs of the wood and of the pond, in any order, then for the one who took the others.

- The gold mark of the compass shows the way, and the pause shows the map.
- A shrine, under a pillar of green light, heals and saves, but the enemies come back.
  A fall brings Rowan back to the last shrine, and nothing is lost.
- Three people of the valley need help, and five echoes tell what happened.
- A rest at a shrine is also a time to talk.
- Each stone adds a voice to the music, and the last fight has its own piece.

## The White Road

![The inn of the White Road](snow.png)

When the Vale sings again, the first snow falls, and Maud sends Rowan and Neve up the road with the lamps.

- Ember lights the four great lamps, in any order.
  With each of them the snow gets thinner, and the music gets another voice.
- A shield stops the blows from the front, until a third blow or a spell shakes its bearer.
- The frozen lake glides, and skates make it fast.
- The Lamp Warden swings a lamp post, slow and heavy, and runs straight ahead.
  The dark protects it until the three lamps burn again.

## The Old Galleries

![The crystal bell of the old workings](cave.png)

Something hums under the mountain, and always stops at the same place.
Wend, at the inn, sends Rowan and Neve down.

- Three crystal bells open the lower door.
  A bell plays its tune, and the crystals around it play the same notes back.
- After a mistake, the bell plays again and the colors of the tune are shown.
- Each bell adds something to the music, and wakes the light of the crystals.
- The Listener has two blades, and repeats the last moves of Rowan in the same order.
  Its reflections protect it until they break.

## Saltwick

![The rose voice comes home to the harbour](rain.png)

The voices that found no way home followed the river to a harbour, where the rain never stops.
Tolla, in the galleries, sends Rowan and Neve after them.

- Three lost voices shine with the color of the one who waits: rose, blue or white.
  Each of them follows Rowan to the lantern of its color, and a wrong lantern changes nothing.
- With each voice that is home, the rain gets thinner, and the music gets another instrument.
- The boarders run with two blades, the harpooners aim from far away, and the haulers strike slowly and hard.
- Captain Marrec pulls Rowan near with a harpoon, unless the shield is up, and turns with a great axe until it is too heavy.
  The waves always leave a gap.

## Longnoon

![A sun dial in the palm grove](noon.png)

Captain Marrec sails to an island where it has been noon for a very long time, and where the first stone stands.
The tale ends after it, on an evening in Hearthmere.

- Three sun dials hold the noon.
  The light goes from mirror to mirror, and the gold mark shows the one to turn, until the light goes into the pale crystal.
- With each dial that sleeps, the sun goes down a little, the shadows grow, and the music gets another voice.
- Solenne fights with a great sword, in threes: one, two, three, then a rest.
  When rays of light turn around her, a walk in the same direction is enough.

## Fights

The fights go on in real time, and almost stop while the orders are open.
One button casts the spell that is ready, and a spell chosen in the orders becomes the ready one.

Stone | Spell                         | In the sword
------|-------------------------------|-----------------------
Ember | A flame that bursts and burns | Burns
Frost | Slows and hurts all around    | Slows
Dawn  | Heals                         | Heals at each blow
Gale  | Throws everybody back         | Reaches further
Chime | Makes each blow ring twice    | Third blow rings twice
Tide  | Pulls everybody near          | Gives more breath

- The blows give the breath that the spells need, and the wounds fill the Crescendo.
- The stone in the sword learns from each fight, up to level 3.
- A shield that goes up at the last moment stuns the enemy.

The tale is saved in `monogame-samples/quiet-vale.json`, in the local data folder of the user.

## Controls

Key                | Mouse        | Xbox game pad         | Action
-------------------|--------------|-----------------------|-----------------------------------------------------
WASD               |              | Left stick            | Walk
Left, Right        | Move         | Right stick           | Look around
Space              | Left button  | A                     | Talk, take, or strike while it is held
Ctrl               | Right button | LB                    | Block while it is held
Shift              |              | B                     | Dash
E                  |              | X                     | Cast the spell that is ready
C and V            | Wheel        | D-pad, left and right | Change the spell that is ready
Tab or Q           |              | LT                    | Open or close the orders, which almost stop the time
W and S, in orders | Wheel        | Left stick            | Choose an order, which Space, click or A gives
1 to 9             |              |                       | Give an order at once
R                  |              | RB                    | Crescendo
F                  |              | Y                     | Drink a potion
Escape             |              | Start                 | Pause, map, sword stone and help
F10                |              |                       | Set the picture
F11                |              | Right stick, pressed  | Switch to full screen and back

## Code

File               | Role
-------------------|---------------------------------------------------------------
`Land.cs`          | Holds what all the lands share: walls, paths, solid things
`Valley.cs`        | Shapes the Vale and places its scenery
`WhiteRoad.cs`     | Shapes the White Road and places its scenery
`Galleries.cs`     | Shapes the Old Galleries, their rock and their crystals
`Harbour.cs`       | Shapes Saltwick, its quays and its lanterns
`SeaLand.cs`       | Shapes the ground of a land in the sea
`Island.cs`        | Shapes Longnoon and places its scenery
`Dials.cs`         | Lists the sun dials, and follows the light over their mirrors
`Craft.cs`         | Builds the boats, the palms and the dials from simple shapes
`Landmarks.cs`     | Lists the people, the shrines, the stones and the chests
`Story.cs`         | Holds every word of the Vale
`RoadStory.cs`     | Holds every word of the White Road
`DeepStory.cs`     | Holds every word of the Old Galleries
`HarbourStory.cs`  | Holds every word of Saltwick
`IslandStory.cs`   | Holds every word of Longnoon and of the last evening
`Tunes.cs`         | Lists the tunes of the bells, with the color of each note
`Tale.cs`          | Holds the rules: walk, fights, spells, chapters
`Fighter.cs`       | Describes who fights, and how
`Stone.cs`         | Describes the stones and how they learn
`SaveFile.cs`      | Keeps the tale on the disk
`Song.cs`          | Writes the music, one voice at a time
`RoadSong.cs`      | Holds the music of the White Road
`DeepSong.cs`      | Holds the music of the Old Galleries
`HarbourSong.cs`   | Holds the music of Saltwick
`IslandSong.cs`    | Holds the music of Longnoon
`ValeSounds.cs`    | Mixes the voices, and plays the sounds
`Look.cs`          | Gives each place its light
`Scenery.cs`       | Draws the land, and fades what hides the hero
`Snow.cs`          | Draws the falling snow and the footprints
`Rain.cs`          | Draws the falling rain and the sea
`Paint.cs`         | Gives other colors to a texture
`Faces.cs`         | Gives each person the same face in every land
`Actor.cs`         | Shows somebody, with the right animation
`ValeCamera.cs`    | Follows the hero, and finds a clear view for a talk
`Sparks.cs`        | Moves the small lights and the numbers
`ValeHud.cs`       | Draws the panels, the compass and the map
`QuietValeGame.cs` | Reads the orders, and draws the land

## Credits

The models are made by [Kay Lousberg](https://www.kaylousberg.com), and are free to use under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/):

- [KayKit Medieval Hexagon Pack](https://github.com/KayKit-Game-Assets/KayKit-Medieval-Hexagon-Pack-1.0)
- [KayKit Halloween Bits](https://github.com/KayKit-Game-Assets/KayKit-Halloween-Bits-1.0)
- [KayKit Dungeon Remastered](https://github.com/KayKit-Game-Assets/KayKit-Dungeon-Remastered-1.0)
- [KayKit Adventurers](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0)
- [KayKit Skeletons](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0)

The sounds are made by [Kenney](https://kenney.nl), in [Starter Kit FPS](https://github.com/KenneyNL/Starter-Kit-FPS)
and [Starter Kit 3D Platformer](https://github.com/KenneyNL/Starter-Kit-3D-Platformer), and are free to use under CC0 1.0, as their README states.
The music is made by the code of the sample.
