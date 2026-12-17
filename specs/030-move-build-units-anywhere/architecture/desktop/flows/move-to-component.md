# Flow: Move to Component… and Ctrl+M (request 6, 6.1, 6.2, 7, 7.1, 7.2, 8)

```mermaid
flowchart LR
  User([Architect]) -->|right-click → Move to Component…| Menu[box menu / selection menu]
  User -->|Ctrl+M| Key[SystemMapView KeyBinding]
  subgraph VM[ViewModels]
    Menu --> Cmd[MapLevelViewModel.MoveToComponentCommand]
    Key --> Cmd
    Cmd --> Can{SelectedBuildUnits not null, CanEdit, no linking?}
    Can -- no --> Gray([grayed out])
    Can -- yes --> Open[IDialogService.ShowDialog MoveToComponentDialogViewModel buildUnits]
    Open --> Type[SearchText changes]
    Type --> Find
    Find --> Rows[Results, first selected]
    Rows -->|Enter / double-click / OK| Accept[Confirm → Accept]
    Accept --> Move
    Accept -- DomainRuleException --> Err[ErrorMessage under the list; dialog stays open]
  end
  subgraph Core[Core.Api]
    Find[IOpenSystem.Find Kinds=Component, entire system]
    Move[Activity: IOpenSystem.MoveBuildUnits buildUnits, picked ItemId]
  end
  Move --> Changed[Changed → levels reload, toast]
```

`SelectedBuildUnits` takes every shown selected box (`BuildUnitOf`), ignoring selected lines. If
any shown selected box isn't a build unit, it's null and the item is grayed out (or left out of the
selection menu, as for any action that doesn't apply to all).
