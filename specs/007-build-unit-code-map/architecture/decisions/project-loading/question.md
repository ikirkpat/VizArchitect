# D2: How does the C# adapter load a project so it can understand the code?

## Decision (2026-11-28)

**MSBuild workspace.** The C# adapter loads a project with `MSBuildWorkspace` and
`Microsoft.Build.Locator`. A missing SDK or an unrestored project comes back as the build unit's
"code not found" reason. See [msbuild-workspace.md](msbuild-workspace.md).

## What this decision is solving

To find calls and inheritance (request 3), the adapter must know what each name in the code points
to: which method `orders.Save()` calls, and in which build unit or package (and version) that
method lives. Roslyn can only answer that with a full "compilation": every `.cs` file of the
project plus every referenced project and package DLL. There are two ways to build one.

| Current state | Where |
|---|---|
| A C# build unit's code path must be a `.csproj` (OQ2) | `specs/007-build-unit-code-map/request.md` (1.3) |
| Code paths are relative to the code location; nothing reads them yet | `src/Core/VizArchitect.Core/Editing/OpenSystem.cs` (`CodePathFor`) |
| The app must run on Windows, macOS and Linux (D3.3) | `docs/product/design-notes.md` |
| No speed target yet; measure first (G2) | request, non-functional requirements |

## What's fixed

- The adapter gets one full path to a `.csproj` and returns one language-neutral
  `CodeReadResult`.
- Only public types and members are returned; calls through hidden members are credited to the
  public caller (OQ24). Both happen inside the adapter whichever option is picked.
- Code that can't be found or read comes back as a problem in the result, not an exception.

## The question

> "Does the C# adapter load a project through MSBuild (`MSBuildWorkspace`), or build the
> compilation itself from the project file?"

## Why it matters

It decides how accurate the links are and what the user's machine needs. Both follow the
conventions (`docs/conventions/`, `docs/architecture/`); neither is ruled out.

## Options

| Option | File | Summary |
|---|---|---|
| MSBuild workspace | [msbuild-workspace.md](msbuild-workspace.md) | Use Roslyn's `MSBuildWorkspace` and `Microsoft.Build.Locator`: MSBuild evaluates the project exactly as `dotnet build` would. Needs the .NET SDK installed and the project restored. |
| Hand-built compilation | [hand-built.md](hand-built.md) | Read the `.csproj` XML for project and package references, glob the `.cs` files, find package DLLs in `obj/project.assets.json`, and build a `CSharpCompilation` directly. No SDK needed. |

## Recommendation

**MSBuild workspace.** Anyone mapping C# code with this tool almost always has the .NET SDK, and it
gives exactly the files, references, package versions and generated code the real build sees, so
links land where the code really points. "Hand-built compilation" is the better choice if users
will often map code on machines without the .NET SDK, or on projects that are never restored.
