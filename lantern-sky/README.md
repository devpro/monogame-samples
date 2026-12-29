# Lantern Sky

![The ship over the Glimmer Fen](screenshot.png)

A flight with a small tale, chases and fights, for the wedge ship of the XNA tutorials.
Tall lanterns once lit the way between the islands of the sky, and the Hush put them out.
One old ship still remembers how to carry light.

- **The Still Sea**: islands and clear water in the evening, where the ship learns to fly.
- **Ochre Reach**: a red land that a river cut into canyons.
- **The Green Pillars**: tall rocks with trees on top, in a rain that never ends.
- **Petal Vale**: old fields and trees in flower, with petals in the wind.
- **The White Shoulder**: falling snow, high mountains and green fires in the sky.
- **The Glimmer Fen**: a night of lamp mushrooms and shining water, where a long serpent hides.
- **The Ember Crown**: volcanoes and rivers of lava, and a giant copy of the ship.
- **Above the Weather**: rocks over a sea of clouds, and the nest of the Hush around the last lantern.

The gold mark always shows the next lantern, and the motes lead to it through the valleys.
Dark copies of the ship guard most lanterns: once they are gone, a flight close to the top lights it.
Wardens are slow and fire three shots at once, and thieves flee with a flame and must be caught.
A roll goes through the dark shots, and turns them into boost.
A lantern that burns stays lit, and a defeat only brings the ship back to it.
The game saves the open regions after each one.

```bash
dotnet run --project lantern-sky/src/LanternSky
```

## Controls

Key                    | Xbox game pad        | Action
-----------------------|----------------------|------------------------------------------
Arrows, WASD or mouse  | Left stick           | Steer
Shift                  | A                    | Fly fast, which uses the boost
Ctrl                   | Left trigger         | Fly slowly
Space or left button   | Right trigger        | Hold to fire light, which finds what is ahead
E or right button      | B, RB or LB          | Roll through the dark shots
Tab                    | Y                    | Let the ship fly by itself
C                      | X                    | Change the colors of the ship
H                      | In the settings      | Hide the texts
F10                    | In the settings      | Open the video settings
F11                    | In the settings      | Switch to full screen and back
Escape or Enter        | Start or Back        | Open the menu

**Settings** in the menu inverts up and down, hides the texts, switches to full screen and opens the video settings.

## Code

File                 | Role
---------------------|-------------------------------------------------------------------
`Region.cs`          | Tells the tale: the regions, their lanterns and their lines
`Land.cs`            | Gives the height of the ground at each place
`Flight.cs`          | Moves the ship, and keeps it over the ground
`Voyage.cs`          | Holds the rules: lanterns, motes, foes, shots and bosses
`Foe.cs`             | Holds the foes, and moves the bosses
`AutoPilot.cs`       | Flies the ship by itself, also in the tests
`FbxMesh.cs`         | Reads the ship from its text FBX file
`TgaImage.cs`        | Reads the colors of the ship
`Look.cs`            | Holds the light and the colors of each region
`Landscape.cs`       | Builds the ground, the water, the trees, the towers and the villages
`Weather.cs`         | Draws the rain, the snow, the petals, the embers and the fireflies
`Tones.cs`           | Makes the other sounds out of numbers
`LanternSkyGame.cs`  | Reads the input, and draws the world and the texts

## Credits

The music is by Scott Buckley, released under CC-BY 4.0 (<https://creativecommons.org/licenses/by/4.0/>), from <https://www.scottbuckley.com.au>.
The loudness of the tracks was changed, and they were converted to Ogg Vorbis:

- 'The Distant Sun' by Scott Buckley: The Still Sea and Ochre Reach.
- 'Undertow' by Scott Buckley: The Green Pillars and The Ember Crown.
- 'Aurora' by Scott Buckley: Petal Vale and Above the Weather.
- 'Snowfall' by Scott Buckley: The White Shoulder and The Glimmer Fen.

The rain, the lava and the serpent come from public domain recordings of the National Park Service, which were cut, filtered and slowed down:
a storm in Rocky Mountain, the Fountain Paint Pot in Yellowstone, and a humpback whale in Glacier Bay.
Their pages are in `src/LanternSky/Assets/Sounds/LICENSE.txt`.

The ship is the wedge of the Spacewar starter kit of XNA Game Studio, by Microsoft.
`ship.fbx`, `ship_tex.tga` and the two other liveries are used unchanged, under the Microsoft Permissive License (Ms-PL).
The licence is in `src/LanternSky/Assets/Ship/LICENSE.rtf`.
