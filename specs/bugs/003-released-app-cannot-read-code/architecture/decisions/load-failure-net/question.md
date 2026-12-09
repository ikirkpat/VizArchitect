# D2: Which load failures should become a build unit's problem instead of crashing?

## Decision (2026-12-09)

Every load failure ([every-load-failure.md](every-load-failure.md)).

## What this decision is solving

Request answer 3 (and 3.1): a project that can't be loaded, for any reason, including no .NET SDK,
gives the build unit a reason the user can read, and the command still answers. Today two load
failures escape as unhandled exceptions.

| Where | What it does today |
|---|---|
| `src/Adapters/VizArchitect.CodePort.Net/ProjectLoader.cs:49` | `catch (Exception exception) when (exception is InvalidOperationException or IOException or InvalidDataException)` → `LoadedProject.WithProblem(exception.Message)` |
| `src/Adapters/VizArchitect.CodePort.Net/CSharpCodeAdapter.cs:22` | `CannotLoadFormat`: "{0} couldn't be loaded: {1} Check that the .NET SDK is installed and the project has been restored." |
| `src/Apps/VizArchitect.App.Cli/Running/SystemFolderRunner.cs:215` | `Answer` catches only the app's own error types, so anything else reaches System.CommandLine as "Unhandled exception" |
| Seen in bug 003 | Build host missing → plain `System.Exception`; no `dotnet` on the machine → `System.ComponentModel.Win32Exception` |

## Fixed no matter which option

- The fix lives in `ProjectLoader`, where loading happens; the problem text is `CannotLoadFormat`,
  unchanged, so every case tells the user to check the SDK and the restore.
- `SystemFolderRunner.Answer` doesn't get a catch-all: a crash there would hide real bugs in every
  command, not just reads.
- Cancellation isn't turned into a problem.

## The question

> "Should loading a project turn every failure into the build unit's problem, only the two
> failures seen in bug 003, or should the adapter check for the build host and `dotnet` before
> loading?"

## Why it matters

`docs/architecture/modules/VizArchitect.CodePort.Net.md` ("Unreadable code becomes a problem
text, never an exception") says every way a read can fail becomes a problem text, but also says
`ProjectLoader.Load` "catches only the I/O and invalid-operation errors a load can raise". Bug 003
shows those two sentences don't agree: Roslyn raises other types. Too wide a net can hide a real
bug behind "check your SDK"; too narrow a net crashes on the next failure nobody has seen yet.

## Options

| Option | File | Summary |
|---|---|---|
| Every load failure | [every-load-failure.md](every-load-failure.md) | Catch any exception from loading, except cancellation |
| Only the failures seen | [failures-seen.md](failures-seen.md) | Add `Win32Exception` and a plain `System.Exception` to today's list |
| Check before loading | [check-before-loading.md](check-before-loading.md) | Look for the build host file and `dotnet` first, with their own problem texts |

## Recommendation

**Every load failure.** It's what the module doc's rule and request answer 3 both say, and loading
is a call into a large outside library (Roslyn and MSBuild) whose failure types aren't documented,
so a list will always be incomplete. The exception's own message still goes into the problem text,
so a real bug stays visible to whoever reads it. Pick **only the failures seen** if you'd rather
crash loudly on anything new and add types as they turn up.
