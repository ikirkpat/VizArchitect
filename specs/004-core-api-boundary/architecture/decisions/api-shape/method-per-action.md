# Option: A method per action

## Changes

| Layer | Files | Change |
|---|---|---|
| Core.Api | `ISystemSessions.cs` | [NEW] `CheckFolder(path)` → `FolderCheckDto`; `CreateNew(idText, name, description)` → `IOpenSystem`; `Open(path)` → `Task<IOpenSystem>` |
| Core.Api | `IOpenSystem.cs` | [NEW] reads: `Current` (`SystemDto`), `FolderPath`, `HasUnsavedChanges`, `CodeLocation`, `CodeLocations` (`CodeLocationsDto`), `CodePathFor(text)`; writes: `EditSystemDetails`, `AddComponent`, `EditComponent`, `RemoveComponent`, `AddBuildUnit`, `EditBuildUnit`, `RemoveBuildUnit`, `Save(folder?)`, `SetMachineCodeLocation`, `SetSharedCodeLocation`, `PickCodeLocationSource`; `Changed` event |
| Core.Api | `Dtos/*.cs` | [NEW] `SystemDto`, `ComponentDto`, `BuildUnitDto`, `CodeLocationsDto`, `FolderCheckDto`, `ItemIdChange`, `ItemKind`, `OpenSystemChangedEventArgs` |
| Core | Api implementation | implements both interfaces (D2 decides how) |
| App | view models | call `IOpenSystem` methods; read `Current`; read `OpenSystemChangedEventArgs.IdChange` for `PreviousKey` |

## API contract change

None (the app has no HTTP API). The C# contract:

```text
ISystemSessions
  CheckFolder(folderPath: string) -> FolderCheckDto
  CreateNew(idText: string, name: string, description: string?) -> IOpenSystem     throws DomainRuleException
  Open(folderPath: string) -> Task<IOpenSystem>                                    throws SystemFolderException, IOException
IOpenSystem
  Current: SystemDto ; FolderPath: string? ; HasUnsavedChanges: bool
  CodeLocation: string? ; CodeLocations: CodeLocationsDto
  CodePathFor(text: string) -> CodePath                                            throws DomainRuleException
  EditSystemDetails(id: ItemId, name: string, description: string?)                throws DomainRuleException
  AddComponent(id, name, description) ; EditComponent(currentId, id, name, description) ; RemoveComponent(id)
  AddBuildUnit(componentId, id, name, description, codePath?) ; EditBuildUnit(componentId, currentId, id, name, description, codePath?) ; RemoveBuildUnit(componentId, id)
  Save(folderPath: string?) -> Task                                                throws IOException, UnauthorizedAccessException
  SetMachineCodeLocation(path) -> Task ; SetSharedCodeLocation(path) -> Task ; PickCodeLocationSource(CodeLocationSource) -> Task
  event Changed: OpenSystemChangedEventArgs { IdChange: ItemIdChange? }
```

## Trade-offs

- ✅ One typed call per action; easy to find and to fake.
- ✅ Core's change classes and `Apply` stay internal to Core's design.
- ✅ The change event carries only what screens use (an ID change), not Core's change objects.
- ⚠️ A new action means a new interface method (and a fake method in the app's tests).

## Class diagram

```mermaid
classDiagram
  class ISystemSessions {
    <<interface>>
    CheckFolder(path) FolderCheckDto
    CreateNew(idText, name, description) IOpenSystem
    Open(path) IOpenSystem
  }
  class IOpenSystem {
    <<interface>>
    Current: SystemDto
    FolderPath, HasUnsavedChanges, CodeLocation
    CodeLocations: CodeLocationsDto
    CodePathFor(text) CodePath
    EditSystemDetails / Add/Edit/RemoveComponent
    Add/Edit/RemoveBuildUnit
    Save / SetMachine/SharedCodeLocation / PickCodeLocationSource
    Changed: OpenSystemChangedEventArgs
  }
  class SystemDto {
    Id, Name, Description
    SharedCodeLocation, LastRefreshedAt
    Components: ComponentDto[]
  }
  class ComponentDto {
    Id, Name, Description
    BuildUnits: BuildUnitDto[]
  }
  class BuildUnitDto {
    Id, Name, Description, CodePath?, ComponentId
  }
  class ItemIdChange {
    Kind, ComponentId?, PreviousId, Id
  }
  ISystemSessions --> IOpenSystem
  IOpenSystem --> SystemDto
  SystemDto --> ComponentDto
  ComponentDto --> BuildUnitDto
  IOpenSystem --> ItemIdChange : Changed
```

## Flow: rename a build unit

```mermaid
flowchart TB
  U((Architect)) --> R
  subgraph App
    R[RenameBuildUnitDialogViewModel.Accept]
    L[ComponentLevelViewModel.Reload:<br/>IdChange → PreviousKey]
  end
  subgraph Api["Core.Api"]
    I[IOpenSystem.EditBuildUnit]
    E[Changed: IdChange BuildUnit api→web-api]
  end
  subgraph Core
    C[builds EditBuildUnitChange,<br/>OpenSystem.Apply]
  end
  R --> I --> C --> E --> L
```
