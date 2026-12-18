# D2: Which per-user folder holds the default code artifacts folders?

## Decision (2026-12-18)

Decided: A. `LocalApplicationData`.

## What this decision is solving

A system set to **This machine only** gets a default code artifacts folder named after its ID
(`shop`, `shop-2`). It needs a parent folder that every supported OS gives one user for app data,
kept like saved work (not a cache the OS may clear).

| Today | Where |
| --- | --- |
| Machine settings live in `ApplicationData/VizArchitect/` (`code-locations.json`, `code-editor.json`, `recent-plans.json`, `generation.json`) | `src/Core/VizArchitect.Core/ApiAdapters/VizArchitectCoreOptions.cs:57` |

What .NET gives for each on the three OSs:

| Folder | Windows | macOS | Linux (Ubuntu) |
| --- | --- | --- | --- |
| `ApplicationData` | `%APPDATA%` (roams with the user's profile) | `~/Library/Application Support` | `~/.config` (`$XDG_CONFIG_HOME`) |
| `LocalApplicationData` | `%LOCALAPPDATA%` (stays on the machine) | `~/Library/Application Support` | `~/.local/share` (`$XDG_DATA_HOME`) |

Neither is a cache folder on any OS.

## Fixed whatever is picked

- The list of code artifacts folders (`code-artifacts-folders.json`) stays beside the other
  machine settings, in `ApplicationData/VizArchitect/`.
- Default folders go in a `code-artifacts` folder under the picked parent, one per system.
- `VizArchitectCoreOptions` gets the path, so tests can point it at a temporary folder.

## The question

> "Should default code artifacts folders go under `LocalApplicationData` or under
> `ApplicationData` beside the settings?"

## Why it matters

The request asks for the usual per-user data place on Windows, macOS and Linux, kept apart from
the settings and never cleared on its own ([request](../../../request.md#non-functional-requirements)).
Code artifacts can be large. On Windows, `ApplicationData` roams with a user's profile, which is
the wrong place for large files that belong to one machine. On Linux, `~/.config` is meant for
settings, not data.

## Options

| Option | File | Summary |
| --- | --- | --- |
| A. `LocalApplicationData` | [local-app-data.md](local-app-data.md) | `<LocalApplicationData>/VizArchitect/code-artifacts/<id>` |
| B. Beside the settings | [beside-settings.md](beside-settings.md) | `<ApplicationData>/VizArchitect/code-artifacts/<id>` |

## Recommendation

**A. `LocalApplicationData`.** It's each OS's place for one user's own data on one machine:
`%LOCALAPPDATA%` doesn't roam on Windows, `~/.local/share` is the XDG data folder on Linux, and on
macOS both resolve to `~/Library/Application Support`. Pick **B** only if keeping everything the
app writes under one folder matters more than following each OS's rules.
