# Flow: find and read the docs (request 1, 4, 5)

The agent finds the docs folder from `describe` (or `--help`, or the man page's FILES section)
and reads its files. No command runs to read them.

```mermaid
flowchart LR
  subgraph Caller
    A([AI agent])
  end
  subgraph Cli["VizArchitect.App.Cli"]
    D[describe: docs.folder] 
    H[--help: app description]
  end
  subgraph Machine["Beside the app"]
    F[(docs/README.md)]
    C[(docs/commands.md)]
    AF[(docs/answers-and-failures.md)]
    G[(docs/guides/*.md)]
  end
  subgraph Repo["Project"]
    S[(docs/cli/ : same files)]
  end
  A --> D --> A
  A --> H --> A
  A -->|reads| F --> C & AF & G
  S -->|copied on build| F
```
