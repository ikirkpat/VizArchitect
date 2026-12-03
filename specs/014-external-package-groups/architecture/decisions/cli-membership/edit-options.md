# Option A: Options on edit

## Changes

| Layer | File | Change |
|---|---|---|
| CLI / Commands | `PackageGroupCommands.cs` [NEW] | list, show, add, edit, remove, revert; edit takes `--add-package`, `--remove-package` (repeatable) |
| CLI / Output | `PackageGroupOutput.cs`, `SinglePackageGroupOutput.cs`, `PackageGroupListOutput.cs` [NEW] | output records |
| CLI / Text | `CliText` [CHANGED] | `PackageGroupsGroup`, … (the name `PackageGroup` is taken) |

## API contract change

| Command | Takes | Prints |
|---|---|---|
| `package-group edit <id>` | `--new-id`, `--name`, `--description`, `--add-package <name>`…, `--remove-package <name>`… | `{ packageGroup }` |

## Trade-offs

- ✅ No new verbs; one command can rename and change members.
- ⚠️ `--add-package` on a name in another group moves it (says so in help).

## Class diagram

```mermaid
classDiagram
  class PackageGroupCommands {
    Build()
    BuildEdit()
  }
  class IOpenSystem {
    <<interface>>
    EditPackageGroup()
    MovePackagesToGroup()
  }
  PackageGroupCommands ..> IOpenSystem
```

## Flow: package-group edit --add-package

```mermaid
flowchart LR
  subgraph Cli
    C[package-group edit logging --add-package Serilog] --> R[SystemFolderRunner.Change]
  end
  subgraph Core
    M[MovePackagesToGroup names, logging] --> S[Save]
  end
  R --> M --> A[packageGroup answer]
```
