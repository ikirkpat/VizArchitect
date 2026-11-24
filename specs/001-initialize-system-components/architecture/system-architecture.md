# System architecture: Initialize a system and its components

Everything here is new: this is the first request with code. One desktop app runs in one process,
with the product logic in a separate module it references (D1).

```mermaid
flowchart LR
  User((Architect))

  subgraph Proc["Desktop process"]
    App["VizArchitect.App.Desktop [NEW]<br/>Avalonia, MVVM"]
    Core["VizArchitect.Core [NEW]<br/>systems, components,<br/>pending changes, storage"]
  end

  subgraph Disk["This machine's disk"]
    Folder[("System folder [NEW]<br/>system.json<br/>components/*.json")]
    Settings[("Machine settings [NEW]<br/>app-data/VizArchitect/<br/>code-locations.json")]
  end

  User -->|File menu, dialogs, map| App
  App -->|calls| Core
  Core -->|"File → Save / open"| Folder
  Core -->|code location, right away| Settings
```

Nuances:

- **Nothing is written to the system folder until File → Save** (request breakdown 6). Core keeps
  the open system with changes applied, plus a list of pending changes; a save writes only the files
  those changes touch, then empties the list (D3).
- **One file per item, named by ID** (D2): `system.json` at the root holds the system's own
  details, including an optional shared code location (a relative path, D4). Each component is
  `components/<component-id>.json`, and its owner's ID is recorded inside the file. IDs are typed
  by the user, use only `a-z`, `0-9` and `-`, and can be changed (request OQ12 to OQ14).
- **The machine's own code location skips the save** and goes straight to the app-data settings
  file, keyed by the system folder's path (D4, OQ10).
- **Component names are compared ignoring capital letters.** The request says names are unique
  within a system; this design reads "Orders" and "orders" as the same name. Overrule it in the
  request if the product should allow both.
- `VizArchitect.CodePort` and the .NET adapter aren't touched: nothing here reads code.

## Projects

```text
VizArchitect.sln                                   [NEW]
src/
  Core/VizArchitect.Core/                          [NEW]
  Apps/VizArchitect.App.Desktop/                   [NEW]
tests/
  Core/VizArchitect.Core.Tests/                    [NEW] unit
  Core/VizArchitect.Core.IntegrationTests/         [NEW] integration
  Apps/VizArchitect.App.Desktop.Tests/             [NEW] unit (view models)
  Apps/VizArchitect.App.Desktop.UiTests/           [NEW] headless UI
```

.NET 10, Avalonia 12, CommunityToolkit.Mvvm, MSAGL (`Msagl` package), xUnit,
`Avalonia.Headless.XUnit`.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Which projects should this request create? | [projects-to-create](decisions/projects-to-create/question.md) | Decided: Core and the desktop app |
| D2 | How is a system laid out in its folder on disk? | [system-folder-format](decisions/system-folder-format/question.md) | Decided: One file per item, amended |
| D3 | How is unsaved work held in memory until File → Save? | [unsaved-work-model](decisions/unsaved-work-model/question.md) | Decided: Pending change list |
| D4 | Where does each machine remember a system's code location? | [code-location-storage](decisions/code-location-storage/question.md) | Decided: App settings, amended (shared relative path too; machine side keyed by folder path) |
| D5 | How is the desktop app's screen code organized? | [desktop-ui-pattern](decisions/desktop-ui-pattern/question.md) | Decided: MVVM with CommunityToolkit.Mvvm |
| D6 | Which test framework and test suites does the project start with? | [test-suites](decisions/test-suites/question.md) | Decided: xUnit, plus headless UI tests |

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

- C1: breakdown 5.4 ("never refreshed") had no flow; added it to the open-system flow and the
  status bar in the new-system flow. Breakdown 2.6.1 (picking which code location is used) was
  added to the set-code-location flow.
- C2: Actual State had no class of its own; it's shown as the system's components plus
  `LastRefreshedAt` on `SoftwareSystem`, noted in the class diagram. Plan isn't touched by any
  action, so it isn't drawn. Unsaved Changes is `OpenSystem.PendingChanges`.
- C3: there are no endpoints, so no API contract. Passes trivially.
- C5: write operations return nothing, per `docs/conventions/code-style.md:13`. `OpenSystem` change
  methods and `Save` return `Task` or nothing, and screens reload from the `Changed` event. The
  only methods that return values are reads (`Load`, `CheckFolder`, `Get`) and the factory that
  makes an `OpenSystem`.
