# Option: MSBuild workspace

## Changes

| Layer | Files | What changes |
|---|---|---|
| C# adapter | `ProjectLoader` | `MSBuildLocator.RegisterDefaults()` once, then `MSBuildWorkspace.OpenProjectAsync(path)` and `GetCompilationAsync()`. Reads project references from `Project.ProjectReferences`, packages from the compilation's metadata references (assembly identity + NuGet path → package name and version). |
| C# adapter | `SymbolReader`, `CallFinder` | Walk the compilation (same in both options). |
| `Directory.Packages.props` | | `Microsoft.CodeAnalysis.CSharp.Workspaces`, `Microsoft.CodeAnalysis.Workspaces.MSBuild`, `Microsoft.Build.Locator`. |

## API contract change

None. A missing SDK or an unrestored project comes back as `CodeReadResult.Problem` ("The .NET SDK
wasn't found…", "Run `dotnet restore` on …"), which Core saves as the build unit's "code not found"
reason.

## Trade-offs

- ✅ Exactly what `dotnet build` sees: conditional files, `Compile` includes/removes, source
  generators' output, multi-targeting, central package versions.
- ✅ Package names and versions come from the real restore, so OQ20's "one per package and version"
  is accurate.
- ✅ Least code of our own to keep correct.
- ⚠️ Needs the .NET SDK on the user's machine and a restored project; without them, generation
  reports a problem.
- ⚠️ Slower: MSBuild evaluates the project on every read (measure first, G2).
- ⚠️ `MSBuildLocator` must register before any MSBuild type loads; this is kept inside the adapter.

## Shape

```mermaid
flowchart LR
  A[CSharpCodeAdapter.Read path] --> L[ProjectLoader: MSBuildLocator + MSBuildWorkspace]
  L --> SDK[(.NET SDK + restored obj/)]
  L --> C[Roslyn Compilation]
  C --> S[SymbolReader: public types and members]
  C --> F[CallFinder: calls, inherits, implements]
  S --> R[CodeReadResult]
  F --> R
```

```mermaid
classDiagram
  class CSharpCodeAdapter { Read(path) }
  class ProjectLoader { Load(path) Task~LoadedProject~ }
  class SymbolReader { Read(compilation) nodes }
  class CallFinder { Find(compilation) links }
  CSharpCodeAdapter --> ProjectLoader
  CSharpCodeAdapter --> SymbolReader
  CSharpCodeAdapter --> CallFinder
```
