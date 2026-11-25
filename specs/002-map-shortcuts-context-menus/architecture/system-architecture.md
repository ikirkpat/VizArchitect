# System architecture: Map shortcuts and right-click menus

No new services, projects or packages. Almost all the work is in `VizArchitect.App.Desktop`'s map
and main window. `VizArchitect.Core` changes in one small way: its `Changed` event now says what
changed (D2). Nothing new is read or written on disk.

```mermaid
flowchart LR
  User((Architect))

  subgraph Proc["Desktop process"]
    App["VizArchitect.App.Desktop [CHANGED]<br/>pan, zoom, drag boxes,<br/>right-click menus, shortcuts"]
    Core["VizArchitect.Core [CHANGED]<br/>Changed event carries the change"]
  end

  subgraph Disk["This machine's disk"]
    Folder[("System folder<br/>unchanged")]
    Settings[("Machine settings<br/>unchanged")]
  end

  User -->|mouse, wheel, right-click,<br/>Ctrl/Cmd+N/O/S, Delete/Backspace| App
  App -->|Apply, Save, Open| Core
  Core --> Folder
  Core --> Settings
```

Nuances:

- **Zoom, pan and box positions live only in the map canvas** (D1, D3). They're never saved, never
  count as unsaved work, and never reach Core. A new system (a new box list) resets all three, and
  the automatic layout (MSAGL) places every box once.
- **The canvas's position and zoom math sits in two small classes in `Map/`**, next to
  `BoxLayout`: `MapViewport` (zoom, pan, screen ↔ map points) and `BoxPlacements` (which box goes
  where). The canvas only draws and turns pointer input into calls on them. This follows the
  "layout is a separate class that only works out positions" pattern and lets both be unit tested.
- **A box keeps its spot through an ID change** because Core's `Changed` event carries the applied
  change (D2). The map view model sets the new box's `PreviousKey` from an
  `EditComponentChange`, and the canvas moves the spot over.
- **New boxes appear only from the right-click menu** now (the Add component button is gone), so a
  new box always has a right-click spot to go to.
- **Shortcuts use the platform's command key**: Ctrl on Windows and Linux, Cmd on macOS, read from
  Avalonia's platform hotkey settings. They're set on the File menu items, so the menu shows them
  and a shortcut does exactly what its item does, including being greyed out.
- **Delete and Backspace** are key bindings on the map view bound to `RemoveComponentCommand`. The
  canvas takes keyboard focus when clicked. Dialogs are separate modal windows, so the keys can't
  reach the map while one is open.
- **Request breakdown 11** (the pattern on later map levels) builds nothing now, so it has no flow.
  `MapCanvas`'s menus and pointer rules are written for "the level shown", ready to reuse.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Where are the boxes' positions kept while the system is open? | [box-positions](decisions/box-positions/question.md) | Decided: Inside the map canvas |
| D2 | How does a box keep its spot when its component's ID changes? | [position-through-id-change](decisions/position-through-id-change/question.md) | Decided: Changed event says what changed |
| D3 | How are panning and zooming built? | [pan-and-zoom](decisions/pan-and-zoom/question.md) | Decided: Canvas transform |
| D4 | What dialog does Rename open? | [rename-dialog](decisions/rename-dialog/question.md) | Decided: Separate rename dialog |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred
  decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an
  API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:**
- C1: request breakdown 10 (Edit system and Code location buttons stay) had no flow; added
  [system-buttons](vizarchitect-app-desktop/flows/system-buttons.md). Breakdown 11 builds nothing,
  which is noted above.
- C3: the app has no API and no endpoints, so no API contract file is written.
- C5: D1 puts placement rules in the view layer; moved them out of the canvas control into
  `BoxPlacements` in `Map/`, so they follow the "layout is a separate class" pattern and stay unit
  testable.
- C4: D2 changes Core's `Changed` event, which the Core module doc describes; added that change.
- No ER diagram: nothing touches a database.
