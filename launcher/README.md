# Launcher

![The list of the samples](screenshot.png)

Shows every sample, and starts the chosen one in its own window.
The list comes back when the game is closed.

```bash
dotnet run --project launcher/src/Launcher
```

The first run builds every sample, so it takes longer than the next ones.

## Controls

Key                     | Xbox game pad        | Action
------------------------|----------------------|-------------------------------
Up and Down, or W and S | Left stick or D-pad  | Choose a game
Enter, Space or a click | A                    | Play
F10                     | Start                | Set the picture of every sample
F11                     | Right stick, pressed | Switch to full screen and back
Escape                  | Back                 | Quit

## Code

File               | Role
-------------------|----------------------------------------------------
`Sample.cs`        | Lists the samples
`SampleList.cs`    | Holds the chosen sample
`SampleFolders.cs` | Finds the program and the picture of a sample
`LauncherGame.cs`  | Reads the keys, draws the list and starts a sample

A new sample is added to `Sample.cs` and to `Launcher.csproj`.
