# monogame-samples: agent context

A set of small, independent games made with MonoGame, on .NET and C#.

Path                | Role
--------------------|-----------------------------------------------------------------------------
`dungeon-slime`     | Follows the official 2D tutorial, with its own `GameEngine` and content
`rogue-3d`          | Action dungeon crawler, through woods, graves and snow too
`car-race`          | Arcade race against three cars
`comet-karts`       | Kart race with items, in three worlds
`dungeon-shooter`   | First-person shooter against skeletons, on three generated floors
`fallen-keep`       | Dark action game: a knight in armour, fallen soldiers, fires that save, and a castle over a windy gorge, with a realistic light
`night-shift`       | Driving game in an open city, with licences, races, a garage and tyres that lose their grip
`planet-hopper`     | Third-person platform game over floating islands
`quiet-vale`        | Role-playing game: a valley, a snowy road, old galleries, a harbour in the rain, a sunny island, a companion, stones that give spells
`space-shooter`     | Shooter with waves of enemies
`stardust-salvage`  | Third-person adventure with a tale: six weapons that grow, a stall, eight bosses, nine worlds with their weather, hidden treasures
`tiny-civilization` | Turn-based strategy against one rival
`war-of-realms`     | Turn-based war on hexagons, with allies and a group of heroes
`windy-city`        | Race and free drive in the center of Chicago, made from a real map, with a realistic light
`launcher`          | Window that lists the samples and starts the chosen one: a new sample is added to its `Sample.cs` and its project file
`shared`            | `SampleKit`: window, input, 3D shapes, animated models, text and screenshots, for every sample except `dungeon-slime`

## Working rules

- **Every command runs in the foreground, and the agent waits for it.**
  No background command, no subagent, no fork, no parallel task, even for a long command, research or a read-only investigation.
- **The machine is left as it was found, apart from the intended changes.**
  What a check creates, a container, a process, a worktree, a scratch file, is removed whether it passes or fails.
- Linters are never run by an agent, and never imitated by hand: no `markdownlint`, no `yamllint`, no rewrapping a paragraph so a tool is quieter.
  The pipeline runs them, and the owner decides about every finding.
  Test commands are not linters.
- `neatmd` is a formatter, not a linter.
  If installed, as the npm package or in `~/repos/neatmd` (`node ~/repos/neatmd/bin/cli.js`),
  it runs with `--check` on every changed Markdown file,
  and each change it proposes is read: a right one is kept, a wrong one is reported as a neatmd issue instead of applied.
- Preserve existing comments and formatting when editing a file.
- If installed, the IstarCI daemon runs the pipeline on every commit by itself, so an agent never starts a run.
  `istarci wait` waits for the run of `HEAD` and prints the log of each job that failed, and the `pre-push` hook gates a push on it.
- Test before code when applicable: a regression test is seen failing for the stated reason before the fix.
- Commit only when asked, and **never push**.
  A commit goes on the current branch, and a feature branch is created only when a commit is asked for and the checkout is on `main`.
  A commit never names the agent (Claude, for example), so it has no `Co-Authored-By` line for it.
  Its first line is short and sums up the change, then an empty line, then the details.
- Shell scripts are `snake_case` and committed with the executable bit (`git update-index --chmod=+x`).
- Headers stay: short documentation still has sections.
- Documentation is as short as possible.

## Hard rules

- **A third-party container image is never run on this workstation.**
  No `docker run` and no `docker pull` of an image not published by Docker or by GitHub, scanners, linters and helper images included.
  A tool is installed as a local binary, and a tool with no local install path is left unwired and reported, never run from an image as a workaround.
  The images the repository already names, in `.istarci.yml`, a compose file or a task, were chosen by the owner and are the only exception.
- **Only GitHub Actions published by `github` or `docker` are used in workflows.**
  The reusable workflows and actions of `devpro/github-workflow-parts` are also allowed.
- **A tool is downloaded from its official release, and its SHA256 checksum is verified.**
  This holds for a workflow, a pipeline, a script and a Dockerfile, for every tool that no package manager of the runner or the image provides.
  An action outside the catalog becomes such an explicit download.
- **The tooling is bash and Node.js only.**
  A helper or a script is never written in Python.

## Writing style

Applies to Markdown, code comments, commit messages, command output, input descriptions, error messages and prose in scripts.

- **Natural, simple English, in the style of ASD-STE100.**
  Short sentences in the active voice, with common words.
- **A comment says why, not what, and the why is timeless.**
  The code says what it does.
  A comment records only what cannot be read off it: the failure it prevents, the constraint that made the obvious shape wrong,
  the alternative rejected and why.
  Never "used to", never "this replaced": a comment is not a conversation log.
- **A code comment starts with a verb and lower case, without a full stop when it is a single sentence.**
  "sets X for Y", "uses X, because Y", "does X, so that Y".
  Not "Read by X as Y, the Z being W".
- **One thought per line.**
  Every sentence starts on its own line, and a long one breaks at a clause boundary (after a comma, before "and" or "so"), never mid-clause.
  Lines follow `.editorconfig`: at most 180 characters, and 240 in Markdown.
- **No em dash, no en dash, nor a spaced hyphen standing in for one.**
  A colon, a comma, or a full stop.
- **No second person.**
  "The working tree", not "your working tree"; `<token>`, not `<your-token>`.
- Conventions are the repository's: a report states what the repository does, not what the reader asked for.
- `ini` is the fence language for `.properties` blocks, and `>` marks UI navigation, for example **Settings > General**.

## Repository conventions

- A sample lives in `<sample>/src/<Project>`, with its tests in `<sample>/test/<Project>.UnitTests` and its controls in `<sample>/README.md`.
  Every project is listed in `MonogameSamples.slnx`.
- The rules of a game live in classes that never use `GraphicsDevice`, `Keyboard` or the clock, so that a test runs them without a window.
  The `*Game` class only reads the input, steps the rules and draws.
- Random numbers come from a `Random` that the caller gives, so that a seed replays the same game.
- The samples on `SampleKit` need no content pipeline: they draw with `Shapes` and `Hud`,
  or with glTF models that `SampleKit.Models` reads at runtime.
- A model goes in `<sample>/src/<Project>/Assets`, unchanged, next to the licence of its pack.
  Its licence must allow free sharing without a sale, such as CC0, CC-BY, CC-BY-SA, CC-BY-NC or GPL.
  A model without a known licence is not used, and only the models that a sample draws are added.
  The model, its author and its licence are named in the `README.md` of the sample.
- A package version is set in `Directory.Packages.props` only, never in a project file.
- The samples run on Windows and Linux, with the `DesktopGL` platform of MonoGame.

## Commands

```bash
dotnet build
dotnet test
dotnet run --project rogue-3d/src/Rogue3D
```

A change to the drawing is checked on a screenshot, which the game takes by itself before it exits:

```bash
dotnet run --project car-race/src/CarRace -- --seed 1 --hold Up --frames 400 --screenshot <file>.png
```

`--press Enter,F` presses keys one after the other, and `--hold Up,Space` keeps keys down.

## Continuous integration

IstarCI runs the GitHub workflows locally on every commit, so CI is checked without a push.

- `istarci wait` waits for the run of `HEAD` and exits with its result, printing the log of each failed job.
- `istarci status` shows the last run, `istarci logs` its logs and `istarci posture` the security findings.

IstarCI is installed in WSL only.
From Windows, in PowerShell or Git Bash, the same commands run from the root of the repository through `wsl`:

```bash
wsl -- bash -lic "istarci wait"
```
