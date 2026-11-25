# System architecture: Api boundary between the desktop app and Core

Still one deployed service, `VizArchitect.App.Desktop`, in one process. What changes is how its code
is split into modules: two new modules, `VizArchitect.Core.Api` and `VizArchitect.Domain.Common`, and
a dependency injection container that holds only Core. No behavior changes (request), and nothing
new is read or written on disk.

```mermaid
flowchart LR
  User((Architect))

  subgraph Proc["Desktop process"]
    App["VizArchitect.App.Desktop [CHANGED]<br/>view models call Core.Api only"]
    Api["VizArchitect.Core.Api [NEW]<br/>ISystemSessions, IOpenSystem, DTOs"]
    Core["VizArchitect.Core [CHANGED]<br/>Api/ adapters + AddVizArchitectCore"]
    Common["VizArchitect.Domain.Common [NEW]<br/>ItemId, CodePath, CodeLocationSource,<br/>DomainRuleException, SystemFolderException"]
    DI["Microsoft.Extensions.DependencyInjection [NEW]<br/>(external)"]
  end

  subgraph Disk["This machine's disk"]
    Folder[("System folder<br/>unchanged")]
    Settings[("Machine settings<br/>unchanged")]
  end

  User --> App
  App -->|"calls"| Api
  App -->|"startup only: AddVizArchitectCore"| Core
  App --> Common
  App --> DI
  Core -.->|"implements"| Api
  Core --> Common
  Api --> Common
  Core --> Folder
  Core --> Settings
```

Module references (arrows point at what's referenced):

```text
VizArchitect.Domain.Common   ← nothing
VizArchitect.Core.Api        → Domain.Common
VizArchitect.Core            → Core.Api, Domain.Common, M.E.DependencyInjection.Abstractions
VizArchitect.App.Desktop     → Core.Api, Domain.Common, Core (for AddVizArchitectCore only), M.E.DependencyInjection
App test projects            → App, Core.Api, Domain.Common   (no Core, no Core test projects)
Core test projects           → Core (and through it Core.Api and Domain.Common)
```

Nuances:

- **The Api is a method per action** (D1). `ISystemSessions` starts, opens and checks folders;
  `IOpenSystem` has one method per user action, a `Current` snapshot (`SystemDto` with its
  components and their build units), the facts the code location dialog needs (`CodeLocationsDto`,
  including why sharing isn't possible yet), and a `Changed` event whose args carry only an
  `ItemIdChange` (which item's ID changed, from what to what) so screens keep a box's spot.
- **Core implements it with adapters** (D2) in a new `Api/` folder: `SystemSessionsApi`,
  `OpenSystemApi` and `SystemMapper`. They build Core's change classes and call `OpenSystem.Apply`,
  so every edit still goes through `Apply` and every rule is still checked in `SoftwareSystem`.
- **Only Core is in the container.** `App.CreateMainWindow` builds a `ServiceCollection`, calls
  `AddVizArchitectCore(options => options.CodeLocationSettingsFilePath = ...)`, builds the provider,
  and asks it for `ISystemSessions`. The dialog service, view models and windows are still made with
  `new` (request, OQ3).
- **The boundary is a convention** (request, OQ5): Core's types stay public, the app references
  Core for `AddVizArchitectCore` only, and the desktop conventions doc says so for review.
- **Moved types keep their behavior and messages.** `ItemId`, `CodePath`, `CodeLocationSource`,
  `DomainRuleException` and `SystemFolderException` move to Domain.Common (namespace
  `VizArchitect.Domain.Common`); Core and its tests change only their `using`s. Their unit tests
  stay in `VizArchitect.Core.Tests` (no new test project).
- **The app's tests use behaving fakes** (D3) of the two Api interfaces, in
  `VizArchitect.App.Desktop.Tests/Fakes/`. Save and open UI tests check what the fake recorded;
  real file reading and writing stays covered by Core's integration tests.
- **Error handling doesn't change.** Commands still catch `DomainRuleException` and
  `SystemFolderException` (now from Domain.Common) plus `IOException` / `UnauthorizedAccessException`.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | What shape does the Core.Api contract take? | [api-shape](decisions/api-shape/question.md) | Decided: A method per action |
| D2 | How does Core implement the Core.Api interfaces? | [core-implementation](decisions/core-implementation/question.md) | Decided: Adapters in Core |
| D3 | What do the app's tests use in place of Core? | [app-test-doubles](decisions/app-test-doubles/question.md) | Decided: Behaving in-memory fakes |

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
- C1: request breakdown 9 (status bar) and 10 (where things are kept) are covered in
  [map-keeps-up](vizarchitect-app-desktop/flows/map-keeps-up.md) and
  [save-and-leave](vizarchitect-app-desktop/flows/save-and-leave.md) /
  [code-location](vizarchitect-app-desktop/flows/code-location.md); 3.1 and 3.2 in save-and-leave;
  7.1 in [build-units](vizarchitect-app-desktop/flows/build-units.md). The refactor goal's startup
  wiring has its own [startup](vizarchitect-app-desktop/flows/startup.md) flow.
- C2: System, Component, Build Unit, Code Location (`CodeLocationsDto`, `CodeLocationSource`) and
  System Folder (`FolderCheckDto`, `SystemFolderException`) are in the class diagram. Actual State
  isn't touched by any action differently than before.
- C3: no HTTP endpoints; the C# contract of `ISystemSessions` and `IOpenSystem` is in the class
  diagram and D1's write-up, and every method appears in a flow.
- C5: the desktop conventions say "no dependency injection container" and "hand-wired composition
  root"; the request asks for `AddVizArchitectCore`, so the container is the user's call, not a
  decision. It's limited to Core (OQ3) and the conventions doc change is in the doc changes. The
  two new projects are created at the user's direction (service architecture "hard rules"). The
  code location dialog used Core's `OpenSystem.SaveBeforeSharingReason` constant; it now reads
  `CodeLocationsDto.CannotShareReason`, so no Core type is needed.
- C4: two new modules get module docs; `services.md`, the modules index, the desktop component docs,
  the Core module doc and the unit test suite's "When to use" change.
- No ER diagram: nothing touches a database.
