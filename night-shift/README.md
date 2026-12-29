# Night Shift

![The title, over the city in the evening](screenshot.png)

A driving game in an open city, in the evening.
A small car and 500 credits are the start: three licences, three races and two time trials pay for better parts and better cars.
The streets are full of cars that stop at the lights, and there is honest work too: a taxi, whose passengers like a soft ride, and parcels, against the clock.

The weight of a car moves to the front when it brakes and to the back when it speeds up, and a tyre that brakes has less grip left to turn.
The blue line on the road shows the fast way, and it turns orange where the car must brake.
The green arrows lead to the next event, and the menu has a quick way to each one.

## Controls

Key                 | Xbox game pad        | Action
--------------------|----------------------|--------------------------------------------
Up, W or Left Shift | Right trigger        | Accelerate
Down or S           | Left trigger         | Brake, then drive back
Left, right, A, D   | Left stick           | Steer
Space               | A                    | Hand brake, or choose in a menu
E                   | X                    | Enter the garage or an event
R                   | Y                    | Put the car back on the road
C                   | Right shoulder       | Change the view
Enter               | Start                | Choose in a menu, or pause
F10                 |                      | Set the picture
F11                 | Right stick, pressed | Switch to full screen and back
Escape              | Back                 | Open the menu, or go back

The driving aids and the line are switched off in **Settings**.
Without the aids, the wheels can lock or spin, which suits the triggers of a game pad better than keys.

## Cars

Car       | Wheels that push | Character
----------|------------------|-------------------------------------------
Pip 1.4   | Front            | Light and honest, but wide in fast corners
Marlow GT | Rear             | Quick, for a patient foot in the corners
Tundra R  | All              | Heavy, and strong out of every corner

## Saved game

The game is saved after each event and each purchase, in `monogame-samples/night-shift.json` in the local application data of the user.

## Code

File                           | Role
-------------------------------|---------------------------------------------------------
`CarSpec.cs`                   | Describes the cars, their parts and their gears
`Car.cs`                       | Moves a car from the forces of its tyres
`Contact.cs`                   | Keeps the cars between the walls and out of each other
`Streets.cs`                   | Holds the roads of the city
`Route.cs`                     | Finds the fast line of an event, and the speed along it
`Driver.cs`                    | Drives the other cars of a race
`Challenge.cs`, `Session.cs`   | List the events, and run one from the start to the medal
`Profile.cs`, `ProfileFile.cs` | Keep the credits, the cars, the medals and the ghosts
`Crossing.cs`, `Traffic.cs`    | Hold the lights, and drive the cars of the streets
`Job.cs`                       | Holds the work: the addresses, the comfort, the clock and the pay
`Navigator.cs`, `Gate.cs`      | Lead to the events through the streets
`Scenery.cs`, `CityMesh.cs`    | Place the houses, and join them into large blocks
`CityView.cs`, `CarView.cs`    | Draw the city and the cars
`NightMenu.cs`, `NightHud.cs`  | Hold the menus, and draw the speed and the map
`NightShiftGame.cs`            | Reads the keys and connects the rest

## Credits

The cars, the houses and the street objects come from [City Builder Bits](https://github.com/KayKit-Game-Assets/KayKit-City-Builder-Bits-1.0), by [Kay Lousberg](https://www.kaylousberg.com).
The sounds are made by [Kenney](https://kenney.nl), and come from [Starter Kit Racing](https://github.com/KenneyNL/Starter-Kit-Racing).
Both are free to use under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).
