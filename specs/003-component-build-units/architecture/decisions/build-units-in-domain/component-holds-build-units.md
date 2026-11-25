# Option: Component holds its build units

## Changes

| Layer | Files | Change |
|---|---|---|
| Domain | `Systems/BuildUnit.cs` | [NEW] immutable: `Id`, `Name`, `Description`, `CodePath?`, `ComponentId` |
| Domain | `Systems/CodePath.cs` | [NEW] record; `Parse(relative)`: not rooted, no `..` leaving the code location, `/` separators |
| Domain | `Systems/Component.cs` | [CHANGED] `BuildUnits` (read-only list), set in the constructor; `WithBuildUnits(list)`, `WithIdentity(id, name, description, systemId)` return a copy |
| Domain | `Systems/SoftwareSystem.cs` | [CHANGED] `AddBuildUnit`, `EditBuildUnit`, `RemoveBuildUnit` (each takes the component ID); `EditComponent` and `MoveComponentsTo` keep each component's build units; `Restore` adds build units after their component |

## API contract change

None (the app has no API).

## Trade-offs

- ✅ Matches the domain: a component has many build units.
- ✅ Removing a component drops its build units; an ID change keeps them, with their
  `ComponentId` following. No extra cascade code.
- ✅ The uniqueness check looks at one component's list.
- ⚠️ Every build unit change replaces the whole component object.
- ⚠️ Modules (a build unit shared by several components, later) will need a rethink.

## Class diagram

```mermaid
classDiagram
  class SoftwareSystem {
    Components
    AddBuildUnit(componentId, id, name, description, codePath) [NEW]
    EditBuildUnit(componentId, currentId, id, name, description, codePath) [NEW]
    RemoveBuildUnit(componentId, id) [NEW]
    EditComponent() [CHANGED] keeps build units
    Restore(..., components with build units) [CHANGED]
  }
  class Component {
    Id, Name, Description, SystemId
    BuildUnits [NEW]
  }
  class BuildUnit {
    [NEW]
    Id, Name, Description
    CodePath?
    ComponentId
  }
  class CodePath {
    [NEW]
    Value
    Parse(relative)
  }
  SoftwareSystem "1" --> "*" Component
  Component "1" --> "*" BuildUnit
  BuildUnit --> CodePath
```

## Flow: add a build unit (Core part)

```mermaid
flowchart TB
  A[AddBuildUnitChange.ApplyTo] --> S[SoftwareSystem.AddBuildUnit]
  subgraph Domain
    S --> F[find component]
    F --> R{ID / name unique<br/>in this component?}
    R -->|no| X[DomainRuleException]
    R -->|yes| W[replace component<br/>with new build unit list]
  end
```
