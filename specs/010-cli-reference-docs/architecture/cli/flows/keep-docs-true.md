# Flow: keep the docs true (request 6)

A developer's process, not code. Nothing checks it (request OQ4: hand-written only).

```mermaid
flowchart LR
  subgraph Dev["Developer changes a command, option, answer or failure"]
    A([change the command])
  end
  subgraph Code["VizArchitect.App.Cli"]
    T[CliText: description, result, field meanings]
    F[CommandFailures / ResultFields]
  end
  subgraph Docs["docs/cli/"]
    M[(vizarchitect.1)]
    C[(commands.md)]
    AF[(answers-and-failures.md)]
    G[(guides/)]
  end
  A --> T & F
  A -->|same change| M & C & AF & G
  Docs -->|next build| B[(docs/ beside the app)]
```
