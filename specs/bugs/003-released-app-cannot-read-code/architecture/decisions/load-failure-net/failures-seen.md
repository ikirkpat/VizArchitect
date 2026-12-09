# Option: only the failures seen

## Changes

| Layer | File | Change |
|---|---|---|
| Adapter | `src/Adapters/VizArchitect.CodePort.Net/ProjectLoader.cs` | The filter adds `Win32Exception` (no `dotnet`) and a plain `System.Exception` (build host missing), matched by exact type: `exception.GetType() == typeof(Exception)` |
| Docs | `docs/architecture/modules/VizArchitect.CodePort.Net.md` | The list of caught types grows |

No API contract change.

## Trade-offs

- ✅ Anything new still crashes loudly with a stack trace, so it gets noticed and fixed.
- ⚠️ Breaks request answer 3 ("for any reason") for every failure not on the list.
- ⚠️ Matching a plain `System.Exception` by exact type is fragile: Roslyn could change the type
  in any release.
- ⚠️ Each new failure means another bug, another release.

## Class diagram

Same as [every-load-failure.md](every-load-failure.md), with `ProjectLoader.Load` noted as
"I/O, invalid operation, invalid data, Win32, plain Exception → WithProblem".

## Flow

Same as [every-load-failure.md](every-load-failure.md) for the listed failures; any other failure
still escapes to the app as an unhandled exception.
