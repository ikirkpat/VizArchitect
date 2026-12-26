# System

A system is a user-defined system that a team sets up by hand so it can plan changes against it.
It's shown as one box in the world view, the top level of the map, next to the external systems it
interacts with; drilling into that box shows the System level, made up of components. Any developer on the team creates one in the
desktop app with **File → New system**, or with the command-line app's create command, which saves
it into its folder straight away, giving it an ID, a name and, if they like, a description.
The system exists only as unsaved work in the app until its first save, when the person picks the
system folder that will hold it from then on. Nothing at the System level comes from the code; the
user controls everything about a system.

**Also known as:** `SoftwareSystem` in the code (because `System` clashes with .NET's root
namespace).

**Rules:**
- A system needs an ID and a name. Its description is optional.
- The ID is typed by the user, may only use lowercase letters, digits and hyphens, and must start
  with a letter (like `orders-api`). Anything else is refused, and the user is told why.
- The name can't be blank.
- The ID, name and description can all be changed later. When the ID changes, the system's
  components move with it, and its system file is renamed to match at the next save.
- Each system has its own system folder, and a system folder holds one system.
- In the desktop app, a new system is unsaved work until its first save; nothing is written to
  disk before then.
- Only one system can be open in the desktop app at a time; each command-line command works on one
  system.
- A system uses at most one code location at a time in v1, and it doesn't need one: a system can
  be created, opened and viewed without its code.
- Opening a system doesn't read its code, so opening stays fast.
- A system has one code artifacts storage choice, This machine only or This system's files, set in
  Edit System. A new system starts with This machine only; a system saved before the choice existed
  has This system's files.
- When its code was last read is saved with its code artifacts, so it's per machine when the system
  is set to This machine only.
- A system has the "system dependency" and "system dependency target" points automatically, and
  they can't be removed.
- A system can be the source or target of "calls out to" links.
- The open system's box can't be removed from the world view.
- A system's ID and name can't be the same as one of its external systems'.
- The open system's box, and every box inside it at every level, is drawn blue to show it's
  owned by the open system: a slightly darker blue in the scope being looked at, and a lighter blue
  for owned boxes from elsewhere (another build unit, or a node elsewhere in the same build unit)
  shown on a code level. The color isn't one of the system's details and isn't saved. While a plan
  is open, a box the plan changes is drawn green (new), red (removed) or yellow (modified, renamed
  or moved) instead, darker in scope and lighter outside it. The open system's box is modified
  whenever the plan changes anything inside it.

**Watch out:** the domain says "System" but the code says `SoftwareSystem`, only to avoid a clash
with .NET's `System` namespace; they're the same thing. Don't confuse the open system with an
[External System](external-system.md): an external system is the open system's own description of
another system it talks to, with nothing below it. The product notes call these abstract systems.

**In code:**

- **Domain** — `SoftwareSystem` (`src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`), with its
  ID rules in `ItemId` (`src/Core/VizArchitect.Core/Systems/ItemId.cs`) and name rules in
  `ItemName` (`src/Core/VizArchitect.Core/Systems/ItemName.cs`). Started and opened by
  `SystemSessions` (`src/Core/VizArchitect.Core/Editing/SystemSessions.cs`); the system open in
  the app, with its unsaved work, is `OpenSystem`
  (`src/Core/VizArchitect.Core/Editing/OpenSystem.cs`). Changes to it are `CreateSystemChange`
  and `EditSystemDetailsChange` (`src/Core/VizArchitect.Core/Editing/Changes/`).
- **Data** — the system folder's [System File](../storage/system-file.md), `<system-id>.vas`, shaped by `SystemFileDocument`
  (`src/Core/VizArchitect.Core/Storage/SystemFileDocument.cs`) and written by
  `JsonSystemFolderStore` (`src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`).
- **UI** — created in the "New system" dialog (`NewSystemDialogViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/NewSystemDialogViewModel.cs`) from File → New
  system, edited in the "Edit system" dialog (`SystemDetailsDialogViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemDetailsDialogViewModel.cs`), and shown as
  the map's System level (`SystemMapViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs`). The window title shows
  the system's name, with a `*` in front while there's unsaved work (`MainWindowViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/MainWindowViewModel.cs`).

**Related:**

- **has many** [Component](component.md) — the boxes on the System level of the map; each belongs to one system
- **has many** [External System](external-system.md) — the systems it interacts with
- **has many** [Source Integration Point](../integration/source-integration-point.md) — system
  dependency, automatically
- **has many** [Target Integration Point](../integration/target-integration-point.md) — system
  dependency target, automatically
- **is the source of** [Integration](../integration/integration.md) — the systems it calls out to
- **is the target of** [Integration](../integration/integration.md) — the systems that call out to
  it
- **has one** [Actual State](actual-state.md) — what the system looks like now: its components and when its code was
  last read (on this machine, when set to This machine only)
- **has one** [Code Artifacts Storage](../storage/code-artifacts-storage.md) — where its code artifacts are
  saved
- **has one per machine** [Code Artifacts Folder](../storage/code-artifacts-folder.md) — while set to This
  machine only
- **is kept in** [System Folder](../storage/system-folder.md) — one system per folder
- **is described by** [System File](../storage/system-file.md) — named after its ID
- **has one** [Code Location](../storage/code-location.md) — optional; where the system's code is
- **has many** [Plan](../planning/plan.md) — planned changes, kept as a difference from the actual
  state: those in its plans folder, and its recent plans on each machine
- **has** [Recent Plans](../planning/recent-plans.md) — per machine
- **is changed by** [Plan Change](../planning/plan-change.md) — its details
- **is shown in** [Map Window](../workspace/map-window.md) — every window of the desktop app, while open
- **is shown in** [Map Tab](../workspace/map-tab.md) — one node of it, or the world view, per tab
- **has many** [Region](region.md) — the parts of its architecture

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 032](../../../specs/032-machine-only-generated-code/request.md), [Request 012](../../../specs/012-plans-on-the-map/request.md), [Request 017](../../../specs/017-plans-outside-system-folder/request.md), [Request 001](../../../specs/001-initialize-system-components/request.md),
[Request 006](../../../specs/006-world-view-external-systems/request.md),
[Request 007](../../../specs/007-build-unit-code-map/request.md),
[Request 013](../../../specs/013-system-file-extension/request.md),
[Product discovery](../../product/discovery/general.md), `src/Core/VizArchitect.Core/Systems/`,
`src/Core/VizArchitect.Core/Editing/`, `src/Core/VizArchitect.Core/Storage/`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/`, `src/Apps/VizArchitect.App.Desktop/Views/`
