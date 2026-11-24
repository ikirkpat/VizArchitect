# System

A system is a user-defined system: the top level of the map, made up of components, that a team
sets up by hand so it can plan changes against it. Any developer on the team creates one in the
desktop app with **File → New system**, giving it an ID, a name and, if they like, a description.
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
  components move with it.
- Each system has its own system folder, and a system folder holds one system.
- A new system is unsaved work until its first save; nothing is written to disk before then.
- Only one system can be open in the app at a time.
- A system uses at most one code location at a time in v1, and it doesn't need one: a system can
  be created, opened and viewed without its code.
- Opening a system doesn't read its code, so opening stays fast.

**Watch out:** the domain says "System" but the code says `SoftwareSystem`, only to avoid a clash
with .NET's `System` namespace; they're the same thing. Don't confuse a system with the **abstract
systems** the product notes describe (other systems the open system talks to, shown inside its
folder without any detail); those aren't in the product yet.

**In code:**

- **Domain** — `SoftwareSystem` (`src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`), with its
  ID rules in `ItemId` (`src/Core/VizArchitect.Core/Systems/ItemId.cs`) and name rules in
  `ItemName` (`src/Core/VizArchitect.Core/Systems/ItemName.cs`). Started and opened by
  `SystemSessions` (`src/Core/VizArchitect.Core/Editing/SystemSessions.cs`); the system open in
  the app, with its unsaved work, is `OpenSystem`
  (`src/Core/VizArchitect.Core/Editing/OpenSystem.cs`). Changes to it are `CreateSystemChange`
  and `EditSystemDetailsChange` (`src/Core/VizArchitect.Core/Editing/Changes/`).
- **Data** — the system folder's root index file, `system.json`, shaped by `SystemFileDocument`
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
- **has one** [Actual State](actual-state.md) — what the system looks like now: its components and when its code was
  last read
- **is kept in** [System Folder](../storage/system-folder.md) — one system per folder
- **has one** [Code Location](../storage/code-location.md) — optional; where the system's code is
- **has many** Plan — planned changes, kept as a difference from the actual state; added by a
  later request

**Sources:** [Request 001](../../../specs/001-initialize-system-components/request.md),
[Product discovery](../../product/discovery.md), `src/Core/VizArchitect.Core/Systems/`,
`src/Core/VizArchitect.Core/Editing/`, `src/Core/VizArchitect.Core/Storage/`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/`, `src/Apps/VizArchitect.App.Desktop/Views/`
