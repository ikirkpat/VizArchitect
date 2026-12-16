# Flow: 9. The CLI's reference lists the new adapter

```mermaid
flowchart LR
  subgraph Source
    T[CliText.AdapterOption CHANGED: "such as csharp or typescript"]
    D[docs/cli: commands.md, answers-and-failures.md, guides/read-code.md, vizarchitect.1 CHANGED]
  end
  subgraph Build
    D -->|copied on build| O[docs/ beside the executable]
  end
  subgraph Cli
    H[--help] --> T
    M[man page / docs command] --> O
  end
```

- `answers-and-failures.md` adds the TypeScript adapter's problem texts.
- `guides/read-code.md` adds how to point a build unit at a TypeScript project and what must be
  installed (Node.js, the project's packages).
