# Components

Detail behind each box in the [Component Diagram](component-diagram.md).

## Startup

### `Program.cs`, `Startup.cs`

`Program.Main` builds the DI container with `Startup.Services()`, asks it for `ISystemSessions`,
and runs one command line through a new `CommandTree` over the current folder, the process's
environment variables and the `docs` folder beside the executable (`AppContext.BaseDirectory`), printing to standard output, logging to standard error, and returning the exit code. `Startup` is the
only place the app touches Core and the language adapters directly: `AddCSharpCodeAdapter`,
[`AddTypeScriptCodeAdapter`](../../modules/VizArchitect.CodePort.TypeScript.md) and
`AddVizArchitectCore`, with the settings file both apps share
(`VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath()`), `FrontEnd.CommandLine`, so
Core names the app's locks `cli-command` or `cli-session`, and `NoteAuthorFinder` (a
`GitNoteAuthorFinder` over a `ProcessGitConfig`).

## Commands (`Commands/`)

### `CommandTree`

Holds the System.CommandLine `RootCommand`, adds the global `--system` and `--text` options and
every command group, and runs one command line: a command line with parse errors is answered with
a `usage` error (exit 2) before anything runs; otherwise the parsed command's action runs with the
output writer as System.CommandLine's output.

### Command groups

One class per item group builds its commands with a `Build()` method (`LockCommands` builds `lock`
and `unlock` separately, `DescribeCommand` and `FindCommand` build one command each). Each action
reads its arguments, makes a `CommandCall` with `CliOptions.CallFrom`, and hands the work to
`SystemFolderRunner`, mapping what Core gives back with `OutputMapper`.

| Class | Commands |
|---|---|
| `SystemCommands` | `system show`, `create`, `edit` |
| `PlanCommands` | `plan list`, `show`, `start` (`--title`, `--description`, `--link`, `--path`), `edit` (`--new-id`, `--title`, `--description`, `--link`), `remove`, `copy` (`--overwrite`), `revert`: the plan is the first argument, an ID or a `.vap` path (`plan start` takes the new ID), read the way `--plan` is; they ignore `VIZARCHITECT_PLAN`. `start` and `edit` go through `PlanEdit`; `copy` runs through `SystemFolderRunner.Run` and takes no edit lock |
| `ComponentCommands`, `ExternalSystemCommands` | `list`, `add`, `edit`, `remove`, `revert` |
| `BuildUnitCommands` | `build-unit list`, `add`, `edit`, `remove`, `move` (with or without `--plan`, through `MoveBuildUnits`), `revert` |
| `LinkCommands` | `link list`, `targets`, `add`, `remove`, `revert` |
| `CodeCommands` | `code generate`, `refresh-all` (both take `--parallel <n>`, `OptionNames.Parallel`, refused under 1), `kinds`, `add`, `edit`, `move`, `remove`, `revert` |
| `PackageCommands` | `package add`, `edit`, `remove`, `revert` |
| `FlowCommands` | `flow show` (`--platform-libraries`, `--diffs-only`, `--grouping`), `add` (`--kind`, `--uses`, `--step-text`, `--name`, `--parent`, `--branch`, `--after`), `edit` (`--uses`, `--step-text`, `--name`), `move` (`--parent`, `--branch`, `--after`), `remove`, `revert`: a member box, then (but for `show` and `add`) a step key |
| `PackageGroupCommands` | `package-group list`, `show`, `add`, `edit`, `remove`, `revert`, `join`, `leave`: lists, shows, makes, changes and ungroups package groups, and moves packages in and out of them |
| `RegionCommands` | `region list`, `show`, `add`, `edit`, `remove`, `revert`, `place`, `take-out`, `arrange` (with `--reset`), `share-equally`. `ArrangementOptions` holds the position, size and turn options; `MoveReports` (`Running/`) reads what a change will drop |
| `CommentCommands` | `comment list` (`--on`, `--waiting`), `show <thread>`, `add <targets...>` (`--message`, `--inside`), `reply <thread>` (`--message`), `edit <thread> <note>` (`--message`), `remove <thread> <note>`: reads and writes a plan's comment threads. All need a plan; the writes run through `SystemFolderRunner.ChangeNotes` and take no edit lock, no session and no save |
| `CodeLocationCommands` | `code-location show`, `set`, `pick` |
| `MapCommands` | `map show` (with `--diffs-only` and `--grouping`) |
| `FindCommand` | `find` (with `--grouping`) |
| `PatternCommands` | `patterns list` |
| `LockCommands` | `lock`, `unlock` |
| `ManCommand` | `man` (`--install`, `--json`) |
| `DescribeCommand` | `describe`: walks the tree and lists every `CliCommand`, with its result fields and failures, and where the docs are |

### Shared options

`CliOptions` holds the options shared by instance (`--system`, `--text`, `--session`) and reads a
`CommandCall` from a parse result. `ItemOptions` builds the per-command ID / new ID / name /
description options, `OptionNames` and `CommandNames` hold repeated names, and `CliCommand` is a
System.CommandLine `Command` that keeps the description of the result it prints, what each of its
fields means and the failures it can give, for `describe`. `ResultField` and `CommandFailure` are
those two declarations; `ResultFields` holds the field lists by result shape (nested fields named
by path, such as `components.id`), and `CommandFailures` the failure lists several commands share
(`NoFolder`, `Read`, `ReadRefusable` (a read Core can refuse with a rule error, such as
`flow show` for a member with no flow), `ReadOne` (a read of one item by its ID, such as
`package-group show`), `Change`, `Create`, `Lock`, and `Notes`, the `comment` commands', which
can't fail as `locked`).
`CommandNames.Move` and `OptionNames.Kind` and `Parent` are shared by the `code` and `flow`
groups; `OptionNames` also holds the flow's `Uses`, `StepText` (`--step-text`, since `--text` is
the global readable-output switch), `Branch` and `After`. `OptionNames.DiffsOnly` (`--diffs-only`) is used by `map show` and `flow show`; `map show` declares `CommandFailures.ReadRefusable`, since Core refuses a diffs-only read with no plan. `CliOptions.Grouping` (`--grouping namespace|folder`) is added by `map show`, `flow show` and `find`; `GroupingOf` reads it, or the system's `StartingGrouping` when it isn't given. `CliOptions` also holds the recursive
`--plan` and `--no-plan`, resolved by `PlanChoice` (`--plan`, else `VIZARCHITECT_PLAN`, unless
`--no-plan`). `--plan` takes an ID or a `.vap` path, read into a `PlanArgument` (`Running/`) and
kept as `CommandCall.Plan`. `PlanOptions` holds the options of `plan start` (`--title`,
`--description`, `--link`, `--path`) and `plan edit` (`--new-id`, `--title`, `--description`,
`--link`), read into a `PlanEdit`. `OptionNames.Message` (`--message`, a note's text, named so
because `--text` asks for readable output), `On`, `Waiting` and `Inside` are the `comment`
group's.
`RevertVerb` builds each group's `revert`, `DetailOptions` reads `--detail name=value`, and
`PlanningKinds` matches a `--kind` label to the owner's planning help.

## Running (`Running/`)

### `SystemFolderRunner`

Runs a command's work against a system folder and prints the answer. `Read` opens the system and
prints what a function reads from it; `Change` opens it (as the command's session, if any), makes
one change, saves it straight away and prints the result; `ChangeThisMachine` changes only this
machine's settings (no save, no lock); `ChangeNotes` makes one note write, which goes straight to
the plan file (no save, no lock, no session, so never `locked`); `Run` runs any work and maps Core's errors to `error.kind`
(`FormatException` → `usage`, `EditLockedException` → `locked` with the holder,
`DomainRuleException` → `rule`, `SystemFolderException` → `folder`, `IOException` /
`UnauthorizedAccessException` → `disk`). Every system it opens is closed afterwards.
`SystemFilePathOf` gives the command's system file: the one `--system` names, or the current
folder's one `.vas` file from `ISystemSessions.SystemFileIn`. It's called inside `Run`, so a missing
or doubled file is a `folder` failure. With a `.vap` plan and no `--system`, the system comes
from the plan file's `systemFile` pointer (`ISystemSessions.PlanFileOf`). With a plan in the call,
it opens that plan right after opening the system (a path plan through `IOpenSystem.OpenPlanFile`,
an ID through `PlanLookup.InPlansFolder` and `OpenPlan`), and hands its ID and file to
`AnswerWriter` for every answer, success or failure. The `plan` group's first argument goes
through the same path as `--plan`. `PlansFolderFileOf` gives the file of a plan in the plans
folder by ID, for `plan copy`; `FullPathOf` turns a typed path into a full one from the working
folder.

### `ManPage`

Reads `vizarchitect.1` from the docs folder beside the app (passed in by `Program`), and installs
it by copying it to `$XDG_DATA_HOME/man/man1` (default `~/.local/share/man/man1`).
`SystemFolderRunner.RunPage` runs it for `man`: the same error handling as `Run`, but a success
prints the page through `AnswerWriter.Page`.

### Text forms

`ScopeText` reads and writes scopes, boxes, build units and link ends (`system`,
`world`, `region:<id>`, `component:<id>`, `build-unit:<component>/<id>`, `package:<name>@<version>`,
`node:<owner>#<key>`, `external-system:<id>`, `package-group:<id>` for a package group's box or
plan item; link ends accept `node:` under a plan, a plan change's link item is
`link:<source>-><target>`, a flow step is `<member> step <key>`, and a package's membership in a
group is `package-in-group:<name>`, and a node's place in a region `node-in-region:<box>`). For comments, `NoteTargetOf` reads a target (a box, or a line
written `line:<pattern-id>:<from>-><to>`), `PlaceOf` turns targets (and `--inside`) into a
`ThreadPlaceDto`, and `Format(NoteTargetRef)` writes a target back; `LinkText` holds a link's five parts as typed;
`SessionToken` picks `--session` or `VIZARCHITECT_SESSION`; `OptionalText` reads optional text
(blank means none, left out of an edit keeps what's there); `PlanArgument` is a plan as typed, an
ID or a `.vap` path (`IsFile`, `Id`, `FullPath`); `CommandCall` is how a command was
called (folder, text, output, log, session, plan).

### `GitNoteAuthorFinder`

The app's `INoteAuthorFinder`, passed to `AddVizArchitectCore` in `Startup`: a note's author is
the code location's `git config user.email`, then the general one, then the login name, and is
always marked as an agent. It asks git through `IGitConfig`; `ProcessGitConfig` runs `git -C
<folder> config user.email` (or `git config --global user.email`) with a 2-second limit, and
missing git, a failed run or no email gives null.

## Output (`Output/`, `Text/`)

### `OutputMapper`, output records

`OutputMapper` turns Core.Api DTOs into the app's records (`SystemOutput`, `ComponentOutput`,
`BuildUnitOutput`, `CodeMapOutput` with `BoxOutput` / `LineOutput` / `BreakdownOutput`, and so
on; `BoxOutput.Code` is a `CodeOutput` (`File`, `Path`, `Line`, `Problem`) from the box's
`CodeSpotDto`, null when the box has nothing to open): plain strings, numbers, booleans and lists, with scopes and boxes written by `ScopeText` and
enums in camelCase. `SystemOutput` says where the system's code artifacts are saved (`CodeArtifacts`,
`machine` or `systemFiles`) and, for `machine`, this machine's `CodeArtifactsFolder`. List results are wrapped (`ComponentsOutput`, …), single results too
(`SingleComponentOutput`, …), and a command with nothing to report prints `EmptyOutput` (`{}`).
Plans add `PlanListOutput` (`PlanListOf`), `PlanShowOutput` (`PlanShowOf`), `RemovedPlanOutput`
(`RemovedPlanOf`), `CopiedPlanOutput` (`CopiedPlanOf`), `PlanChangeOutput`, `PackageOutput`,
`PlanningKindOutput` and `PlanningDetailOutput`; `PlanStatusText` writes an item's `planStatus`
and `planProblem`. `flow show` prints a `FlowOutput` (the member, its path, the root node and
the class boxes): each node a `FlowNodeOutput` (path, copy key, kind, name, text, what it uses,
its class box, its `FlowBranchOutput`s, the arrow back's target, its step key, and its code
location as the same `code` object a map box has), and each class box a `FlowClassBoxOutput`.
`BoxOutput` and `FlowNodeOutput` carry `hasLeftOutNeighbors`, set only for a diffs-only read.
`MovedOutput` (`OutputMapper.Moved`) is `code move`'s answer: the box, the links the move added,
the saved links it left unused, and whether they were removed (`--remove-unused-links`).
`FlowKindText` writes and reads a node's kind (`member-use`, `try-block`, …). Package groups add
`PackageGroupOutput`, `SinglePackageGroupOutput` and `PackageGroupListOutput`. Regions add `RegionOutput`,
`SingleRegionOutput`, `RegionListOutput`, `ChangedRegionOutput` and `RemovedRegionsOutput` (with what was
dropped, a `DroppedOutput`), and a region's box has its look (`RegionLookOutput`) on `BoxOutput`. Comments add
`ThreadListOutput` (`ThreadListOf`) of `ThreadSummaryOutput`s (where a thread is and who's talking,
no note text) for `comment list`, and `SingleThreadOutput` (`ThreadOf`) holding a `ThreadOutput`
with its `NoteOutput`s (each with an `AuthorOutput`) for `comment show`; the writes print `{}`.

### `ProgressLog`

Code generation's `IProgress<GenerationProgressDto>` for `code generate` and `code refresh-all`:
writes each report as one line to the command's log (standard error), such as
`[3/13] MiRead.Core · Reading method flows · 120/996 Service.Place`, a stage start as
`[3/13] MiRead.Core · Reading members (996)`, and a stage with no members without a count. The
numbers are the run's done and total build units (`[done/total]`). A `Finished` report writes no
line, and lines from build units read at once mix.

### `AnswerWriter`

Prints `{ ok: true, planId?, planFile?, result }` or `{ ok: false, planId?, planFile?, error: { kind, message, lock? } }` as indented
camelCase JSON, leaving out nulls, or, with `--text`, the same content as indented `name: value`
lines, after a `plan: <id>` line (and a `plan file: <path>` line) under a plan. It owns the exit codes: 0 ok, 1 error, 2 usage. `ErrorKinds` holds the five kinds. `Page` prints
text as is, for `man` without `--json`.

### `CliText`

Every command and option description, every result shape `describe` prints, and every message the
app itself writes. Broken-rule and folder messages come from Core and are printed as they are.

## Core.Api / Core

`ISystemSessions` (`Open(systemFile, editorId)`, `SystemFileIn`, `CreateNew`, `CheckFolder`,
`StartEditSession(systemFile)`, `EndEditSession(systemFile, …)`) and `IOpenSystem` (reads, writes, `Save`, `Close`) from
`src/Core/VizArchitect.Core.Api`, implemented in `src/Core/VizArchitect.Core/ApiAdapters`. See the
[Core module doc](../../modules/VizArchitect.Core.md) for the edit lock and how the folder is read.
