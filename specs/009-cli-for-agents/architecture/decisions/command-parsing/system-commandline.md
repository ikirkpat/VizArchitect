# Option: System.CommandLine

| Layer | File | Change |
|---|---|---|
| Repo | `Directory.Packages.props` [CHANGED] | `System.CommandLine` version |
| CLI `Commands/` | one class per item group [NEW] | Builds its `Command`s and binds each to a handler |
| CLI | `CommandTree.cs` [NEW] | The root command; `describe` walks it |

Trade-offs:
- ✅ Parsing, validation, `--help` and typo suggestions built in.
- ✅ The command tree is data `describe` can print.
- ⚠️ One more package to keep up to date.

```mermaid
classDiagram
  class CommandTree { +Root() }
  class ComponentCommands { +Build() Command }
  class Command
  CommandTree --> ComponentCommands
  ComponentCommands --> Command
```

```mermaid
flowchart LR
  A[args] --> P[System.CommandLine parse] --> H[Handler] --> O[Answer]
```
