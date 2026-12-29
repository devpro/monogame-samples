# Car race

![The start of a race](screenshot.png)

Three laps against three trucks, each with a driver of its own: Purple is bold, Yellow is regular and Green is careful.
They slow down a little when they lead by far.
The grass slows the car down, and a lap counts only when the whole track is driven.

## Controls

Key               | Xbox game pad        | Action
------------------|----------------------|----------------------------------
Up or W           | Right trigger or A   | Accelerate
Down, S or Space  | Left trigger or B    | Brake, then reverse
Left, right, A, D | Left stick           | Steer
Enter             | Start                | Race again, once the race is over
F10               |                      | Set the picture
F11               | Right stick, pressed | Switch to full screen and back
Escape            | Back                 | Quit

## Code

File             | Role
-----------------|-------------------------------------------------------------------
`Track.cs`       | Makes a smooth closed road from a few corners
`RacingLine.cs`  | Finds the fast path of the drivers, and their speed in each corner
`Car.cs`         | Moves a car, with grip and grass
`LapCounter.cs`  | Counts the laps and refuses shortcuts
`Race.cs`        | Holds the race, the automatic drivers and the ranking
`CarSounds.cs`   | Plays the engine, the tyres and the hits
`CarRaceGame.cs` | Reads the keys and draws

## Credits

The models and the sounds are made by [Kenney](https://kenney.nl), and come from [Starter Kit Racing](https://github.com/KenneyNL/Starter-Kit-Racing).
They are free to use under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/), as its README states.
The sounds are converted from OGG to WAV, which MonoGame reads without a content pipeline.
