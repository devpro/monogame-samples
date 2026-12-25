# Fallen Keep

![A fight on the way to the castle](screenshot.png)

A knight walks through a windy meadow, over a gorge and into a ruined castle, against the fallen who guard it.

## The way

1. **The Golden March**: a path goes through the grass, from the first fire.
2. **The Broken Arch**: the ruin of an outer wall.
3. **Gorge of Mist**: a bridge leads to the gate, which the knight opens.
4. **Court of the Veiled Queen**: a statue waits in front of the keep.

Ruins stand beside the path:

- **The aqueduct**: the path goes under one of its arches.
- **Chapel of Ash**: a chapel in the west, with a fire in front of it.
- **The graveyard**: a gate in the east leads to a crypt, which the Black Knight guards.
  He falls once, and leaves one more drink for the rest of the journey.
- **The watchtower**: the last ruin before the gorge.

## Fires

An old sword stands in each fire where the knight can rest.
The first press lights the fire, and each rest saves the journey, heals the knight and fills his drinks.
A rest also brings the foes back to their posts, except the guardian of the court and the Black Knight, who fall once.
The knight travels from one lit fire to another, and wakes at the last one when he falls.

## Souls

Each foe leaves souls when he falls, and a strong foe leaves more.
At a fire, they buy more health, stamina or strength, and each step costs more than the one before.
A knight who falls leaves all his souls at that place, in a pale green light.
He takes them back when he walks there, but they are gone if he falls again before.

## Fights

- **Quick strike**: three presses give three different strikes.
- **Heavy strike**: slow, but it more than doubles the damage and makes a soldier stagger at once.
- **Leap**: a strike out of a run crosses several meters.
- **Roll**: the blade passes through the knight during its first half second.
- **Parry**: just before a blade comes down, it turns the blow away and opens the foe for two seconds.
- **Stab**: a quick strike against an open foe, or from behind against a foe who has not turned, does four times the damage.
  A soldier falls at once, and nobody surprises the guardian from behind.
- **Stamina**: strikes, parries and rolls take it.
  A run takes it only while a foe is near.

A strike that has begun always ends, so the moment is chosen with care.
A press during a strike is remembered, so that the next one follows at once.
A foe hears a run from far, but a walk or a jog only when the knight is close.
He never hears a crouched knight, and sees him from less far.
A crouched knight goes faster while the run is held, still without a sound, but it takes stamina near a foe.
A roll or a strike makes him stand up.
He raises his sword slowly, which leaves time to roll away, and only one foe strikes at a time.

## Controls

Key              | Xbox game pad            | Action
-----------------|--------------------------|--------------------------------------------------------
W, A, S, D       | Left stick               | Walk
Space            | B                        | Roll, or run while it is held
Left Shift       |                          | Run
Mouse or arrows  | Right stick              | Look around
Click or J       | Right shoulder           | Quick strike
Right click or K | Right trigger            | Heavy strike
Q                | Left shoulder or trigger | Parry
X                | Left stick, pressed      | Crouch, or stand up
C                | Right stick, pressed     | Keep a foe in view, or look ahead
R                | X                        | Drink
E                | A                        | Light a fire, rest, open the gate, and choose in a menu
Escape or Enter  | Start or Back            | Pause, with the list of the keys
Escape or Space  | B                        | Go back in a menu
F11              |                          | Switch to full screen and back

## Code

File                            | Role
--------------------------------|--------------------------------------------------------------------------------
`Land.cs`, `Noise.cs`           | Give the height of the ground, the path and the gorge
`Obstacles.cs`                  | Keeps the knight out of the walls, the rocks and the trees
`Knight.cs`, `Build.cs`         | Walk, roll and strike with a strength, and choose the animation
`Foe.cs`, `Garrison.cs`         | Lead a foe, and list the foes with their posts
`Battle.cs`                     | Steps the player and the foes, and lets the blades hit
`Journey.cs`, `SaveFile.cs`     | Remember the lit fires, the souls and the strength, and keep them on the disk
`HoldButton.cs`, `Menu.cs`      | Tell a short press from a hold, and hold a list of choices
`Actor.cs`                      | Plays the animations of a knight, and counts his steps
`Travels.cs`                    | Reads how far a strike carries the knight
`FollowCamera.cs`               | Follows the knight, and stays out of the walls
`Castle.cs`                     | Raises the bridge, the gate, the court, the keep, the ruins and the banners
`Ruins.cs`                      | Places the aqueduct, the chapel, the graveyard and the watchtower
`Scenery.cs`                    | Makes the ground, the rocks, the trees, the grass and the swords of an old battle
`MeshBuilder.cs`, `Mesh.cs`     | Join the shapes, and draw many copies of one shape
`WorldRenderer.cs`, `Images.cs` | Draw the shadows, the land, the sky, the mist and the glow, and load the images
`Lettering.cs`                  | Writes the names of the places, the help, the bars and the menus
`Sounds.cs`, `WindSound.cs`     | Play the blades and the steps, and make the wind
`MusicPlayer.cs`                | Reads the music while it plays, and fades from one piece to the next
`FallenKeepGame.cs`             | Reads the keys and connects the rest

`Assets/Shaders/Keep.fx` gives the light.
After a change, the compiler of the same version as MonoGame makes it again, on Windows:

```bash
dotnet tool install dotnet-mgfxc --version 3.8.4.1 --tool-path <folder>
<folder>/mgfxc fallen-keep/src/FallenKeep/Assets/Shaders/Keep.fx fallen-keep/src/FallenKeep/Assets/Shaders/Keep.mgfxo /Profile:OpenGL
```

The files of the knights and of the ruins are made by scripts, whose first lines say how to run them:

- `scripts/build_knight.mjs` joins the knight and his moves.
- `scripts/build_foes.mjs` gives these moves to another knight.
- `scripts/build_ruins.mjs` makes a light copy of a ruin, because an original is larger than what GitHub accepts.

## Credits

The knight comes from [Stride](https://github.com/stride3d/stride), under the [MIT License](src/FallenKeep/Assets/Knight/LICENSE.txt).
Most of his moves come from the [Universal Animation Library](https://quaternius.com/packs/universalanimationlibrary.html) 1 and 2
of [Quaternius](https://quaternius.com), under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).
The statue, the door, the arches, the rocks, the fire pit and the images of the ground and the walls
come from [Poly Haven](https://polyhaven.com), under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).
The guardian is the [Stelae knight](https://sketchfab.com/3d-models/stelae-knight-0a795ae613f2496e955974ca37bf1e94) of Muru, after a concept by Shuohan,
and the Black Knight is the [Black Knight Walking](https://sketchfab.com/3d-models/black-knight-walking-fb7e7b1792154c51800c21ead60a5a31) of HreshkoIvan, both under [CC-BY 4.0](https://creativecommons.org/licenses/by/4.0/),
with other moves and smaller images.
The aqueduct, the chapel, the gate, the crypt and the watchtower are by [Pigcraft](https://sketchfab.com/s8819296), made with the help of AI, under [CC-BY 4.0](https://creativecommons.org/licenses/by/4.0/).
They are lighter copies, and [their list](src/FallenKeep/Assets/Ruins/LICENSE.txt) names each original.
The music is [The Great Collapse](https://opengameart.org/content/rpg-the-great-collapse) and [The Dark Woods](https://opengameart.org/content/rpg-ambient-4-the-dark-woods) by HitCtrl,
and [Blackmoor Colossus](https://opengameart.org/content/colossal-boss-battle-theme) by Matthew Pablo, under [CC-BY 3.0](https://creativecommons.org/licenses/by/3.0/).
The music of the fights is [Medieval: Battle](https://opengameart.org/content/medieval-battle) by RandomMind, under CC0 1.0.
The hits are by [Will Leamon](https://opengameart.org/content/fleshy-fight-sounds), under OGA-BY 3.0.
The other sounds are under CC0 1.0, and [their list](src/FallenKeep/Assets/Sounds/LICENSE.txt) names each pack.
The letters are [Cinzel](https://github.com/NDISCOVER/Cinzel), under the [SIL Open Font License 1.1](src/FallenKeep/Assets/Fonts/LICENSE.txt).
