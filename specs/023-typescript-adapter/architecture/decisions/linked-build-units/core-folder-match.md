# Option: Core, also match a project file in the folder

## Changes

| Layer | File | Change |
|---|---|---|
| Core | `Generating/GenerationRun.cs` | [CHANGED] `ExistingOrPlanned`: when no build unit or planned one has the exact code path, and the path is a folder, use the one whose code path is a file directly inside it |
| Core | `Systems/SoftwareSystem` (`BuildUnitWithCodePath`'s neighbour) | [NEW] `BuildUnitWithCodePathIn(folder)`: the build unit whose code path is a file directly in this folder, if exactly one |
| Port | `CodeReadResult.cs` | [CHANGED] doc: `ProjectReferences` are the full paths of the project files **or folders** it references |
| Tests | `GenerationRunTests` / `CodeGenerationTests` | [NEW] cases: folder reported, build unit on its `package.json`; two files in the folder (no match) |

## Trade-offs

- ✅ Small, language-neutral rule; no port change.
- ✅ C# unaffected: it never reports folders.
- ⚠️ A folder holding project files of two different build units matches neither, and a new build
  unit is added (rare for TypeScript).

## Flow: generate a build unit that links to another

```mermaid
flowchart LR
  subgraph Core
    R[GenerationRun.Read] --> M[Mapped]
    M --> O[OwnerOfProject]
    O --> E{exact code path?}
    E -->|yes| Use[reuse build unit]
    E -->|no| F{file in folder? NEW}
    F -->|one| Use
    F -->|none| P{planned?}
    P -->|yes| Use
    P -->|no| New[Plan new, named after folder]
  end
  subgraph Adapter
    A[TypeScriptCodeAdapter] -->|ProjectReferences: folders| R
  end
```
