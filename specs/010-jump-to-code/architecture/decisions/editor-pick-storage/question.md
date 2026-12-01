## Decision (2026-12-01)

**Core machine settings** ([core-machine-settings.md](core-machine-settings.md)).

# D1: Where is the architect's picked code editor kept?

**What this decision is solving**

The architect picks a code editor once per machine (Edit → Code Editor…), and the product
remembers whether it has shown the "pick an editor" hint. Both must survive restarts and stay on
this machine only. Opening the editor is the desktop app's job (your direction); this question is
only about where the pick is *kept*.

| Today | Where |
|---|---|
| This machine's code locations are kept by Core, in `<app-data>/VizArchitect/code-locations.json` | `src/Core/VizArchitect.Core/Settings/JsonCodeLocationSettings.cs:12` |
| Core writes every file through `SafeFileWriter` | `src/Core/VizArchitect.Core/Settings/JsonCodeLocationSettings.cs:101` |
| "The app never reads or writes a file itself" | `docs/architecture/components/vizarchitect-app-desktop/conventions.md:173` |
| The desktop gets only `ISystemSessions` from Core's container | `src/Apps/VizArchitect.App.Desktop/App.axaml.cs:45` |

**Fixed either way:** the known editors (VS Code, Rider, Visual Studio, Other…) and how each is
started live in the desktop app. The pick is an editor ID plus, for Other…, the command the
architect typed. The command-line app never reads it.

**The question**

> "Should Core keep the picked code editor in this machine's settings, or should the desktop app keep its own settings file?"

**Why it matters**

The desktop's conventions say the app never touches files; Core owns the machine settings and
writes them safely. Keeping the pick in the app follows "opening the editor is app-level" more
literally, but breaks that rule and adds a second settings writer.

**Options**

| Option | File | Summary | Convention it breaks |
|---|---|---|---|
| Core machine settings | [core-machine-settings.md](core-machine-settings.md) | Core keeps the pick as plain data (ID + command) behind a new Core.Api interface; the app decides what it means and launches it. | None |
| Desktop settings file | [desktop-settings-file.md](desktop-settings-file.md) | The desktop app reads and writes its own `code-editor.json`. | Desktop conventions: "The app never reads or writes a file itself" |

**Recommendation**

Core machine settings. Core only stores the pick as data and never launches anything, so the
split you asked for holds: Core knows, the app opens. Pick the desktop file only if you'd rather
keep every trace of editors out of Core and accept a recorded exception to the file rule.
