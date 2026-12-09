# Option: check before loading

## Changes

| Layer | File | Change |
|---|---|---|
| Adapter | `src/Adapters/VizArchitect.CodePort.Net/ProjectLoader.cs` | Before opening the project, checks that `BuildHost-netcore/…BuildHost.dll` is beside the app and that `dotnet` can be found on `PATH`; returns its own problem for each |
| Adapter | `CSharpCodeAdapter.cs` | Two new problem texts (build host missing; no .NET found) |
| Docs | module doc | Describes the two checks |

No API contract change.

## Trade-offs

- ✅ The most precise messages: "no .NET found" and "the app is missing a part" read differently.
- ⚠️ Copies how Roslyn finds its build host and `dotnet`; if Roslyn looks somewhere else, the check
  says "missing" when the load would work, or the other way round.
- ⚠️ Any other load failure still crashes, so request answer 3 isn't fully met without also
  widening the catch.
- ⚠️ "The app is missing a part" isn't something a user can fix; it's a broken release.

## Class diagram

As [every-load-failure.md](every-load-failure.md), plus `ProjectLoader` gaining
`BuildHostIsThere()` and `DotnetCanBeFound()` checks, and `CSharpCodeAdapter` two new constants.

## Flow

```mermaid
flowchart LR
  load["ProjectLoader.Load"] --> check{"build host and dotnet found?"}
  check -- no --> problem["LoadedProject.WithProblem(specific text)"]
  check -- yes --> open["MSBuildWorkspace.OpenProjectAsync"]
```
