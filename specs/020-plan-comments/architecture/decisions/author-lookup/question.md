# D4: Where and how is a note's author found?

## Decision (2026-12-09)

Decided: C. Each app finds it.

## What this decision is solving

Each note records its author: the git email set for the code's repository, else the general git
email, else the computer login name (Q2); plus whether an agent (the command-line app) or a person
(the desktop) wrote it (Q3). Each app may find it its own way later.

| Today | Where |
|---|---|
| Core already knows which app it runs in (`FrontEnd`), set by each app at startup | `src/Core/VizArchitect.Core/ApiAdapters/VizArchitectCoreOptions.cs:35`; `src/Apps/VizArchitect.App.Cli/Startup.cs:26` |
| Core reaches anything outside itself through a port with one implementation, registered by `AddVizArchitectCore` | Core module doc, "Ports with one JSON implementation each" |
| Core reads this machine's settings in `Settings/` | Core module doc, `Settings/` |
| Only the desktop starts outside programs, from its `Launching/` layer | Desktop conventions, Launching |
| Nothing in the product calls git today | Service-level diagram |

## Fixed whatever is picked

- The note keeps only the author's name (email or login) and whether it's an agent, never how it
  was found.
- The code location in use decides which repository's git email is tried first.
- Agent or person comes from `FrontEnd`.

## The question

> "Does Core find the author through a port it implements by running `git config`, through a port
> it implements by reading git's config files itself, or through a port each app implements and
> hands to Core?"

## Why it matters

The Core module doc puts every outside dependency behind a port with one implementation registered
by `AddVizArchitectCore`, and both apps share Core's logic. Running git is a new outside program
for Core (the external dependencies doc changes). Reading git's files means copying git's rules
(includes, conditional includes, worktrees). Each app finding it means two copies of the same steps.
All three are allowed by the conventions.

## Options

| Option | File | Summary |
|---|---|---|
| A. Core runs git | [core-runs-git.md](core-runs-git.md) | `INoteAuthorFinder` in Core, `GitNoteAuthorFinder` runs `git config user.email` in the code location, then without it, then falls back to the login name. |
| B. Core reads git's files | [core-reads-files.md](core-reads-files.md) | Same port; reads `.git/config` and the user's `~/.gitconfig` itself. |
| C. Each app finds it | [apps-find-it.md](apps-find-it.md) | Port in Core.Api; each app implements it and passes it in at startup. |

## Recommendation

**A.** Asking git gives exactly git's answer, with every include rule, and keeps one copy of the
steps in Core, where the CLI and the desktop both get it. It falls back cleanly when git isn't
installed. C is the better choice once an app (such as a future VS Code extension) really finds
authors differently; the port can move to Core.Api then.
