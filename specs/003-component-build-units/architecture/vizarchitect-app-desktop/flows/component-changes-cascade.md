# Flow: A component's build units follow it (request breakdown 7)

```mermaid
flowchart TB
  U((Architect)) -->|System level: Remove component| RM
  U -->|System level: Edit / Rename with new ID| ED

  subgraph VM["View models"]
    RM[SystemLevelViewModel.RemoveComponent<br/>→ Confirm: anything it owns goes too]
    ED[SystemLevelViewModel.EditComponent / RenameComponent]
    CA[SystemMapViewModel on Changed:<br/>remove → drop cached level<br/>new ID → re-key cache,<br/>ComponentLevelViewModel.FollowIdChange]
  end

  subgraph Core
    ORC[RemoveComponentChange.ApplyTo:<br/>FilesToDelete += its build units' files]
    OEC[EditComponentChange.ApplyTo:<br/>new ID → write build-units/newId.*,<br/>delete build-units/oldId.*]
    SS[SoftwareSystem: component replaced<br/>or removed with its BuildUnits list]
  end

  RM -->|confirmed| ORC --> SS
  ED --> OEC --> SS
  SS -->|Changed| CA
```

A system ID change doesn't touch build unit files: they record their component, not the system.
