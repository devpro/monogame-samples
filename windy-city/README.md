# Windy City

![The race on Michigan Avenue](screenshot.png)

Races on the real streets of the center of Chicago.

## Circuits

Circuit           | Lap    | Way
------------------|--------|-----------------------------------------------------------------------------------------------
The Loop          | 5.2 km | Michigan Avenue, the river, the Willis Tower, under the elevated train, and Grant Park
Magnificent Mile  | 2.5 km | South over the DuSable Bridge, along the river, and back over the bridge of LaSalle Street
Lakefront         | 4.0 km | Lake Shore Drive beside the lake, and the long straight of Michigan Avenue: wide and very fast
Skyscraper Sprint | 2.1 km | State Street, Randolph Street and LaSalle Street: short, with tight corners between the towers
City Zigzag       | 2.7 km | Sixteen corners between LaSalle Street and Michigan Avenue, one at almost every block
Loop Labyrinth    | 4.8 km | Twenty corners up and down the streets of the Loop, and a chicane on Michigan Avenue

The menu shows the map of each circuit, and starts with the Loop Labyrinth.
A checkered flag marks the start, and the dots after it go the way of the race.

## Ways to play

- **Race**: four cars, from one to five laps, and three levels for the rivals.
  The player chooses between fourteen cars, from race cars to a pickup, a tiny Lasley, two police cars and a slow taxi. The rivals take the fast ones.
- **Time trial**: alone against the clock.
- **Free drive**: the walls of the race are away, and the whole center is open. Thirty-three sights wait there, and the panel always names the next one.
  The visit goes on another day, and the map tells again what is known about a sight that was found.
  The map also shows the start of each race: L, or X on the pad, begins the race there.
  M, or Back on the pad, opens the large map. A target on it gives a green way on the map and on the road, and the panel names the next turn.

## Driving

The menu offers three ways to drive, also during a pause:

- **Sport**: real tyres, with help against locked wheels, wheelspin and a full spin.
- **Real**: the same tyres without that help. Hard braking locks the wheels, and a locked wheel does not steer.
- **Easy**: a stable car that drifts by itself after a press in a corner.

In Sport and Real, a short pull of the hand brake in a corner starts a slide.
Power holds it in the Exterminator, which drives its rear wheels, and steering against it ends it.
The rivals always drive in Easy.

While the car rolls back, the throttle brakes it first, and then drives ahead.

## Life in the city

Taxis, cars, vans, trucks, buses, ambulances and the police drive on the real streets, in the real directions.
They stop at red lights, keep their distance and brake for the player.
A hit pushes them away, and then they drive back into their lane.
People walk on the pavements and always jump out of the way of a car, so nobody is ever hit.
A driver who waits too long behind the player uses the horn, and the elevated train is heard from the next street.
In a race, the traffic stays behind the walls, and people watch and clap there.
The line **City** of the menu makes the streets busy, calm or empty.

## Weather

The menu and the pause change the weather and the time at any moment: sun, clouds, rain or snow, by day or by night.
Rain leaves three quarters of the grip and snow about half, for the player and for the rivals, who brake earlier too.
At night, the street lamps, the windows and the cars give the light.

## The city

The buildings stand where they do in the city, with their real outlines.
Their heights are real where the map knows them, and guessed for the small ones.
Many houses beside the streets are models, stretched a little to the shape of the real ones.
The Flamingo, the Picasso, the Bean, the lions of the Art Institute and the clocks of Marshall Field stand at their real places.
The blocks around the center are invented.
Navy Pier goes a kilometer into the lake, with a road around it, and its big wheel turns.

The pavement stands one kerb higher than the road: the car climbs it with a bump, and loses a little speed.

In a race and in the time trial, the blue line on the road shows the fast way, and it turns orange where the car must brake.

## Controls

Key                 | Xbox game pad        | Action
--------------------|----------------------|---------------------------------------------------------------------------------------
Enter               | Start, or A in menus | Choose, then pause and continue
Up, W or Left Shift | Right trigger        | Accelerate
Down or S           | Left trigger         | Brake, then drive back after a short stand
Left, right, A, D   | Left stick           | Steer
Space               | A                    | Hand brake: a short press in a corner starts a slide
Q, E, T             | Right stick          | Look left, right and up
R                   | Y                    | Put the car back on the road
C                   | Right shoulder       | Change the view
M                   | Back                 | Open and close the map, where Enter, A or a click sets a target, and L or X removes it
L                   | X                    | Show or hide the line, or race from a start in the free drive
F11                 | Right stick, pressed | Switch to full screen and back
Escape              | Start                | Pause and continue

## Code

File                                             | Role
-------------------------------------------------|-------------------------------------------------------------------------------
`Track.cs`                                       | Lists the races, with the bends of each lap
`Circuit.cs`                                     | Holds the lap, its walls, and the fast line
`Car.cs`, `CarSpec.cs`                           | Move the car from the forces of its tyres
`Garage.cs`                                      | Reads the model of each car once
`CarDynamics.cs`, `Tyre.cs`                      | Follow each axle and its grip, for Sport and Real
`Weather.cs`, `Precipitation.cs`                 | Choose the light and the grip, and let rain and snow fall
`TyreTraces.cs`                                  | Remembers the marks and the smoke of the tyres
`Contact.cs`, `Driver.cs`                        | Keep the cars out of the walls and of each other, and drive the rivals
`Race.cs`, `LapClock.cs`                         | Run the race with its rivals, and measure the laps
`Obstacles.cs`, `StreetFinder.cs`                | Stop the car in the open city, and find its street
`StreetGraph.cs`, `TrafficLights.cs`             | Join the streets into a network with lanes, and switch the lights
`Traffic.cs`, `Vehicle.cs`                       | Keep cars around the player, and drive each of them
`Crowd.cs`, `Pavements.cs`                       | Let people walk, watch the race and jump aside
`Boats.cs`, `CityLife.cs`                        | Sail the boats, and step all the life together
`Pavement.cs`                                    | Knows the roads, and the kerbs beside them
`Rumble.cs`                                      | Makes the pad shake with the tyres, the brakes, the kerbs and the hits
`Tour.cs`, `TourFile.cs`                         | Hold the sights of the free drive, and remember those that were found
`RoutePlanner.cs`                                | Finds the way to a target, and its next turn
`MapCursor.cs`, `MapPainter.cs`                  | Move over the large map, and paint it
`EngineMix.cs`, `CarSounds.cs`                   | Mix the recordings of the engine, and play the sounds of the car
`CitySounds.cs`, `SoundField.cs`                 | Play the traffic, the horns, the train and the applause, from where they are
`SoundMaker.cs`                                  | Makes the horns, the wind and the rain
`CityMap.cs`, `Polygon.cs`                       | Read the map, and work on its outlines
`CityBuilder.cs`, `Facades.cs`                   | Raise the city, and choose the look of each building
`SharedWalls.cs`                                 | Leaves out the walls that two parts of a building have in common
`NavyPier.cs`, `StreetFurniture.cs`              | Build the pier with its wheel, and the small things on the pavements and roofs
`Landmarks.cs`                                   | Builds the statues and the signs of the famous places
`BuildingKit.cs`, `PropBuilder.cs`               | Put models on the houses of the map, and park cars
`MeshBuilder.cs`, `Images.cs`                    | Join the shapes into blocks, and load the images
`CityRenderer.cs`, `CarView.cs`, `CarPose.cs`    | Draw the city, the shadows and the cars
`LifeView.cs`, `VehicleView.cs`, `PeopleView.cs` | Draw the traffic, the people, the birds and the steam
`Coachwork.cs`                                   | Builds the bus, the van and the boat
`Menu.cs`                                        | Holds the lines of a menu
`WindyCityGame.cs`                               | Reads the keys and connects the rest
`WindyCityGame.Map.cs`                           | Shows the large map, and leads to the target

`Assets/Shaders/City.fx` gives the light. After a change, the compiler of the same version as MonoGame makes it again, on Windows:

```bash
dotnet tool install dotnet-mgfxc --version 3.8.4.1 --tool-path <folder>
<folder>/mgfxc windy-city/src/WindyCity/Assets/Shaders/City.fx windy-city/src/WindyCity/Assets/Shaders/City.mgfxo /Profile:OpenGL
```

`node windy-city/scripts/build_city.mjs` downloads the map again.

## Credits

The city is made from [OpenStreetMap](https://www.openstreetmap.org/copyright), © OpenStreetMap contributors, under the [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/).
The cars and the [downtown buildings](https://sketchfab.com/3d-models/downtown-buildings-set-low-poly-model-7378e7fb9c914c39880d9913a6f4e1d6)
are made by [Daniel Zhabotinsky](https://sketchfab.com/DanielZhabotinsky):
[Exterminator '00](https://sketchfab.com/3d-models/exterminator-00-low-poly-model-857f048c4bbb40b4be4fb0b765a52116),
[Kiri '94 Racemod](https://sketchfab.com/3d-models/kiri-94-racemod-low-poly-model-64d5d6f074a84717ac6d764f35c95285),
[Canyon '75 Taxi](https://sketchfab.com/3d-models/canyon-75-taxi-low-poly-model-9e8f92a215784f3d8aaaaeab1bef54c4),
[Exterminator '00 Interceptor](https://sketchfab.com/3d-models/none-c7f7365a7ef64c839ba55e802ff37319),
[Phoenix 455 '71](https://sketchfab.com/3d-models/phoenix-455-71-low-poly-model-955edc733c6d44fabc0ad7c246a15896),
[Tiara GT '83 Tuned](https://sketchfab.com/3d-models/tiara-gt-83-tuned-low-poly-model-59a0eaaa2af144b2956957e7032d0221),
[Coupe '33 Hot Rod #2](https://sketchfab.com/3d-models/coupe-33-hot-rod-2-low-poly-model-c880d700b7ec445ea9718e1b73f97e3e),
[Lasley '67](https://sketchfab.com/3d-models/lasley-67-low-poly-model-1269720ec7b84c899eac77c1d325141e),
[LCT 3000 '95](https://sketchfab.com/3d-models/lct-3000-95-low-poly-model-663a0953c038434a918cb85725c88ffa),
[Shvan '92](https://sketchfab.com/3d-models/shvan-92-low-poly-model-09d718c9cf72401b8534d265a06a803f),
[Shvan '92 Ambulance](https://sketchfab.com/3d-models/shvan-92-ambulance-low-poly-model-2856dd3c61f940909dced9a5c0379484),
[Riverside '88](https://sketchfab.com/3d-models/riverside-88-low-poly-model-8509a7f82665442592627940b7a1cfab),
[Bokaroo '67](https://sketchfab.com/3d-models/bokaroo-67-low-poly-model-22015d1863d6455aa31cfd738b972c50),
[Doutrive '78](https://sketchfab.com/3d-models/doutrive-78-low-poly-model-30700a84311c4bea9ef722f0773ce92a),
[Kiri '86](https://sketchfab.com/3d-models/kiri-86-low-poly-model-5c17c582ef9549798f694b660feea42a),
[Lightbody Lifted '85](https://sketchfab.com/3d-models/lightbody-lifted-85-low-poly-model-67beae18c3d24be68f9c8f0ec382d8e3),
[Fairheaven LT '80](https://sketchfab.com/3d-models/fairheaven-lt-80-low-poly-model-e2678da920cc4be68dbc193727919ffb),
[Fairheaven LT '80 Cop Cruiser](https://sketchfab.com/3d-models/fairheaven-lt-80-cop-cruiser-low-poly-model-61766c1e6e1e4b2b803c174f33433a74),
[Fairheaven SW '84](https://sketchfab.com/3d-models/fairheaven-sw-84-low-poly-model-aa0becb6e854422596cac6b21bf79787),
[Negotiator '80](https://sketchfab.com/3d-models/negotiator-80-low-poly-model-892b2684fb37442299bfad9222cf331c),
and [MD '84 Armored](https://sketchfab.com/3d-models/md-84-armored-low-poly-model-26e809cce40e4359a3199649f12ef295).
The [brownstones](https://sketchfab.com/3d-models/brownstone-building-set-low-poly-model-b15e6344acd844eabc823e1cc8332574)
and the [small shops](https://sketchfab.com/3d-models/midcity-buildings-set-low-poly-model-d5cbc471d20c4c9da31c3df656648916) are also made by Daniel Zhabotinsky.
Two more sets of [Chicago](https://sketchfab.com/3d-models/chicago-buildings-950b3d8a998c41ecb06e6ba85da3e1f6)
[buildings](https://sketchfab.com/3d-models/realistic-chicago-buildings-c4a3993ef1e84e6d9d5a15c78da88aae) are made by [99.Miles](https://sketchfab.com/Mazen220).
All these models are under [CC-BY 4.0](https://creativecommons.org/licenses/by/4.0/). The game gives another paint to the cars without a livery.
The people are made by [Quaternius](https://quaternius.com), under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/):
[Man](https://poly.pizza/m/HMnuH5geEG), [Man in Suit](https://poly.pizza/m/mQnGoME1ez), [Woman Casual](https://poly.pizza/m/jpKRgGDxhk),
[Woman in Dress](https://poly.pizza/m/zMyPlQXBzq), [Woman](https://poly.pizza/m/AQsd9ngvKU) and [Woman in Tank Top](https://poly.pizza/m/XqzeZGB7iU).
The images of the ground and the walls come from [Poly Haven](https://polyhaven.com), under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).
The engine and the hits come from [Stunt Rally](https://github.com/stuntrally/stuntrally3), by CryHam, the hits from recordings of [Halleck](https://freesound.org/people/Halleck/),
under [CC-BY 4.0](https://creativecommons.org/licenses/by/4.0/).
The [train](https://opengameart.org/content/freight-train-passing-by-with-fast-whooshes) is by Soundsnap, under [GPL 3.0](https://www.gnu.org/licenses/gpl-3.0.html).
The [applause](https://opengameart.org/content/applause-in-a-large-hall-or-church) by eXpl0it3r and the [street](https://opengameart.org/content/high-traffic-road-sounds) by IgnasD
are under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). These three are cut into loops.
The [tyres](https://opengameart.org/content/car-tire-squeal-skid-loop) are by qubodup, from a recording of [Tom Haigh](https://freesound.org/people/audible-edge/sounds/71739/),
under [CC-BY 3.0](https://creativecommons.org/licenses/by/3.0/).
