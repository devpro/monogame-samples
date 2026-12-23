# Car race

![The start of a race](screenshot.png)

Three laps against three cars.
The grass slows the car down, and a lap counts only when the whole track is driven.

## Controls

Key               | Action
------------------|----------------------------------
Up or W           | Accelerate
Down, S or Space  | Brake, then reverse
Left, right, A, D | Steer
Enter             | Race again, once the race is over
Escape            | Quit

## Code

File             | Role
-----------------|---------------------------------------------------
`Track.cs`       | Makes a smooth closed road from a few corners
`Car.cs`         | Moves a car, with grip and grass
`LapCounter.cs`  | Counts the laps and refuses shortcuts
`Race.cs`        | Holds the race, the automatic cars and the ranking
`CarRaceGame.cs` | Reads the keys and draws
