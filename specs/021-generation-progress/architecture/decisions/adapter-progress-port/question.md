# D1: How does a language adapter report its progress to Core?

## Decision (2026-12-11)

Option A, [`IProgress<CodeReadProgress>` passed into `Read`](iprogress-parameter.md).

## What this decision is solving

Today a language adapter's read is one call that says nothing until it's done. The request needs
the adapter to say each stage as it starts (with how many members that stage goes through) and each
member as it reaches it, in a way every language adapter shares.

| Today | Where |
|---|---|
| The port has one read: `Read(projectFilePath)`, returning `CodeReadResult` | `src/Core/VizArchitect.CodePort/ICodeAdapter.cs:23` |
| Core calls it once per build unit and waits | `src/Core/VizArchitect.Core/Generating/GenerationRun.cs:75` |
| The C# adapter loads, then reads in four stages, each looping over types and members | `src/Adapters/VizArchitect.CodePort.Net/CSharpCodeAdapter.cs:42`, `ProjectReader.cs:14` |
| Core's tests use a scripted fake adapter | `tests/Core/VizArchitect.Core.Tests/Fakes/FakeCodeAdapter.cs:32` |

## What's fixed whatever is picked

- The stages are a neutral enum, `GenerationStage` (LoadingProject, ReadingMembers, FindingCalls,
  FindingInheritance, ReadingMethodFlows), in `VizArchitect.Domain.Common`, since it crosses both
  the port and Core.Api, like `FlowNodeKind`.
- One report is a `sealed record` in `VizArchitect.CodePort`, `CodeReadProgress(Stage, MemberName?,
  MemberNumber, MemberTotal)`. A stage start has no member (number 0) and gives the stage's total.
- The adapter names a member `Type.Member` (no namespace, no parameters).
- Finding inheritance goes type by type, so it reports only its start, with no members.
- `Read` still never throws for code it can't read.

## The question

> "Should the adapter report progress through .NET's standard `IProgress<CodeReadProgress>`,
> passed into `Read`, or through a new port interface of our own?"

## Why it matters

Every language adapter implements this port (`docs/architecture/modules/VizArchitect.CodePort.md`:
"Core depends on this module only through `ICodeAdapter`"). Its shape is what every future adapter
has to follow. Code Style asks for DRY ("leverage existing infrastructure") and "don't get fancy".
Both options follow the conventions.

## Options

| Option | File | Summary |
|---|---|---|
| A. `IProgress<CodeReadProgress>` | [iprogress-parameter.md](iprogress-parameter.md) | `Read(path, IProgress<CodeReadProgress> progress)`; .NET's own progress type |
| B. Own listener port | [listener-port.md](listener-port.md) | New `ICodeReadListener` with `StageStarted(stage, total)` and `MemberReached(name, number)` |

## Recommendation

**A.** `IProgress<T>` is the standard .NET way for a long call to report progress, so there's no
new interface to learn, and tests can collect reports in a small list-backed fake. B reads a bit
more clearly at the call site, and would be better if adapters later needed to report other kinds
of events (warnings, for example) besides progress.
