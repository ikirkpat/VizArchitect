# Architecture doc changes

## New modules

Run once each module has code:

- `/mich-docs-init-module-architecture "VizArchitect.Core.Api" src/Core/VizArchitect.Core.Api`
- `/mich-docs-init-module-architecture "VizArchitect.Domain.Common" src/Core/VizArchitect.Domain.Common`

Each adds itself to `modules/README.md` and the Shared Libraries table in `services.md`.

## `services.md`

**Shared Libraries** — beside the two new rows the module skill adds:

| Library | Purpose | Referenced By |
|---|---|---|
| `VizArchitect.Core` | Product logic shared by every front end: systems, components, build units, unsaved changes, system folder and code location storage; implements `VizArchitect.Core.Api` and registers itself with `AddVizArchitectCore` | VizArchitect.App.Desktop (for `AddVizArchitectCore` only), VizArchitect.Core.Tests, VizArchitect.Core.IntegrationTests |

**Dev/CI-Only Tooling** — `VizArchitect.App.Desktop.Tests` purpose: "Unit tests for the desktop
app's view models and box layout, plus the fakes of the Core.Api interfaces; no CI pipeline yet".
`VizArchitect.App.Desktop.UiTests` purpose: "Headless Avalonia UI tests of the desktop app, against
the Core.Api fakes; no CI pipeline yet".

`service-level-diagram.md` and `external-dependencies.md` don't change: still one service, the same
data stores, no network.

## `components/vizarchitect-app-desktop/README.md`

**At a Glance** — replace "View models … call `VizArchitect.Core` for every product rule and every
file read or write" with "… call `VizArchitect.Core.Api` (`ISystemSessions`, `IOpenSystem`) for
every product rule and every file read or write". In the table:

| Layer folder | Holds |
|---|---|
| `Program.cs`, `App.axaml(.cs)` | Startup: makes a `ServiceCollection`, calls `AddVizArchitectCore`, takes `ISystemSessions` from it, and builds the dialog service, the main window's view model and the main window by hand. |
| `VizArchitect.Core.Api` (separate module) | The interfaces and DTOs the app calls: `ISystemSessions`, `IOpenSystem`, `SystemDto` and the rest. |
| `VizArchitect.Domain.Common` (separate module) | The value types and errors shared across the boundary: `ItemId`, `CodePath`, `CodeLocationSource`, `DomainRuleException`, `SystemFolderException`. |
| `VizArchitect.Core` (separate module) | Implements Core.Api. The app references it only to call `AddVizArchitectCore`. |

## `components/vizarchitect-app-desktop/conventions.md`

**Interface Design → Files** — "owned by `VizArchitect.Core`" becomes "owned by `VizArchitect.Core`,
reached through `VizArchitect.Core.Api`".

**Organization → Layers** — replace layer 5 with:

5. **Core.Api** (`VizArchitect.Core.Api`, a separate module) — the interfaces and DTOs the app
   calls. Implemented by `VizArchitect.Core`, which the app never calls directly except
   `AddVizArchitectCore` at startup. `VizArchitect.Domain.Common` holds the value types and errors
   both sides share.

Layer 1 (Startup): "builds every real object the app uses" becomes "makes the dependency injection
container for Core (`AddVizArchitectCore`) and builds every other real object the app uses".

**Thematic Rules** — replace the first and third bullets and the DI bullet with:

- Product logic goes in `VizArchitect.Core`, behind `VizArchitect.Core.Api`. The app uses only
  Core.Api and Domain.Common; its one direct use of Core is `AddVizArchitectCore` in startup. This
  is a convention checked in review: Core's types are public.
- View models change the open system only through `IOpenSystem`'s methods, and read it only through
  its DTOs (`Current`, `CodeLocations`). They never see a Core type.
- Only Core is in the dependency injection container. The app asks it for `ISystemSessions` at
  startup and passes it down through constructors; the app's own services, view models and windows
  are still created with `new`.
- The app's tests follow the same rule: they fake Core.Api (`FakeSystemSessions`, `FakeOpenSystem`)
  and don't reference Core.

**Design Patterns → Startup** — "Hand-wired composition root." becomes:

- **Container for Core, hand-wired app.** `App.CreateMainWindow` calls
  `services.AddVizArchitectCore(options => ...)`, builds the provider, gets `ISystemSessions`, then
  builds the app's own objects with `new`. Add Core collaborators in `AddVizArchitectCore`; add app
  collaborators here with `new`, never with a static instance or a service locator.

**Design Patterns → View models** — "Reload on `Changed`" refers to `IOpenSystem.Changed`, and
"Read the change when a reload needs it" becomes: "`IOpenSystem.Changed` carries an `ItemIdChange`
(null unless an item's ID changed). A view model reads it to keep screen state a plain reload would
lose, such as handing a box's spot to its new ID. It still re-reads everything it shows from
`Current`."

**Design Patterns → View models → Commands catch only the errors the user can act on** — the error
types are `VizArchitect.Domain.Common`'s `SystemFolderException` and `DomainRuleException`.

## `components/vizarchitect-app-desktop/components.md`

**Startup → Composition root** — replace the list with: `App.CreateMainWindow` makes a
`ServiceCollection`, calls `AddVizArchitectCore` with the settings file path
(`<ApplicationData>/VizArchitect/code-locations.json`), builds the provider and takes
`ISystemSessions`; then builds `AvaloniaDialogService`, `MainWindowViewModel` and `MainWindow` with
`new`. Core's store and settings are registered by Core.

**View Models** — every `OpenSystem` becomes `IOpenSystem`, `SystemSessions` becomes
`ISystemSessions`, and reads of `OpenSystem.System` become reads of `IOpenSystem.Current`
(`SystemDto`, `ComponentDto`, `BuildUnitDto`). `ReloadBoxes` / `PreviousKey` notes read
`ItemIdChange` instead of `EditComponentChange` / `EditBuildUnitChange`.
`CodeLocationDialogViewModel` reads `CodeLocationsDto` and refuses sharing with its
`CannotShareReason`.

**VizArchitect.Core** section — rename to "VizArchitect.Core.Api, Domain.Common and Core" and say:
the app calls `ISystemSessions` and `IOpenSystem` (Core.Api); value types and errors come from
Domain.Common; Core implements the interfaces in its `Api/` folder (`SystemSessionsApi`,
`OpenSystemApi`, `SystemMapper`) and registers them with `AddVizArchitectCore`. Keep the existing
short description of Core's Editing, Systems, Storage and Settings folders.

**External packages** — add `Microsoft.Extensions.DependencyInjection` (app) and
`Microsoft.Extensions.DependencyInjection.Abstractions` (Core), versions in
`Directory.Packages.props`.

## `components/vizarchitect-app-desktop/component-diagram.md`

**Static view** — split the `CORE` subgraph:

```text
subgraph API["VizArchitect.Core.Api  (src/Core/VizArchitect.Core.Api)"]
    ApiPorts["ISystemSessions, IOpenSystem\nSystemDto, ComponentDto, BuildUnitDto, ..."]
end
subgraph COMMON["VizArchitect.Domain.Common"]
    Common["ItemId, CodePath, CodeLocationSource,\nDomainRuleException, SystemFolderException"]
end
subgraph CORE["VizArchitect.Core"]
    Adapters["Api/\nSystemSessionsApi, OpenSystemApi,\nSystemMapper, AddVizArchitectCore"]
    Sessions, Domain, Store, Settings   (as today)
end
```

Arrows: `MainVm` and `DialogVms` → `ApiPorts` (labels "CreateNew, Open, Save, edits");
`Composition` → `Adapters` ("AddVizArchitectCore"); `Adapters` -.-> `ApiPorts` ("implements");
`Adapters` → `Sessions`; `ApiPorts`, `Domain` → `Common`. Remove `MainVm`/`DialogVms` → `Sessions`.
Add a caveat: "The app references `VizArchitect.Core` only for `AddVizArchitectCore`; the boundary
is a convention, not enforced by visibility."

**Request flow example** — `DlgVm->>Open: Apply(new AddComponentChange(...))` becomes
`DlgVm->>Api: IOpenSystem.AddComponent(id, name, description)` then
`Api->>Open: OpenSystemApi builds AddComponentChange, OpenSystem.Apply`; `Open-->>MapVm: Changed`
becomes `Api-->>MapVm: IOpenSystem.Changed (IdChange = null)`. Add participant
`Api as OpenSystemApi`. Update "Real files behind each hop" with
`src/Core/VizArchitect.Core.Api/IOpenSystem.cs` and `src/Core/VizArchitect.Core/Api/OpenSystemApi.cs`.

## `modules/VizArchitect.Core.md`

**Intro** — add: "It implements `VizArchitect.Core.Api`, which is what front ends call; front ends
reference Core only for `AddVizArchitectCore`. The value types and errors it shares with front ends
are in `VizArchitect.Domain.Common`."

**Project layout** — add:

- **`Api/`** — the Core.Api implementation and registration: `SystemSessionsApi`, `OpenSystemApi`
  (builds change classes and calls `OpenSystem.Apply`, maps to DTOs, turns `Changed` into the Api's
  event with an `ItemIdChange`), `SystemMapper`, `ServiceCollectionExtensions.AddVizArchitectCore`
  and `VizArchitectCoreOptions`. Depends on everything else in the module; nothing else depends on
  it.

In `Systems/`, `Storage/` and `Settings/`, drop `ItemId`, `CodePath`, `DomainRuleException`,
`SystemFolderException` and `CodeLocationSource` and say they come from `VizArchitect.Domain.Common`.

Replace "Front ends work through `SystemSessions` and `OpenSystem`, and read the system through
`OpenSystem.System`. The app picks the store and settings implementations once…" with "Front ends
work through `VizArchitect.Core.Api`. `AddVizArchitectCore` picks the store and settings
implementations from its options; tests hand fakes to `SystemSessions` and `OpenSystem` directly."

**Ports with one JSON implementation each, wired by hand** — rename to "Ports with one JSON
implementation each, registered by `AddVizArchitectCore`", and replace the code example with:

```csharp
services.AddSingleton<ISystemFolderStore, JsonSystemFolderStore>();
services.AddSingleton<ICodeLocationSettings>(provider => new JsonCodeLocationSettings(options.CodeLocationSettingsFilePath));
services.AddSingleton<SystemSessions>();
services.AddSingleton<ISystemSessions, SystemSessionsApi>();
```

**Testing** — "`VizArchitect.App.Desktop.Tests` references this project to reuse them" is removed:
the app's tests use fakes of Core.Api. Add: "`ItemIdTests` and `CodePathTests` stay here, testing
the types now in `VizArchitect.Domain.Common`; `Api/` adapters get unit tests in `Api/`."

## `modules/README.md`

Update the VizArchitect.Core entry: "… (`src/Core/VizArchitect.Core`), implementing
VizArchitect.Core.Api; used by VizArchitect.App.Desktop only through that Api."

## `test-suites/unit-tests/`

- `description.md` **When to use** — "a single class in `VizArchitect.Core`" becomes "a single class
  in `VizArchitect.Core` or `VizArchitect.Domain.Common` (tested in `VizArchitect.Core.Tests`)".
- `README.md` and `architecture.md` — the desktop project's fakes are `FakeSystemSessions` and
  `FakeOpenSystem` (Core.Api), next to `ScriptedDialogService`; it no longer references Core or
  `VizArchitect.Core.Tests`. Core's fakes are used by Core's tests only.

## `test-suites/headless-ui-tests/architecture.md`

Replace "Core's JSON store — the real store from `VizArchitect.Core`, used with a temporary folder"
and the `TempFolder` bullet with: "**Core.Api fakes** — `FakeSystemSessions` and `FakeOpenSystem`
from `VizArchitect.App.Desktop.Tests`; save and open tests check what the fake recorded. Real file
reading and writing is covered by the integration tests." Remove the project's reference to
`VizArchitect.Core.IntegrationTests` from its description, and update the `TempFolder` example at
line 53 to the fake.
