# External System

An external system is a system the open [System](system.md) doesn't own but interacts with, such as
an outside service (a payment provider) or a system another team in the same company owns (another
team's shipping system). The open system's team adds each one by hand in the world view, the top
level of the map, giving it an ID, a name and, if they like, a description. It's the open system's
own description of that other system: it's kept with the open system, in its
[System Folder](../storage/system-folder.md), as part of its [Actual State](actual-state.md), and
nothing links it to the other team's folder. It's shown as a gray box next to the open system's
light-blue box, can be linked to and from other systems with "calls out to"
[Integrations](../integration/integration.md), and has nothing below it, so it can't be opened.

**Also known as:** "3rd party system" in request 006; "abstract system" in the product notes (Q29).

**Rules:**
- An external system needs an ID and a name. Its description is optional.
- The ID follows the same format as a component's: only lowercase letters, digits and hyphens,
  starting with a letter. It can be changed later.
- No two external systems can have the same ID, or the same name ignoring capital letters, and
  none can have the open system's ID or name. The name can't be blank.
- Adding or editing an external system that breaks one of these rules is refused, and the user is
  told why.
- An external system belongs to exactly one open system. When the open system's ID changes, its
  external systems follow.
- It has the "system dependency" and "system dependency target" points automatically, and they
  can't be removed.
- It can be linked with "calls out to" to the open system or to another external system, either
  way, but not to itself.
- Removing an external system asks first, listing its links by pattern, and removes its links, both
  ways. Changing its ID or name keeps its links.
- It has no level below it, for now: double-clicking its box does nothing, and its menu has no
  Open.
- A change to an external system is unsaved work until the next File → Save in the desktop app; the command-line app saves it straight away.
- A plan can add, change, rename or remove one. While the plan is open, one the plan changes keeps
  its gray fill and takes a green, yellow or red border.
- It can be placed in a region, outside or in a plan. It stays gray.

**Watch out:** an external system isn't another system folder. Even when it stands for a system
another team maps in VizArchitect, it's only the open system's own description of it, and system
folders never refer to each other. Don't confuse it with the open [System](system.md), which is the
one the user owns and can drill into.

**In code:**

- **Domain** — `ExternalSystem` (`src/Core/VizArchitect.Core/Systems/ExternalSystem.cs`), held in
  `SoftwareSystem.ExternalSystems` with its rules checked by `AddExternalSystem`,
  `EditExternalSystem` and `RemoveExternalSystem`
  (`src/Core/VizArchitect.Core/Systems/SoftwareSystem.ExternalSystems.cs`), its ID format in
  `ItemId` (`src/Core/VizArchitect.Domain.Common/ItemId.cs`) and name rules in `ItemName`
  (`src/Core/VizArchitect.Core/Systems/ItemName.cs`). Its item kind is `ItemKind.ExternalSystem`
  (`src/Core/VizArchitect.Domain.Common/ItemKind.cs`). Changes to it are
  `AddExternalSystemChange`, `EditExternalSystemChange` and `RemoveExternalSystemChange`
  (`src/Core/VizArchitect.Core/Editing/Changes/`).
- **Data** — one `external-systems/<id>.json` file per external system in the system folder,
  recording the open system's ID and the links that start at it, shaped by
  `ExternalSystemFileDocument` (`src/Core/VizArchitect.Core/Storage/ExternalSystemFileDocument.cs`)
  and written by `JsonSystemFolderStore`
  (`src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`).
- **UI** — a gray box in the world view (`WorldLevelViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/WorldLevelViewModel.cs`). Added from the world
  view's right-click menu on empty space ("Add external system") or by finishing a link on empty
  space, and edited from its box's right-click menu (Edit, Rename, Remove), in the "Add external
  system" and "Edit external system" dialogs (`ExternalSystemDialogViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/ExternalSystemDialogViewModel.cs`) and the "Rename
  external system" dialog (`RenameExternalSystemDialogViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/RenameExternalSystemDialogViewModel.cs`), with
  wording in `MapText` and `DialogText` (`src/Apps/VizArchitect.App.Desktop/Text/`).
- **API** — `ExternalSystemDto`, `SystemDto.ExternalSystems`, `IOpenSystem.AddExternalSystem`,
  `EditExternalSystem`, `RemoveExternalSystem` (`src/Core/VizArchitect.Core.Api/`).

**Related:**

- **belongs to** [System](system.md) — the open system that describes it
- **is part of** [Actual State](actual-state.md) — when added outside a plan
- **is kept in** [System Folder](../storage/system-folder.md) — with the open system, never in a
  folder of its own
- **has many** [Source Integration Point](../integration/source-integration-point.md) — system
  dependency, automatically
- **has many** [Target Integration Point](../integration/target-integration-point.md) — system
  dependency target, automatically
- **is the source of** [Integration](../integration/integration.md) — the systems it calls out to
- **is the target of** [Integration](../integration/integration.md) — the systems that call out to
  it
- **is part of** [Plan](../planning/plan.md) — when added in a plan
- **is changed by** [Plan Change](../planning/plan-change.md)
- **can be placed in** [Region](region.md) — at most one

**Sources:** [Request 033](../../../specs/033-architectural-shape-regions/request.md), [Request 012](../../../specs/012-plans-on-the-map/request.md), [Request 006](../../../specs/006-world-view-external-systems/request.md),
`src/Core/VizArchitect.Core/Systems/ExternalSystem.cs`,
`src/Core/VizArchitect.Core/Systems/SoftwareSystem.ExternalSystems.cs`,
`src/Core/VizArchitect.Core/Systems/Integrations/IntegrationCatalog.cs`,
`src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs`,
`src/Core/VizArchitect.Core/Storage/ExternalSystemFileDocument.cs`,
`src/Core/VizArchitect.Core.Api/`, `src/Apps/VizArchitect.App.Desktop/ViewModels/WorldLevelViewModel.cs`,
`src/Apps/VizArchitect.App.Desktop/Text/`
