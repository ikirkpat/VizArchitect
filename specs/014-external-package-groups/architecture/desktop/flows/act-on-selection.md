# Flow: move, remove, highlight and center on several items (request 1.8)

```mermaid
flowchart LR
  User([Architect]) --> K
  subgraph ViewModels
    K{action}
    K -- Delete / Backspace / Remove --> R[Level.RemoveSelected]
    R --> One{one shown item?}
    One -- yes --> Ask[today's per-kind remove, asks first]
    One -- no --> Refs[RemoveRefOf each shown item; group = its ungroup]
    K -- Center on selection --> Cn[ViewRequested CenterOnSelection]
  end
  subgraph Map
    Cn --> U[Viewport.CenterOn union of shown selected boxes]
    HL[LineLookOf: Connected if IsConnectedToSelection]
  end
  subgraph Core[Core.Api]
    Refs --> RI[IOpenSystem.RemoveItems]
    Ask --> RK[IOpenSystem.Remove... per kind]
  end
  RI --> Ch[Changed once] --> Re[Level reloads]
  RI -. some refused .-> Err[ShowError listing them]
```

Moving several boxes is in [drag-membership](drag-membership.md).
