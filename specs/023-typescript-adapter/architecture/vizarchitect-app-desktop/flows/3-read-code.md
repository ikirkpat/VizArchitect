# Flow: 2.3, 2.4, 3. Read a TypeScript build unit (path checks, loading, progress, failures)

Covers Generate Code, Refresh, Refresh All and confirming a code path (3.1, **A**), and the
`code generate` / `code refresh-all` commands of the CLI. What the reader finds inside the project
is in flows [4 (levels)](4-levels.md), [5 (links)](5-links.md) and [6 (method flows)](6-method-flows.md).

```mermaid
flowchart TB
  subgraph UI[Desktop UI / CLI]
    U[Generate / Refresh / Refresh All] --> LS[loading screen / stderr log]
  end
  subgraph Core
    G[GenerationRun.Read] -->|full path, progress| AD
    G -->|Problem| F[build unit marked code not found + reason]
    G -->|result| M[Mapped: nodes, links, references]
    G -. progress .-> LS
  end
  subgraph Adapter[CodePort.TypeScript .NET]
    AD[TypeScriptCodeAdapter.Read] -->|Loading project| P0[report stage]
    AD --> PC{ProjectPath.Check}
    PC -->|missing| X1[NotFoundFormat]
    PC -->|not folder, package.json or tsconfig*.json| X2[NotAProjectFormat]
    PC -->|no tsconfig or package.json in it| X3[NoProjectFormat]
    PC -->|ok| NR[NodeReader.Run]
    NR -->|node not on PATH| X4[NoNodeFormat]
    NR -->|start node reader.js path| RO[ReaderOutput]
    RO -->|progress line| P1[IProgress.Report]
    RO -->|problem: packages not installed / can't load| X5[CannotLoadFormat]
    RO -->|crash, bad JSON| X6[CannotLoadFormat]
    RO -->|result JSON| OK[CodeReadResult]
  end
  subgraph Node[node process]
    N1[bundled TypeScript 6.x; ignoreDeprecations, diagnostics don't stop the read] --> N2[find tsconfig files: the one given, or the folder's / package's, plus references inside the folder]
    N2 --> N3[create one program: allowJs, all included files]
    N3 --> N4[ProjectReader: members, calls, inheritance, flows]
    N4 --> N5[stdout: progress lines, then result]
  end
  subgraph Disk
    D1[(project files)]
    D2[(node_modules: packages, @types)]
  end
  NR --> N1
  N1 --> D2
  N3 --> D1
  N5 --> RO
  X1 & X2 & X3 & X4 & X5 & X6 --> G
  OK --> G
```

Notes:

- Every problem text is a constant on `TypeScriptCodeAdapter`, written for the user. Each failure
  that comes from the machine's setup tells them to check that Node.js is installed and the
  project's packages have been installed (3.5).
- "Packages not installed" is the reader's own load problem: a `package.json` whose dependencies
  have no `node_modules`. It points at installing the packages.
- The project's own TypeScript version is never checked or loaded; any version reads (D3).
- Progress uses the same `GenerationStage`s as C#. The reader reports Loading project, then the
  member stages with their totals, then each member as `Type.member`.
