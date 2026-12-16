# Option: Port, adapter says which folder a path is

## Changes

| Layer | File | Change |
|---|---|---|
| Port | `ICodeAdapter.cs` | [CHANGED] adds `string ProjectOf(string fullPath)`: the path that stands for the project, for matching |
| C# adapter | `CSharpCodeAdapter.cs` | [CHANGED] returns the path as is |
| TS adapter | `TypeScriptCodeAdapter.cs` | returns the folder for a folder, `package.json` or `tsconfig.json` |
| Core | `Generating/GenerationRun.cs` | [CHANGED] compares `ProjectOf` of each build unit's code path with the reported path |
| Tests | `FakeCodeAdapter.cs` | [CHANGED] the new method |

## Trade-offs

- ✅ Exact: the adapter knows its language's project files.
- ⚠️ Changes the port and every adapter.
- ⚠️ Core must call the adapter of each existing build unit while matching.

## Class diagram

```mermaid
classDiagram
  class ICodeAdapter { <<interface>> Read(); ProjectOf() [NEW] }
  class GenerationRun { -ExistingOrPlanned() [CHANGED] }
  GenerationRun ..> ICodeAdapter
```
