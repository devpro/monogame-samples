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

## Run the pipeline locally

[IstarCI](https://github.com/devpro/istarci) runs the GitHub Actions pipeline in Docker before the push.
`istarci add` and `istarci install-hook` set it up for this repository.
