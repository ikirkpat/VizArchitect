# Option: Hand-built compilation

## Changes

| Layer | Files | What changes |
|---|---|---|
| C# adapter | `ProjectLoader` | Parses the `.csproj` XML (`ProjectReference`, `PackageReference`), globs `**/*.cs` under the project folder minus `bin/` and `obj/`, reads `obj/project.assets.json` for package DLL paths and versions, adds the .NET reference assemblies, and makes a `CSharpCompilation`. |
| C# adapter | `SymbolReader`, `CallFinder` | Same as the other option. |
| `Directory.Packages.props` | | `Microsoft.CodeAnalysis.CSharp` only. |

## API contract change

None.

## Trade-offs

- ✅ No .NET SDK needed; works on any machine that has the code.
- ✅ Faster: no MSBuild evaluation.
- ⚠️ An approximation of the real build: `Compile` include/remove rules, conditions, linked files,
  source generators and multi-targeting are missed or guessed, so some links are wrong or missing.
- ⚠️ Without `project.assets.json` (never restored), package types can't be resolved, so calls
  into packages are lost.
- ⚠️ More of our own code to keep in step with how .NET projects work.

## Shape

```mermaid
flowchart LR
  A[CSharpCodeAdapter.Read path] --> L[ProjectLoader: csproj XML + glob + assets.json]
  L --> Files[(.csproj, .cs, obj/project.assets.json)]
  L --> C[CSharpCompilation]
  C --> S[SymbolReader]
  C --> F[CallFinder]
  S --> R[CodeReadResult]
  F --> R
```

```mermaid
classDiagram
  class CSharpCodeAdapter { Read(path) }
  class ProjectLoader { Load(path) LoadedProject }
  class ProjectFileReader { references, packages }
  class AssetsFileReader { package DLLs + versions }
  CSharpCodeAdapter --> ProjectLoader
  ProjectLoader --> ProjectFileReader
  ProjectLoader --> AssetsFileReader
```
