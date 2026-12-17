# Flow: Remove a build unit, own or visiting (request 9, 10, 10.1)

```mermaid
flowchart LR
  User([Architect]) -->|right-click → Remove, or Delete| Cmd
  subgraph VM[ViewModels: ComponentLevelViewModel]
    Cmd{several selected?}
    Cmd -- one --> One[RemoveBuildUnit CHANGED]
    One --> Which[BuildUnitOf box: own or visiting → BuildUnitRef]
    Which --> Ask[IDialogService.Confirm: name + links by pattern]
    Ask -- yes --> Write1[Activity: IOpenSystem.RemoveBuildUnit ref.ComponentId, ref.Id]
    Cmd -- several --> Refs[RemoveRefOf box CHANGED: visiting → PlanItemRef.ForBuildUnit its component]
    Refs --> Write2[Activity: IOpenSystem.RemoveItems]
  end
  Write1 --> Changed[Changed → reload, toast]
  Write2 --> Changed
```

`CanRemoveSelected` now asks `BuildUnitOf` instead of "own build unit only". The remove question
counts the build unit's links in its own component. Edit, Rename, Edit Code and Generate Code still
act only on the component's own build units.
