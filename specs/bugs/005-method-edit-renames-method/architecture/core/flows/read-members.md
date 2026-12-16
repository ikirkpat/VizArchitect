# Flow: Read a build unit's members with their parameters (request 1.1, 1.2; D1)

```mermaid
flowchart LR
  subgraph Apps[Desktop / CLI unchanged]
    G[Generate / Refresh]
  end
  subgraph Net[CodePort.Net]
    SR[SymbolReader.MemberNode CHANGED]
    MD[MemberDetails.Of NEW: parameters lines, returnType]
  end
  subgraph Port[CodePort]
    NI[CodeNodeInfo + Details CHANGED]
  end
  subgraph Core[Core Generating / Storage]
    RM[ReadMapping: CodeNode with Details CHANGED]
    GC[GenerateCodeChange unchanged]
    CF[CodeFiles: node details, left out when empty CHANGED]
  end
  subgraph Store[(code/<component>.<build-unit>.json)]
    J[node: ..., details]
  end

  G --> SR --> MD
  SR --> NI --> RM --> GC --> CF --> J
```

- Loading: `CodeFiles.FromDocument` gives each node its saved details (none for files written
  before the fix).
- Package members get their details too, since `TargetResolver` builds them through the same
  `SymbolReader.MemberNode`, and they're saved in the external package files through the same
  `CodeNodeFileDocument`. Nothing reads them there yet; packages have no planning help.
