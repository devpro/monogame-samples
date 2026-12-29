# Lantern Sky

![The ship over the Glimmer Fen](screenshot.png)

A flight with a small tale, chases and fights, for the wedge ship of the XNA tutorials.
Tall lanterns once lit the way between the islands of the sky, and the Hush put them out.
One old ship still remembers how to carry light.

- **The Still Sea**: islands and clear water in the evening, where the ship learns to fly and to fight.
- **Ochre Reach**: a red land that a river cut into canyons, with races through rings of light.
- **The Green Pillars**: tall rocks with trees on top, where a flame must reach the lantern before the rain puts it out.
- **Petal Vale**: old fields and trees in flower, with small lights to gather and thieves to chase.
- **The White Shoulder**: falling snow and high mountains, where a bird of light shows the way.
- **The Glimmer Fen**: a night of lamp mushrooms and shining water, where lamp buds wake up in the light, and a long serpent hides.
- **The Ember Crown**: volcanoes and rivers of lava, where a lantern must be kept warm, and a giant copy of the ship.
- **Above the Weather**: rocks over a sea of clouds, and the nest of the Hush around the last lantern.

The gold mark always shows the next lantern, and the motes lead to it through the valleys.
Each region asks for something else before a lantern can burn, and the line at the top says what.
Dark copies of the ship guard some of them: once they are gone, a flight close to the top lights it.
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
Ctrl                   | Left trigger         | Fly slowly, and aim if **Free aim** is on
Space or left button   | Right trigger        | Hold to fire light, which finds what is ahead
E or right button      | B, RB or LB          | Roll through the dark shots
Tab                    | Y                    | Let the ship fly by itself
C                      | X                    | Change the colors of the ship
H                      | In the settings      | Hide the texts
F10                    | In the settings      | Open the video settings
F11                    | In the settings      | Switch to full screen and back
Escape or Enter        | Start or Back        | Open the menu

**Settings** in the menu inverts up and down, turns the free aim on, hides the texts, switches to full screen and opens the video settings.
With the free aim, the mouse or the right stick moves a sight while Ctrl or the left trigger is held, and the ship no longer aims by itself.

## Code

File                 | Role
---------------------|-------------------------------------------------------------------
`Region.cs`          | Tells the tale: the regions, their lanterns and their lines
`Land.cs`            | Gives the height of the ground at each place
`Flight.cs`          | Moves the ship, and keeps it over the ground
`Voyage.cs`          | Holds the rules: lanterns, motes, foes, shots and bosses
`Errand.cs`          | Holds what a lantern needs: a race, a flame, small lights, a bird, buds or warmth
`ErrandPainter.cs`   | Draws the rings, the fires, the lights, the bird and the buds
`Foe.cs`             | Holds the foes, and moves the bosses
`AutoPilot.cs`       | Flies the ship by itself, also in the tests
`FbxMesh.cs`         | Reads the ship from its text FBX file
`TgaImage.cs`        | Reads the colors of the ship
`Look.cs`            | Holds the light and the colors of each region
`Landscape.cs`       | Builds the ground, the water, the trees, the towers and the villages
`Weather.cs`         | Draws the rain, the snow, the petals, the embers and the fireflies
`MoodWatch.cs`       | Chooses between the calm music, the one of a fight and the one of a boss
`Tones.cs`           | Makes the other sounds out of numbers
`LanternSkyGame.cs`  | Reads the input, and draws the world and the texts

## Credits

The music is by Scott Buckley, released under CC-BY 4.0 (<https://creativecommons.org/licenses/by/4.0/>), from <https://www.scottbuckley.com.au>.
The loudness of the tracks was changed, they were converted to Ogg Vorbis, and the quiet start and end of the last two were cut:

- 'The Distant Sun' by Scott Buckley: The Still Sea and Ochre Reach.
- 'Undertow' by Scott Buckley: The Green Pillars and The Ember Crown.
- 'Aurora' by Scott Buckley: Petal Vale and Above the Weather.
- 'Snowfall' by Scott Buckley: The White Shoulder and The Glimmer Fen.
- 'Race The Sun' by Scott Buckley: the fights.
- 'Ignis' by Scott Buckley: the three bosses.

The rain, the lava and the serpent come from public domain recordings of the National Park Service, which were cut, filtered and slowed down:
a storm in Rocky Mountain, the Fountain Paint Pot in Yellowstone, and a humpback whale in Glacier Bay.
Their pages are in `src/LanternSky/Assets/Sounds/LICENSE.txt`.

The ship is the wedge of the Spacewar starter kit of XNA Game Studio, by Microsoft.
`ship.fbx`, `ship_tex.tga` and the two other liveries are used unchanged, under the Microsoft Permissive License (Ms-PL).
The licence is in `src/LanternSky/Assets/Ship/LICENSE.rtf`.
