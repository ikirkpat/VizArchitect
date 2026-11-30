# D4: How does the command-line app read its commands?

## Decision (2026-11-30)

Decided: System.CommandLine ([system-commandline.md](system-commandline.md)), after comparing it with CommandLineParser ([commandlineparser.md](commandlineparser.md)).

## What this decision is solving

The command-line app takes commands with arguments and options (a folder, IDs, names, `--text`),
and must describe its own commands so an agent can learn them (request breakdown 1.1).

| Today | Where |
|---|---|
| No command-line app exists | `src/Apps/` has only `VizArchitect.App.Desktop` |
| NuGet versions are set centrally | `Directory.Packages.props` |
| The desktop's packages | `src/Apps/VizArchitect.App.Desktop/VizArchitect.App.Desktop.csproj:11-16` |

## Fixed whatever is picked

- One command per user action, grouped by item: `system`, `component`, `build-unit`,
  `external-system`, `link`, `code`, `map`, `find`, `patterns` (see the CLI contract).
- Every command takes `--folder` (default: the current folder) and `--text`.
- A `describe` command prints every command, its arguments and its output shape as JSON.

## The question

> "Do we parse the command line with a library, or by hand?"

## Why it matters

Code Style asks us to reuse existing infrastructure before making new concepts (DRY) and not to
get fancy. The conventions don't forbid NuGet packages for an app.

## Options

| Option | File | Summary |
|---|---|---|
| System.CommandLine | [system-commandline.md](system-commandline.md) | Microsoft's parser: commands, options, validation and help built in |
| CommandLineParser | [commandlineparser.md](commandlineparser.md) | Community parser: one attributed class per verb; verbs are flat |
| Hand-written parser | [hand-written.md](hand-written.md) | A small parser of our own over `args` |

## Recommendation

**System.CommandLine.** It's Microsoft's own, stable parser; it gives sub-commands, typed options,
error messages and help for free, and its command tree is what `describe` walks. Hand-writing is
better only if we want no new package at all.
