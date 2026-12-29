# Contributing

## Build and test

```bash
# builds every sample
dotnet build

# runs every test
dotnet test

# runs the tests of one sample
dotnet test --project rogue-3d/test/Rogue3D.UnitTests
```

## Options of the samples

Every sample except `dungeon-slime` accepts these options, after `--`.

Option                | Effect
----------------------|--------------------------------------------------------------
`--seed 1`            | Replays the same random numbers
`--screenshot <file>` | Ignores the keyboard, saves a PNG file, then exits
`--frames 120`        | Sets the number of updates before the screenshot
`--press Left,F`      | Presses keys one after the other, before the screenshot
`--hold Up,Space`     | Keeps keys down until the screenshot
`--size 3840x2160`    | Sets the size of the screenshot, which is 1280x720 without it
`--quality Light`     | Draws the screenshot in `Light`, `Balanced` or `Beautiful`, which is the default

## Change the light of the samples

`shared/src/SampleKit/Drawing/Scene.fx` holds the light, the shadows, the sky and the water of every sample.
Its compiled form, `Scene.mgfxo`, is in the repository, so that a build needs no shader compiler.
It is made again after each change, with the tool of MonoGame, in the version of `Directory.Packages.props`:

```bash
dotnet tool install --global dotnet-mgfxc --version 3.8.4.1
cd shared/src/SampleKit/Drawing
mgfxc Scene.fx Scene.mgfxo /Profile:OpenGL
```

The tool runs on Windows, and on Linux with Wine.

The world is drawn twice in one frame when a sample has a sun, once for the shadows.
`DrawWorld` must thus change nothing in the game.

## Run the pipeline locally

[IstarCI](https://github.com/devpro/istarci) runs the GitHub Actions pipeline in Docker before the push.
`istarci add` and `istarci install-hook` set it up for this repository.
