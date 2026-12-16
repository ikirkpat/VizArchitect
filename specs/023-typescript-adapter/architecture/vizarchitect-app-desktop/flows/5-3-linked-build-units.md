# Flow: 5.3 Match a linked project to a build unit (Core side, D7)

How the reader finds linked projects is part of the reading rules (D5, deferred). This is what
Core does with them, decided by D7.

```mermaid
flowchart LR
  subgraph Adapter
    R[TypeScriptCodeAdapter.Read] -->|ProjectReferences: each linked project's folder| G
    PO[ICodeAdapter.ProjectOf NEW]
  end
  subgraph Core
    G[GenerationRun.Mapped] --> O[OwnerOfProject]
    O -->|outside code location| Pkg[external package]
    O --> E[ExistingOrPlanned CHANGED]
    E -->|ProjectOf of reported path| PO
    E -->|ProjectOf of each build unit's code path, by its own adapter| PO
    E -->|equal| Use[reuse build unit, chain it if never generated]
    E -->|none| Pl{planned this run, same ProjectOf?}
    Pl -->|yes| Use
    Pl -->|no| New[Plan: new build unit named after the folder]
  end
  subgraph Store
    Use --> S[(system folder)]
    New --> S
  end
```

- `TypeScriptCodeAdapter.ProjectOf`: for a folder, the folder; for a `package.json` or
  `tsconfig*.json`, the folder holding it.
- `CSharpCodeAdapter.ProjectOf`: the path unchanged, so C# matches exactly as before.
- A build unit without an adapter, or with an unknown one, compares its code path unchanged.
