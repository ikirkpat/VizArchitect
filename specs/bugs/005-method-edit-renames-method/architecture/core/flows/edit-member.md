# Flow: Change a member from the code under a plan (request 1, 1.1–1.5)

```mermaid
flowchart LR
  subgraph Apps[Desktop panel / CLI code edit unchanged]
    S[select the member's box]
    F[fields: name, kind, description, details from the box]
    U[planner changes some fields; Apply / code edit]
  end
  subgraph Api[Core ApiAdapters]
    MAP[CodeMapFor: CodeMapBuilder + CodeMapMapper put Description, Details on the box CHANGED]
    E[OpenSystemApi.EditCodeNode CHANGED]
    C{name, kind label or a detail differs from the member?}
    K[keep the member's name and key]
    N[NameFor; KeyFor when name, label or details differ]
    FD[CodeNodeFields]
  end
  subgraph Planning[Core Planning unchanged]
    P[PlanEditor.FoldEdit: keep fields that differ from the actual member]
  end
  subgraph Store[(plan file)]
    PF[member's Changed entry: only what differs]
  end

  S --> MAP --> F --> U --> E --> C
  C -- no --> K --> FD
  C -- yes --> N --> FD
  FD --> P --> PF
```

- Description-only edit: nothing differs → name and key kept → the entry holds only `description`;
  no signature field, so no caller is marked (1.2, 1.3, request 2).
- Changing parameters: the details differ → name and key rebuilt from the full parameter list the
  box supplied and the planner changed (1.1, 1.4).
- Typing the code's parameters back: name, ID and `parameters` equal the actual member's → `FoldEdit`
  drops them; with nothing left, the entry goes (bug 006).
- A member read before the fix has no details until its build unit is refreshed (1.5, D2): a
  description-only edit still keeps its name; nothing else is checked.
