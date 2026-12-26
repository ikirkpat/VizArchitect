# VizArchitect.Core.Api Development Conventions

Applies on top of [Code Style](../../conventions/code-style.md),
[C# Code Style](../../conventions/csharp-code-style.md) and
[Service Architecture](../../conventions/service-architecture.md) — those still govern general C#
style and the rules for adding projects. This doc covers what's specific to `VizArchitect.Core.Api`
(`src/Core/VizArchitect.Core.Api`): the contract front ends use to work with Core. It holds only
interfaces and DTOs. [VizArchitect.Core](VizArchitect.Core.md) implements it, and
`VizArchitect.App.Desktop` and `VizArchitect.App.Cli` call it. Why the boundary exists, and what may cross it, is in
[request 004](../../../specs/004-core-api-boundary/request.md) and its
[design](../../../specs/004-core-api-boundary/architecture/system-architecture.md).

The project file (`VizArchitect.Core.Api.csproj`) references only
[VizArchitect.Domain.Common](VizArchitect.Domain.Common.md), for the value types and errors its DTOs
carry. It references no NuGet packages.

## Project layout

- **The project root** — every type is in the root folder and the `VizArchitect.Core.Api`
  namespace: the three interfaces (`ISystemSessions.cs`, `IOpenSystem.cs`, `IMachineSettings.cs`), the DTOs
  (`SystemDto`, `ComponentDto`, `BuildUnitDto`, `CodeLocationsDto`, `FolderCheckDto`,
  `CodeArtifactsFolderCheckDto`, `CodeArtifactsMoveDto`, `CodeArtifactsFolderDto`,
  `ExternalSystemDto`, `ItemIdChange`, `IntegrationDto`, `IntegrationRef`, `LinkEndRef`, `SourcePointDto`, `LinkTargetsDto`, `CodeMoveCheckDto`, `CodeMoveLinkDto`, `CodeMoveTargetsDto`,
  `LinkPairDto`, `LinkTargetDto`, `BuildUnitRef`, `LanguageAdapterDto`, `ExternalPackageDto`,
  `CodeOwnerRef`, `CodeMapRequest`, `DiffOpeningRequest`, `CodeScopeRef`, `CodeBoxRef`, `CodeMapDto`, `CodeBoxDto`,
  `CodeLineDto`, `DiffMarksDto`, `PatternCountDto`, `LinkPointNamesDto`, `FindRequest`, `FoundItemDto`, `MismatchDto`, `CodeCrumbDto`, `IntegrationPatternDto`, `EditLockDto`, `CodeSpotDto`, `CodeEditorDto`, `ChangeListViewMode`, `PlanDto`, `PlanRef`, `PlanFileDto`, `PlanChangeDto`, `PlanItemRef`, `PlanStatusDto`, `PlanningHelpDto`, `PlanningKindDto`, `PlanningDetailDto`, `MethodFlowRequest`, `MethodFlowDto`, `FlowNodeDto`, `FlowBranchDto`, `FlowClassBoxDto`, `FlowStepDraft`, `FlowPlace`, `FlowStepRef`, `PackageGroupDto`, `ChangeSummaryDto`, `GenerationProgressDto`, and for plan comments `ThreadDto`, `NoteDto`, `NoteAuthorDto`, `ThreadPlaceDto`, `NoteTargetRef`, `NoteLineRef`, `ThreadViewRef`, `ThreadFilter`), `INoteAuthorFinder` (see below), `EditLockHolder`, `OpenSystemChangedEventArgs`, `SystemFileFormat` (the system file's extension, `.vas`, a constant the desktop's file picker filters by), and `PlanFileFormat` (the plan file's extension, `.vap`, and `FileFor`). `ItemKind` is in
  `VizArchitect.Domain.Common`. Package groups show up as `SystemDto.PackageGroups`,
  `ExternalPackageDto.GroupId` (the group a package's name is in), `CodeOwnerRef.ForPackageGroup`
  (a group's box) and `PlanItemRef.ForPackageGroup` / `ForPackageMembership`.

Front ends depend on this module and on `VizArchitect.Domain.Common`. Core implements the
interfaces in its own `ApiAdapters/` folder (namespace `VizArchitect.Core.ApiAdapters`), which is
deliberately a different namespace so a front end's `using VizArchitect.Core.Api;` can't reach
Core's classes by accident.

## No domain types; DTOs carry Domain.Common types

The module holds no domain entity (system, component, build unit). What front ends read comes back
as immutable DTOs, which may carry `VizArchitect.Domain.Common` types (`ItemId`, `CodePath`,
`CodeLocationSource`) but never a Core type. This is the request's rule: "Domain types may not move
into the Api assembly. Instead, use DTOs in the shape of structs or POCOs."

- DTOs with several fields or a list are `sealed record`s with positional parameters, each
  documented with a `<param>` tag (`SystemDto.cs`, `ComponentDto.cs`, `BuildUnitDto.cs`,
  `CodeLocationsDto.cs`).
- Small values are `readonly record struct`s (`FolderCheckDto.cs`, `ItemIdChange.cs`).
- Every DTO a front end shows carries `PlanStatus` (`PlanStatusDto?`, null with no plan open),
  worked out by Core.
- Reads that show code carry the caller's `CodeGrouping` (`CodeMapRequest.Grouping`,
  `MethodFlowRequest.Grouping`, `FindRequest.Grouping`, `ThreadViewRef.Grouping`, and
  `ThreadList(grouping)`); the system holds no grouping. `SystemDto.StartingGrouping` is where a
  caller starts.

```csharp
public sealed record BuildUnitDto(
  ItemId Id,
  string Name,
  string? Description,
  CodePath? CodePath,
  ItemId ComponentId);
```

## One method per user action; writes return nothing

`IOpenSystem` has one method per thing a user can do (`AddComponent`, `EditBuildUnit`,
`SetMachineCodeLocation`, …), with typed arguments
([decision D1](../../../specs/004-core-api-boundary/architecture/decisions/api-shape/question.md)).
Following [Code Style](../../conventions/code-style.md), every write returns `void` or `Task`.
Screens re-read `Current` when `Changed` is raised, instead of using a value the write returns.
Regions have their own writes (`AddRegion`, `EditRegion`, `SetRegionColor`, `RemoveRegion`,
`MoveToRegion`, `ArrangeRegions`, `ResetRegions`, `SurroundRegion`, `AddSubRegion`, `MakeSubRegion`,
`MoveSubRegion`, `ShareRegionEqually`). Since writes return nothing, what one would drop is read first:
`MoveToRegionCheckFor`, `SurroundCheckFor`, `RegionRemovalCheckFor` and `PlacementsDroppedByMove`.
`RegionTargetsFor` gives a refused reason (or none) per region for a drag. These reads are safe from any
thread. `CodeMapRequest.ShowsRegions` and `FindRequest.ShowsRegions` are off unless asked for.
`CodeScopeRef` also names the world, and an opened region through its box.
`GenerateCode` and `RefreshAllCode` are writes that return `Task`. Only reads return values: `Current`, `CodeLocations`, `CodePathFor`, `SourcePointsOn`,
`LinkTargetsFor`, `LanguageAdapters`, `IntegrationPatterns`, `IsGenerating`, `CodeMapFor`, `EditLock`, `CanEdit`, `CheckFolder`, the two
factories on `ISystemSessions` (`CreateNew`, and `Open`, which takes the system file's path and an
optional editor ID: a session's token, or null for the desktop or a one-off command),
`SystemFileIn`, which gives the one `.vas` file in a folder, `PlanFileOf`, which reads a `.vap`
plan file alone and gives the system file it names and its plan ID (`PlanFileDto`), `SystemNameIn`, which reads only the
system's name from its system file (for a screen to show while it opens), and `StartEditSession`, which takes the
system file's path and returns the session's token. `TakeOverEditLock`, `Close` and `EndEditSession` are writes like the rest, and
every write may throw `EditLockedException`. `CodeMapFor` is a read that does the map's
thinking: the app passes what's shown and expanded, and draws what comes back. Each box carries
its `Spot`: where its code is on this machine (full path, path inside the code location, line) or
why not (`Problem`), or null when it has nothing to open. `LinkTargetsFor` takes a `LinkEndRef`, so it
works for a build unit or a system. `MethodFlowFor` is a read like `CodeMapFor`: the app passes
the member, its collapsed paths, the used members it has opened (`Opened`; used members start closed unless `OpensUsedMembers`), and whether platform libraries show, and draws the `MethodFlowDto` that comes back. `CodeMoveCheckFor`
says whether a code item may move to a parent, and the build-unit links the move would add or leave
unused; it changes nothing. `CodeMoveTargetsFor` says where a code item may move: a refusal reason,
or null, for every code box and owner top; it changes nothing. `CodeMapFor`,
`LinkTargetsFor`, `Find`, `MethodFlowFor`, `CodeMoveCheckFor` and `CodeMoveTargetsFor`, and
`Current`, `Plans` and `PlanChanges`, are safe to call from any thread: they show the system as of
the last write. Writes are safe from any thread too: they run one at a time, and a write that
returns `Task` runs on a background thread. Front ends should make every write off their UI
thread. `GenerateCode` and `RefreshAllCode` take an `IProgress<GenerationProgressDto>` and report
every stage start and every member to it on the run's background threads, one report at a time;
the caller's `IProgress` decides the thread it's handled on. Both take an optional
`buildUnitsAtOnce` (`GenerationLimit.Minimum`, 1, or more; null uses this machine's setting). Reports come from several build
units at once: each names its build unit and the read's number in the run (`BuildUnitNumber`), with
the run's `BuildUnitsDone` and `BuildUnitTotal`. A `Finished` report ends a build unit's read.

A read can carry screen-only flags that change what it returns, not what it is:
`CodeMapRequest.DiffsOnly` and `MethodFlowRequest.DiffsOnly` leave out boxes outside a plan's
diffs. Every box returned under a plan says whether Diffs Only would hide it (`DiffMarks`, a
`DiffMarksDto` with four answers, one per Primarily Nodes and Show Removed setting, picked with
`IsOutside`; also on `SystemDto` and `ExternalSystemDto` for the world level).
`CodeLineDto.IsWhollyRemoved` says every link a line stands for is removed. A diffs-only read says which kept
boxes had neighbors left out (`HasLeftOutNeighbors`). `CodeMapRequest.OpenDiffs` (a
`DiffOpeningRequest`) opens, at every depth, each closed diff box with contents, or with starting
boxes only those holding something reached from them through links, and the answer names them
(`CodeMapDto.OpenedDiffs`) and, with starting boxes, the boxes on the map that are or hold a
reached item (`CodeMapDto.CallStack`, empty without starting boxes), which the desktop brings
back when hidden; it needs an open plan.

A plan is a mode of `IOpenSystem`: `OpenPlan` / `ClosePlan` set `OpenPlanRef` (and `OpenPlanId`), and while it's set,
today's writes change the plan and reads show the system as planned. `IsSystemOf(PlanFileDto)` says
whether a plan file names the open system (false for a system never saved), so a front end can open
the plan without asking. Plan-only writes (code nodes,
packages, and the flow writes `AddFlowStep`, `EditFlowStep`, `MoveFlowStep` and
`RemoveFlowStep`) throw `DomainRuleException` with no plan open. `MoveBuildUnits` takes a list of
`BuildUnitRef`s and a target component, with or without a plan: build units already in the target
are skipped, and any other refusal throws and moves none. `BuildUnitMoveTargetsFor` reads a
refused reason (or none) per component for those build units, from the snapshot, so it's safe off
the UI thread. `FindRequest.Kinds` limits `Find` to some kinds of item; null finds every kind. `MoveCodeNode` takes the new parent
as a `CodeBoxRef`, a node or an owner's top in any build unit or external package, and whether to
remove the build-unit links it leaves unused. A flow step is named in a plan by
`PlanItemRef.ForFlowStep` (kind `ItemKind.FlowStep`, with its `StepKey`). `Plans`, `OpenPlanId`,
`PlanChanges` and `PlanningHelpFor` are reads; `StartPlan`, `EditPlan`, `DeletePlan`,
`RevertPlanItem` and `DiscardUnsavedChanges` (drops pending changes and re-reads the folder) are
writes; `PlanChanges` gives the change tree as `PlanChangeDto`s, where `IsOwnChange` says whether
the plan changed the entry itself, rather than only holding changes; `OpenPlan` and `ClosePlan` are session writes that change nothing on disk.

Plans are named by `PlanRef` (their file place: a file name in the plans folder, or a full path),
not their ID; `OpenPlanId` remains for display, beside `OpenPlanRef`. `OpenPlanFile`, `SavePlanAs`
and `ISystemSessions.CopyPlan` take file paths. `PlanFileFormat.FileFor` is the shared rule for a
place given as a folder or a `.vap` path: a `.vap` path is that file, anything else is a folder
holding `<id>.vap`.

`SetCodeArtifactsPlace` and `DeleteMachineCodeArtifacts` are writes; `CodeArtifactsFolderHolds` and
`PendingCodeArtifactsMove` are reads. `Save` takes a `CodeArtifactsCarryOver` (default `Leave`): what
happens to the code artifacts in the old place when it changed. `SystemDto` says where they're saved
(`CodeArtifacts`, `CodeArtifactsFolder`), the folder to offer for This machine only
(`ProposedCodeArtifactsFolder`) and whether there are none yet (`HasNoCodeArtifacts`).

Package groups have their own writes: `AddPackageGroup`, `EditPackageGroup`,
`RemovePackageGroup` and `MovePackagesToGroup`. `RemoveItems` removes several items as one change;
it throws naming the ones a rule refused, after removing the rest.

Plan comments have their own reads and writes. `Threads`, `Thread` and `ThreadsOn` are reads, safe
from any thread. `StartThread`, `Reply`, `EditNote` and `RemoveNote` are writes returning `Task`
that never take the edit lock and never throw `EditLockedException`; they never add unsaved work,
and they raise `NotesChanged`, not `Changed`. Threads name their items with `PlanItemRef` (as the
plan shows them) and lines with `NoteLineRef`. `ThreadList` is the read behind the desktop's
comments list: the same threads as `Threads` with no filter (empty with no plan open), each as a
`ListedThreadDto` that also names its found targets (`NamedTargetDto`: the node's name, or a line's
two ends), names the scope of an inside comment (`InsideName`), and says which view it shows in
(`ShowsIn`, a `ThreadViewRef`): its first found target's parent (a line's ends' nearest shared
parent, a flow step's member, the level a region is drawn on), the inside scope, or the world view. Safe from any thread.

`INoteAuthorFinder` is the one interface here that apps implement and Core calls: each app passes
its own to `AddVizArchitectCore` (through `VizArchitectCoreOptions.NoteAuthorFinder`), and Core asks
it who writes that app's notes.

`IMachineSettings` holds this machine's code editor pick and change list view mode: `CodeEditor`,
`HasShownEditorHint` and `ChangeListViewMode` (null when none was picked) are reads;
`SetCodeEditor`, `MarkEditorHintShown` and `SetChangeListViewMode` are writes returning `Task`. It
also lists every code artifacts folder this machine keeps (`CodeArtifactsFolders`, a read) and
deletes one (`DeleteCodeArtifacts`, a write that may throw `EditLockedException`). It needs no open
system.

To add an action, add one method to `IOpenSystem` with its exceptions documented. Then implement it
in Core's `OpenSystemApi`, and add it to the app's test fake (`FakeOpenSystem`).

## Failures are exceptions from Domain.Common, documented on each member

A broken rule throws `DomainRuleException`, and a folder that can't be read throws
`SystemFolderException`. Both come from `VizArchitect.Domain.Common`, with a message written for
the user. Disk problems let `IOException` and `UnauthorizedAccessException` through. Every member
lists the exceptions it throws in `<exception>` tags (`IOpenSystem.cs`, `ISystemSessions.cs`).
`CodeMapFor` and `MethodFlowFor` throw `DomainRuleException` for a `DiffsOnly` read with no plan
open, and `CodeMapFor` for an `OpenDiffs` read. Starting, editing, saving as or copying a plan into the plans folder throws `DomainRuleException` when a
plan there has the same ID, and `CopyPlan` throws it when a file is already at the target and it
wasn't asked to overwrite.

## The change event carries only what screens need

`IOpenSystem.Changed` is raised after every edit, save and code location change.
`OpenSystemChangedEventArgs.IdChange` is non-null only when an item's ID changed. It says the
item's kind (component, build unit, system or external system) and, for a build unit, its component, so screens can keep that item's box where it was.
`OpenSystemChangedEventArgs.Summary` (a `ChangeSummaryDto`) says what the change just did
(action, item kind, names, count, target, the open plan's ID and title, refused count), for
screens to confirm it; it's null for events no user action caused.
It carries nothing else about the change; screens re-read `Current` for everything they show.
`Changed` is also raised when the edit lock's holder changes, so screens re-read `EditLock` and
`CanEdit`. `FolderChanged` is raised after Core reads the system again because another app saved
to its folder, just after `Changed`; both are raised on the thread that opened the system
(posted to its `SynchronizationContext`), whichever thread made the write. With no
`SynchronizationContext` (the CLI, tests), they're raised on the writing thread.
`NotesChanged` is raised after a note write and when another app's notes are read; screens re-read
the threads.

## Testing

- The module has no logic and no tests of its own.
- Core's implementation is unit tested in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/`
  (`OpenSystemApiTests.cs`, `SystemSessionsApiTests.cs`, `SystemMapperTests.cs`). How
  `AddVizArchitectCore` wires the settings file is integration tested in
  `tests/Core/VizArchitect.Core.IntegrationTests/ApiAdapters/AddVizArchitectCoreTests.cs`.
- Front ends test against fakes of the interfaces: `FakeSystemSessions`, `FakeOpenSystem` and
  `FakeMachineSettings` in `tests/Apps/VizArchitect.App.Fakes/`, used by the desktop's and the command-line app's tests.
  `FakeOpenSystem.LockBy(holder, since)` makes another app hold the edit lock (writes then throw
  `EditLockedException`), and `RaiseFolderChanged(system)` acts out another app's save. They keep a `SystemDto` in memory without
  Core's rules; a test scripts a rule failure with `FakeOpenSystem.FailNextWith(message)`.
  `FakeOpenSystem` also answers scripted `CodeMapDto`s per scope (`ScriptCodeMap`, or
  `AnswerCodeMap` for answers that depend on the request, which is how tests answer an `OpenDiffs`
  read, with `OpenedDiffs`; `CodeMapRequests` keeps each request), records `GenerateCode` calls, and can
  hold a run open (`GenerateGate`) or give a build unit a "code not found" reason
  (`FailGenerateWith`). Its scripted boxes can carry a `Spot`. It answers scripted
  `MethodFlowDto`s per member (`ScriptMethodFlow`, or `AnswerMethodFlow`), keeps the
  `MethodFlowRequests` it was asked, and records flow writes in `PlanWrites` like other plan writes.
  Under a plan, its boxes' `DiffMarks` are built from `OutsideDiffs…`, `OutsidePrimaryDiffs…`,
  `OutsideDiffsLessRemoved…` and `OutsidePrimaryDiffsLessRemoved…` (code boxes, flow paths,
  systems), and its lines' `IsWhollyRemoved` from `WhollyRemovedLines`.
  It answers `CodeMoveCheckFor` from `ScriptMoveCheck` (keeping the checks asked in `MoveChecks`)
  and `CodeMoveTargetsFor` from `ScriptMoveTargets`.
  `FakeOpenSystem` keeps threads in memory, records note writes (`NoteWrites`), and
  `RaiseNotesChanged(threads)` acts out the other app's note.
