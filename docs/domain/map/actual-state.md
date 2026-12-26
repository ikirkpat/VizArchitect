# Actual State

The actual state is what a system looks like now, as opposed to what a plan proposes. Every system
has one, kept in its system folder next to its plans, except its code artifacts (each build unit's
generated contents, the links between them, external packages, package groups, when each build unit
was last generated and when the system's code was last read), which are kept wherever the system's
[Code Artifacts Storage](../storage/code-artifacts-storage.md) says: in the system folder,
or in this machine's code artifacts folder. Every plan is stored as a difference from
it: only what the plan adds, changes or removes. Today it's made up of the system's components,
which the user adds by hand, their build units and the integrations between those build units, its external systems, and the
integrations between systems, each build unit's generated contents (namespaces, code folders,
code files, types and members) and the links found between them, the external packages they use,
the package groups made by hand, the regions made by hand with the nodes placed in them and their
connections, when each build unit was last generated, and the time the system's code was last read. Reading the code to
update it (a "refresh") happens only when the user asks, so the actual state can be out of date
until someone refreshes it.

**Rules:**
- A system has exactly one actual state.
- Components added outside a plan, including during setup, are part of the actual state, not of a
  plan.
- The actual state is refreshed from the code only when the user asks, for one build unit or all
  of them. Opening a system doesn't
  read the code, so opening stays fast.
- The time of the last refresh is always shown. Before the code has ever been read, it shows
  "Never refreshed". It's this machine's own time when the system is set to This machine only.
- When the system is set to This machine only, each machine has its own code artifacts; a machine
  that hasn't generated a build unit shows it as never generated.
- External systems added outside a plan are part of the actual state.
- Integrations made outside a plan are part of the actual state. Built-in integration patterns and
  points aren't; they're part of the product.
- Changes to the actual state reach the system folder only at the next File → Save in the desktop
  app; the command-line app saves them straight away.
- Generated contents come only from the code and can't be changed by hand in the actual state; a
  plan can add, change and remove them.
- Generating is unsaved work until the next File → Save in the desktop app; the command-line app saves it straight away.
- External packages are part of the actual state.
- Package groups made outside a plan are part of the actual state. A refresh that empties a
  package group removes it.
- Plans are independent differences from the actual state; one plan can't build on another.
- After a refresh, or a change made by hand outside a plan, plan changes that no longer line up
  with the actual state are flagged for the user to fix by hand. Plan changes the code now matches
  are flagged "This already exists in the code." (the request planned a "built" mark instead).
- While a plan is open, changes go into the plan, not the actual state; with no plan open, they go
  into the actual state.
- Regions made outside a plan are part of the actual state, with their positions, rotations and sizes. A
  refresh never adds or removes a region.

**Watch out:** the actual state has no class of its own in the code: it's the system's components
plus `LastRefreshedAt` on `SoftwareSystem`. The system open in the app (`OpenSystem`) shows the
actual state with the user's unsaved changes already applied; the actual state in the system
folder is the one as of the last save.

**In code:**

- **Domain** — no class of its own: the `Components` and `LastRefreshedAt` of `SoftwareSystem`
  (`src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`). Reading the code to refresh it isn't
  built yet, so `LastRefreshedAt` is only ever read from the system folder.
- **Data** — the `lastRefreshedAt` field of the system file, `<system-id>.vas` (`SystemFileDocument`,
  `src/Core/VizArchitect.Core/Storage/SystemFileDocument.cs`) and the `components/<id>.json`
  files (`ComponentFileDocument`, `src/Core/VizArchitect.Core/Storage/ComponentFileDocument.cs`),
  written by `JsonSystemFolderStore`
  (`src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`).
- **UI** — the component boxes on the System level of the map, and the status bar's "Never
  refreshed" / "Last refreshed …" text (`SystemMapViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs`, with wording in `MapText`,
  `src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`).

**Related:**

- **belongs to** [System](system.md) — one actual state per system
- **has many** [Component](component.md) — the components added outside a plan
- **has many** [Integration](../integration/integration.md) — the integrations made outside a plan
- **has many** [External System](external-system.md) — the ones added outside a plan
- **has many** [External Package](external-package.md)
- **has many** [Package Group](package-group.md) — the ones made outside a plan
- **is kept in** [System Folder](../storage/system-folder.md) — next to the system's plans; except its code
  artifacts when they're kept on this machine only
- **has its code artifacts saved by** [Code Artifacts Storage](../storage/code-artifacts-storage.md)
- **has its code artifacts kept in** [Code Artifacts Folder](../storage/code-artifacts-folder.md) — when
  the system is set to This machine only
- **is the base of** [Plan](../planning/plan.md) — each plan is stored as a difference from the
  actual state
- **has many** [Region](region.md) — the ones made outside a plan

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 032](../../../specs/032-machine-only-generated-code/request.md), [Request 012](../../../specs/012-plans-on-the-map/request.md), [Request 001](../../../specs/001-initialize-system-components/request.md),
[Request 005](../../../specs/005-build-unit-installs-integration/request.md),
[Request 006](../../../specs/006-world-view-external-systems/request.md),
[Request 007](../../../specs/007-build-unit-code-map/request.md),
[Product discovery](../../product/discovery/general.md), `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`,
`src/Core/VizArchitect.Core/Storage/`, `src/Core/VizArchitect.Core/Editing/OpenSystem.cs`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs`,
`src/Apps/VizArchitect.App.Desktop/Text/MapText.cs`
