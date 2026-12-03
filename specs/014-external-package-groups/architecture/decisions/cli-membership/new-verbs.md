# Option B: New verbs

## Changes

| Layer | File | Change |
|---|---|---|
| CLI / Commands | `CommandNames.cs` [CHANGED] | `join`, `leave` |
| CLI / Commands | `PackageGroupCommands.cs` [NEW] | list, show, add, edit, remove, revert, join, leave |
| CLI / Output, Text | as option A | |

## API contract change

| Command | Takes | Prints |
|---|---|---|
| `package-group join <id> <name>…` | package names | `{ packageGroup }` |
| `package-group leave <name>…` | package names | `{}` |

## Trade-offs

- ✅ Reads plainly: "join", "leave".
- ⚠️ Two verbs no other group has; `describe` and the docs list them separately.

## Class diagram

```mermaid
classDiagram
  class PackageGroupCommands {
    BuildJoin()
    BuildLeave()
  }
  PackageGroupCommands ..> IOpenSystem : MovePackagesToGroup
```

## Flow: package-group join

```mermaid
flowchart LR
  subgraph Cli
    C[package-group join logging Serilog] --> R[SystemFolderRunner.Change]
  end
  subgraph Core
    M[MovePackagesToGroup] --> S[Save]
  end
  R --> M
```
