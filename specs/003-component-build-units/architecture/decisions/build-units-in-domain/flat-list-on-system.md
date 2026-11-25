# Option: One list on the system

## Changes

| Layer | Files | Change |
|---|---|---|
| Domain | `Systems/BuildUnit.cs` | [NEW] immutable: `Id`, `Name`, `Description`, `CodePath?`, `ComponentId` |
| Domain | `Systems/CodePath.cs` | [NEW] record; `Parse(relative)` |
| Domain | `Systems/SoftwareSystem.cs` | [CHANGED] `BuildUnits` list; `BuildUnitsOf(componentId)`; `AddBuildUnit`, `EditBuildUnit`, `RemoveBuildUnit`; `RemoveComponent` also removes its build units; `EditComponent` rewrites its build units' `ComponentId` on an ID change; `Restore` takes the build unit list |
| Domain | `Systems/Component.cs` | unchanged |

## API contract change

None (the app has no API).

## Trade-offs

- ✅ `Component` doesn't change.
- ✅ Closer to the later module model, where one build unit can belong to several components.
- ⚠️ Removing a component and changing its ID need extra cascade code, which is easy to miss in a
  later change.
- ⚠️ The uniqueness check filters the whole list by component each time.
- ⚠️ Doesn't read like the domain's "a component has many build units".

## Class diagram

```mermaid
classDiagram
  class SoftwareSystem {
    Components
    BuildUnits [NEW]
    BuildUnitsOf(componentId) [NEW]
    AddBuildUnit / EditBuildUnit / RemoveBuildUnit [NEW]
    RemoveComponent() [CHANGED] cascades
    EditComponent() [CHANGED] re-points build units
  }
  class Component {
    Id, Name, Description, SystemId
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
  }
  SoftwareSystem "1" --> "*" Component
  SoftwareSystem "1" --> "*" BuildUnit
  BuildUnit ..> Component : ComponentId
  BuildUnit --> CodePath
```

## Flow: remove a component (Core part)

```mermaid
flowchart TB
  A[RemoveComponentChange.ApplyTo] --> S[SoftwareSystem.RemoveComponent]
  subgraph Domain
    S --> C[remove component]
    C --> B[remove every build unit<br/>with that ComponentId]
  end
```
