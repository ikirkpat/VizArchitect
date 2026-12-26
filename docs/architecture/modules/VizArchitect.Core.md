# VizArchitect.Core Development Conventions

Applies on top of [Code Style](../../conventions/code-style.md), [C# Code
Style](../../conventions/csharp-code-style.md) and [Service
Architecture](../../conventions/service-architecture.md) — those still govern general C# style and
the rules for adding projects. This doc covers what's specific to `VizArchitect.Core`
(`src/Core/VizArchitect.Core`), the product logic shared by every front end: systems, their
components and the components' build units, the domain rules they must follow, unsaved work held
until File → Save, reading and writing the system folder, and this machine's code location settings.
It has no screen code; its front ends are `VizArchitect.App.Desktop` and `VizArchitect.App.Cli`, each running its own copy. It implements
[VizArchitect.Core.Api](VizArchitect.Core.Api.md), which is what front ends call; front ends
reference Core only for `AddVizArchitectCore`. The value types and errors it shares with front ends
are in [VizArchitect.Domain.Common](VizArchitect.Domain.Common.md). Why it's a separate
module is in [design note D4](../../product/design-notes.md#d4-vizarchitectcore-module) and
[decision
D1](../../../specs/001-initialize-system-components/architecture/decisions/projects-to-create/question.md).

The project file (`VizArchitect.Core.csproj`) references `VizArchitect.Core.Api`,
`VizArchitect.Domain.Common`, [`VizArchitect.CodePort`](VizArchitect.CodePort.md) (for
`ICodeAdapter`) and the `Microsoft.Extensions.DependencyInjection.Abstractions` NuGet
package (external, for `AddVizArchitectCore`). .NET 10, nullable and implicit usings come from the
repo's `Directory.Build.props`. JSON is done with the built-in `System.Text.Json`.

## Project layout

- **`ApiAdapters/`** — the `VizArchitect.Core.Api` implementation and registration (namespace
  `VizArchitect.Core.ApiAdapters`, kept apart from the Api's own namespace): `SystemSessionsApi`,
  `OpenSystemApi` (builds change classes and calls `OpenSystem.Apply`, maps to DTOs, and turns
  `Changed` into the Api's event with an `ItemIdChange`), `ReadSnapshot` (the unchanging copy of
  the state that `CodeMapFor`, `LinkTargetsFor`, `Find`, `MethodFlowFor`, `CodeMoveCheckFor` and `CodeMoveTargetsFor` read: the shown system, the planned
  view, the build units marked new, the code location, and a lazy `CodeIndex` and `CodeSpotFinder`;
  it also holds the plans list and folder path behind `Current`, `Plans` and `PlanChanges`;
  `OpenSystemApi` takes a new one inside each write, so those reads are safe from any thread;
  `OpenSystemApi` also keeps the last `CodeMoveCheckFor` answer (a `MovePreparation`, with the
  snapshot it read), and `MoveCodeNode` reuses it when it's for the same move and that snapshot is
  still the current one, and otherwise works the move out itself; the write still goes through
  `OpenSystem.Apply`, which has the final word; its move members are in the partial file
  `OpenSystemApi.CodeMoves.cs`; the region reads and writes are in `OpenSystemApi.Regions.cs`, and
  `RegionTargetsFor`, `MoveToRegionCheckFor`, `SurroundCheckFor`, `RegionRemovalCheckFor` and
  `PlacementsDroppedByMove` read the snapshot too), `SystemMapper`, `RegionMapper`, `MachineSettingsApi`
  (`IMachineSettings` over `ICodeEditorSettings` and `MachineCodeArtifacts`),
  `ServiceCollectionExtensions.AddVizArchitectCore` and `VizArchitectCoreOptions` (with
  `DefaultCodeLocationSettingsFilePath()`, the settings file both apps use, the optional
  `CodeEditorSettingsFilePath` (when unset, `CodeEditorSettingsFilePathInUse()` puts
  `code-editor.json` beside the code location settings file), `DefaultCodeEditorSettingsFilePath()`,
  and `FrontEnd`, which app Core runs in). `OpenSystemApi` and `SystemSessionsApi` take an
  `IDiskProbe` as a constructor parameter (DI passes the registered one). Depends on
  everything else in the module; nothing else depends on it. `OpenSystemApi.ApplyEdit` sends an
  edit to the plan when one is open, and a planned code node takes its key and
  shown name from the language's planning help (`PlanningHelpFinder.KeyFor`, `NameFor`) (an edit
  asks for them only when it changes the node's name, kind label or details; otherwise it keeps
  them), and a
  planned flow step's key is `plan-` and 8 hex characters; `PlanMapper` maps plans and the change tree; `SystemMapper`
  and `CodeMapMapper` fill `PlanStatus`, and `CodeMapMapper` gives each code box its node's
  `Description` and `Details`; `FlowMapper` maps a method flow to its DTOs.
  `ThreadMapper` (public static) maps threads to their DTOs and back, naming a build unit shown as
  a code box as its build unit (through `PlanMapper.ToDomain`); `ReadSnapshot` also keeps the open
  plan's threads (resolved lazily), so the thread reads are safe from any thread;
  `VizArchitectCoreOptions.NoteAuthorFinder` is the app's `INoteAuthorFinder`.
- **`Systems/`** — the domain model: `SoftwareSystem`, `Component`, `BuildUnit` and `ItemName`,
  plus `ExternalSystem` (a system the open system talks to, held in
  `SoftwareSystem.ExternalSystems`, with its members in the partial file
  `SoftwareSystem.ExternalSystems.cs`), and `Integration` and `LinkEnd` (a link between two build
  units in one component, or between two systems; each end names a build unit or a system, and all
  are held in `SoftwareSystem.Integrations`) and `LinkTargets` / `LinkVerdict` (what a link being drawn can
  reach). `SoftwareSystem`'s link members are in a partial file, `SoftwareSystem.Integrations.cs`.
  For plans, `CodeNode` has `Description` and `Details`, and `SoftwareSystem` has `Plans`, `Copy`,
  `MarkRemoved`, the `Planned…` code, package and code-link methods, and the build unit moves:
  `MovesNeeded` (leaves out build units already in the target), `MoveRefusalFor` (the one rule
  check) and `MoveBuildUnits`, which moves each with `MoveBuildUnit`, re-pointing its links, code
  links and package group home levels.
  `BuildUnitCode` is a build unit's generated contents (last generated time, "code not found"
  reason, `CodeNode`s and the code links that start in it); `CodeSpot` (a node's file inside the
  code location and line) is held on `CodeNode`; `ExternalPackage` (held in
  `SoftwareSystem.ExternalPackages`, and which, in a plan's shown copy only, can hold code links
  that start in code moved into it, `Links`), `CodeOwner` and `BuildUnitKey` go with it, and the code
  members are in the partial file `SoftwareSystem.Code.cs`. `NaturalGroupings` gives how each
  build unit's language groups its code (by namespace when the language isn't known), and
  `StartingGrouping` the grouping a system's map starts in (the languages' own when they all
  agree, by namespace otherwise). `BuildUnitCode.NodeOf` and `ExternalPackage.NodeOf` find a code node by key
  through a lookup each builds the first time it's asked (thread-safe; the first node with a key
  wins, through `CodeNodeLookup.FirstByKey`), since neither changes once built. `SoftwareSystem`
  keeps an `OwnerCodeLookup` (build unit code by `CodeOwner`, packages by key) for `CodeNodeOf` and
  `CodeNodesOf`, built on first use. Every write to its components or packages goes through its
  private `PutComponent`, `AppendComponent`, `RemoveComponentAt`, `PutPackage`, `AppendPackage` or
  `ReplacePackages`, which drop that lookup, so a new write must use them too; `Copy` and
  `Snapshot` start without one. `LinkEnd` can also name a code node
  (`ForCode`). `MethodFlow`, `FlowStep` and `FlowBranch` are a member's flow, held on its
  `CodeNode.Flow`, and `BuildUnitCode.HasFlows` says whether its code was read since flows were;
  the flow members are in the partial file `SoftwareSystem.Flows.cs` (`FlowOf`, `FlowStepOf`,
  `PlaceOfFlowStep`, and the plan-only `AddPlannedFlowStep`, `EditPlannedFlowStep`,
  `MovePlannedFlowStep`, `RemovePlannedFlowStep`, which place a step by a `FlowStepPlace`).
  `PackageGroup` (ID, name, description, package names, home level: a `MapLevelKey`) is held in
  `SoftwareSystem.PackageGroups`, with its members in the partial file
  `SoftwareSystem.PackageGroups.cs` (`AddPackageGroup`, `EditPackageGroup`, `RemovePackageGroup`,
  `MovePackagesToGroup`, `PrunePackageGroups`, `GroupOfPackage`); `CodeOwner.ForPackageGroup`
  names a group's box.
  `MapLevelKey` names one level of the map: the world, the system, a component's, or an owner's or
  code node's. `Region` (ID, name, description, `RegionShape`, whether it's hollow, `RegionColor`, home level,
  the region it's nested in, the one in its middle, its order as a sub-region, its `PlacedNode`s and
  a `RegionArrangement` per level) is held in `SoftwareSystem.Regions`. Its members are in partial files:
  `SoftwareSystem.Regions.cs` (add, and the read side), `.RegionEdits.cs`, `.RegionMoves.cs`
  (`WhatMoveDrops`, `MoveToRegion`), `.RegionArrangements.cs` (arrange and reset), `.RegionLayers.cs`
  (onions), `.SubRegions.cs`, `.PlannedRegions.cs` (a plan's shown copy) and `.RegionFollowing.cs`
  (keeps placements and levels right when items are renamed, moved or removed). `RegionNesting` answers
  which region is in which, `RegionSurrounding` which is in which middle, `RegionDivision` works out the
  order and shares of sub-regions, and `RegionPastelPicker` picks a new region's color. `CodeOwner` and
  `LinkEnd` also name a region (`ForRegion`).
  `BuildUnitDependencies` counts, per pair of build units, the links that make one depend on the
  other (saved "package reference" links between build units, and code links that cross build
  units). `WithMove` gives the counts after a code item's move; from them it finds a loop and the
  links the move needs or leaves unused. `CodeMoveVerdictFor` (in the partial file
  `SoftwareSystem.CodeMoves.cs`, with `MovePlannedCodeNode`) is the one place a code item's move is
  judged: the move itself, `PlannedCodeMoveTargetsFor` (every target at once, like
  `PlannedCodeLinkTargetsFor`) and the API's checks all ask it. `LinkPaths.Find` is the path
  finder the saved-link loop check and the build-unit loop share.
  `Systems/Integrations/` holds the built-in integration catalog (`IntegrationCatalog.BuiltIn`,
  `SourceIntegrationPoint`, `TargetIntegrationPoint`, `IntegrationPattern`, `IntegrationPair`,
  `PatternPair`), with the `package reference` pattern between build units (its "package" point
  is on external packages too), the `calls out to` pattern between systems, `calls`, `inherits` and
  `implements` between types and members, `references`, which joins any code item to another or to
  a build unit or package, and `references code in`, which joins components; the last two are only
  ever drawn when links roll up. The "depends on" and "results in calls to" patterns join two regions; `RollUpFor` gives
  "depends on" whenever an end is a region. The catalog allows the roll-up points ("referrer", "referenced",
  "package") on package groups too. Each pattern has an
  `Origin` (`Explicit`, or `RollUpOnly` for `references`), `DoesNeedCodeEnd`, and `RollsUpInto`,
  the pattern its links roll up into (calls, inherits, implements → references → package
  reference → references code in). `RollUpFor` climbs that chain to the first pattern that `CanJoin` two kinds of box,
  and `StepBelow` gives the pattern just below a line's for its breakdown; the catalog refuses a
  roll-up chain that loops when it's made. `SourcePointsOn` leaves out points only roll-up-only
  patterns use. It's fixed in code and never saved, and links refer to its entries by ID. Every
  domain rule lives here. It uses `ItemId`, `CodePath` and `DomainRuleException` from
  `VizArchitect.Domain.Common`, and depends on nothing else in the module.
- **`Editing/`** — the open system and its unsaved work. `SystemSessions` starts a system, or opens one
  by its system file (turning it into its folder with `ISystemFolderStore.FolderOf`), and hands back
  an `OpenSystem`, which is keyed by the folder from then on (`SystemFileIn` finds a folder's
  system file); `OpenSystem` holds the system with every change applied plus the
  list of pending changes, and saves them. `WriteGate` (`OpenSystem.Writes`) lets one write to it
  run at a time, from any thread. `ISystemChange` is here too, and
  `SystemChangedEventArgs`, which `OpenSystem.Changed` raises with the change just applied.
  `EditLock` takes, refreshes (a 30-second heartbeat while it protects unsaved work or a
  generation run, through the `IHeartbeat` port, `PeriodicHeartbeat` in production), lets go of
  and breaks the system's edit lock, and says whether another live app holds it; `Editor` names
  who holds it and `IClock` (`SystemClock`) tells the time. `OpenSystem` is opened as an editor
  (the desktop, a session or a one-off command), takes the lock on its first change (re-reading
  the folder first if it changed since it was read), lets go on `Save` and
  `Close` (except for a session, which keeps it until it ends), and reloads on outside changes when it has no unsaved work. Its ports come in one
  `OpenSystemPorts` record. The ports also carry the `PlanningHelpFinder` (`PlanningHelp`, null for
  none), which `OpenSystem` turns into the `SignatureRule` it builds `PlannedView` with. `SystemSessions` also starts and ends edit sessions, and reads a
  folder steadily (`LoadSteady`: again if its stamp moved while reading). `OpenSystem` also holds
  `OpenPlanId` (session state, never saved), `OpenPlan`, `OpenPlanFile` (attaches a plan file from
  anywhere), `SavePlanAs` (saves all unsaved work, moving the open plan to a new file through
  `MovePlanChange`; the old file stays), `ClosePlan`, `DiscardUnsavedChanges`
  (clears pending changes, reloads, lets go of the lock) and `PlannedView`, rebuilt on every
  `Changed` and reload. `SystemSessions.CopyPlan` copies a plan file with no system open and no
  edit lock. `PlanNotes`, held by `OpenSystem` (`Notes`), writes the open plan's threads (start,
  reply, edit, remove) straight away through `IPlanNoteStore`, holds them in memory for a plan
  never saved until `Save` writes them (`Flush`), carries them to a plan's new file after Save As
  or an ID rename (`CarryOver`), rereads them when the plan file is touched (`Reread`), and raises
  `NotesChanged`. `OpenSystem` remembers the open plan file's plan part (the file without its
  threads) and skips the reload when only its threads changed. `CodeArtifactsPlaces` works out a
  system's `SystemPlaces` from its choice and this machine's list, picking and recording a default
  folder when there's none; `MachineCodeArtifacts` lists every folder this machine keeps
  (`MachineCodeArtifactsEntry`) and deletes one under its system's edit lock.
- **`Planning/`** — plans. `Plan` (ID, title, description, links, created and updated times,
  entries) is held in `SoftwareSystem.Plans` (partial file `SoftwareSystem.Plans.cs`), keyed by its
  `PlanPlace`: where a plan's file is, either the plans folder plus a file name or a full path.
  It's the plan's key. `PlanEntry`
  (one record per item kind: `ComponentEntry`, `BuildUnitEntry`, `ExternalSystemEntry`,
  `SystemDetailsEntry`, `ExternalPackageEntry`, `CodeNodeEntry`, `LinkEntry`, `FlowStepEntry`,
  `PackageGroupEntry`, `PackageMembershipEntry`, `RegionEntry`, `RegionPlacementEntry`) is `Added`, `Removed` or `Changed` for one
  `PlanItemRef`, the item as the actual state names it. A membership entry is one package name's
  group (null for none). It belongs only to the group the package is in now: that group is
  modified, reverting it takes the entry back, and the change list shows it there. A package in
  no group is listed under the system. The group a package left isn't changed by it.
  A `RegionEntry` holds a region's arrangements as `arrangement.<part>.<level>` fields (`RegionFields`,
  `MapLevelText`), and a `RegionPlacementEntry` holds one placed node's region (null for none); those are
  applied last. `PlanEditor.Regions.cs` folds region edits. A sub-region's place is saved in its entry but
  is never a change: `PlannedSystem` leaves it out of statuses and `ChangedPlaces`.
  `PlanEditor.Fold` turns an edit made under a plan into that item's entry. For a flow step it
  also follows the "calls" links (`FollowCallsLinks`, with a `FlowUseCount` per used member, before
  and after): a method's first use of a member adds a "calls" `LinkEntry`, and dropping its last
  use adds one that removes it (a link the plan itself added or removed just loses that entry);
  reverting a step (`RevertPlanItemChange`) checks both again. A code item's move to another
  owner is its `CodeNodeEntry` with the owner fields (`ownerComponentId`, `ownerBuildUnitId`,
  `ownerPackage`) beside `parent`; applying it records the new place of the item and everything
  inside it in `ShownPlaces`. The "package reference" links a move adds or removes are `LinkEntry`s
  tagged with the moved item (`follows…` fields, `FollowMoveLinks`); folding the move back to the
  actual state, or reverting it (`RevertPlanItemChange`), drops them. A code link with no entry
  whose ends moved is "moved", and the old owner is "modified" as well as the new one.
  What follows a removal or a signature change is never saved: `PlannedSystem` works it out
  (`ChangeFollowers`, built once per planned system) from the entries and the shown system. A link
  is removed when anything at either end's chain is removed (its source's, as before, or its
  target's), and a flow step when its used member or anything holding it is; the item's own entry
  wins, so an added link or step stays new. A member's `Changed` entry is a signature change when
  `SignatureRule` finds `id`, `name`, `kindLabel`, or a `detail.` field the member's language help
  marks `IsSignature` (a package's code has none); then every link ending at the member, each such
  link's source (the caller) and each flow step using the member is "modified", unless it's new or
  removed. Followers ripple "modified" up like any change, but aren't entries: the change tree
  doesn't list them, and they go when their cause is reverted or edited back to the code (an edit
  that clears a detail the actual item doesn't have is no change, so it drops the field)
  ([decision D1](../../../specs/027-links-follow-changes/architecture/decisions/follow-marks/question.md),
  [decision D2](../../../specs/027-links-follow-changes/architecture/decisions/signature-fields/question.md)). A member a plan adds gets an empty
  method flow on the plan's shown copy, so steps can be planned in it. `OverlayMerge.Build`
  copies the actual state and applies the entries through `SoftwareSystem`'s methods by `Rank`
  (removals marked, not deleted; then renames and moves; then edits; then additions; parents
  first); an entry a rule refuses is tried again, in rounds, once the others are in (so a code item
  can move into a namespace the plan adds). It flags any entry whose item is gone, that a rule
  still refuses, or whose added item the code
  now has (`AlreadyInCodeReason`: the same key, or, for a code node, one of the same kind and shown
  name under the same parent, since a planned key can't always guess the language's). The result is a `PlannedSystem` (given
  an optional `SignatureRule`, `NamesOnly` by default: only the open plan's view reads statuses, so
  only `OpenSystem` passes the language help): the shown system, `StatusOf`
  (a `PlanStatusSet`, with ripple-up and the flag's problem; remembered per item, since a planned
  view never changes once built), `Flags`, `EntriesInside` and
  `ChangeTree` (`PlanChangeTree`, which follows the map; each node says whether the plan changed it
  itself (`IsOwnChange`: its own entry, a flag, a link a move took along, or a type with a member
  that has its own entry, flow steps not counted)). `PlanningHelpFinder` picks a build
  unit's `ICodePlanningHelp` by adapter ID, or plain help. `SignatureRule` uses it to tell a member's
  signature fields from the rest. `DiffFocus` works out which boxes
  stay under Diffs Only: diff boxes (any plan status but unchanged, flagged included), boxes a
  line the plan changes joins to one in either direction (a rolled-up line counts when any link
  it stands for changed), and boxes holding those (an expanded box's
  children; a flow node's ancestors). It also works out the primary kept set for Primarily Nodes
  (the same, except that a changed line from a diff box doesn't keep its unchanged target), and
  both sets again without removed items for Show Removed (a removed box isn't a diff, and a line
  wholly removed or touching a removed box isn't a changed line). It's a pure function over a built `CodeMap`,
  `MethodFlowTree` or the world, giving a `DiffFocusResult` (the keys outside each of the four kept
  sets, and of today's kept ones, those with an outside neighbor; `MarksOf` gives a key's
  `DiffMarksDto`). `OpenSystemApi` runs it on every map read while a plan is open
  (`SystemMapper` for the world); the mappers set the marks, and a `DiffsOnly` request leaves the
  outside boxes and their lines out, refused with no plan open. `DiffOpening` opens the diff
  boxes for an `OpenDiffs` read: it builds the map, opens every closed box that has contents and a
  diff status (`DiffFocus.IsDiff`) and, with starting boxes, holds something `ConnectionTrace`
  reached (telling it which items are diffs from `PlannedSystem.StatusOf`), and builds again until none is left, giving the last map, the boxes it opened,
  and the boxes on it that hold a reached item (`DiffOpeningResult.CallStack`). Depends on `Systems/` and `VizArchitect.CodePort`.
- **`Planning/Feedback/`** — plan comments. `PlanThreads` (immutable; its rules throw
  `DomainRuleException`: blank text, no such thread or note, not your note; `Start` makes the thread
  and note IDs), `NoteThread`, `Note`, `NoteAuthor`, `ThreadPlace`, `NoteTarget`, `NoteLine`;
  `ThreadResolver` finds each target in a snapshot's planned view and `CodeIndex` (a line by its
  two ends and a link that rolls up to its pattern), and `Normalized` names each code node by its
  kind in the code, so every app's refs match; `ThreadsOnView` and `ThreadFilters` pick threads
  for a view or a filter; `ThreadShownPlace` works out the view a thread shows in, for
  `ListedThreadDto.ShowsIn`, and `ThreadMapper.ListedOf` names targets with `PlanItemNames`. Depends on `Planning/` and `CodeMaps/`' `CodeIndex`.
- **`Editing/Changes/`** — one class per kind of change (`AddComponentChange`,
  `EditComponentChange`, `RemoveComponentChange`, `AddBuildUnitChange`, `EditBuildUnitChange`,
  `RemoveBuildUnitChange`, `AddExternalSystemChange`, `EditExternalSystemChange`,
  `RemoveExternalSystemChange`, `AddIntegrationChange`, `RemoveIntegrationChange`,
  `EditSystemDetailsChange`, `SetSharedCodeLocationChange`, `SetCodeArtifactsPlaceChange`, `GenerateCodeChange`,
  `CreateSystemChange`, and for plans `StartPlanChange`, `EditPlanChange`,
  `DeletePlanChange`, `SetPlanEntryChange`, `RevertPlanItemChange`, each writing
  `ItemRef.ForPlan(id)`, and for package groups `AddPackageGroupChange`, `EditPackageGroupChange`,
  `RemovePackageGroupChange`, `MovePackagesToGroupChange`, for regions `AddRegionChange`, `EditRegionChange`,
  `RemoveRegionChange`, `MoveToRegionChange`, `ArrangeRegionsChange`, `ResetRegionsChange`,
  `SurroundRegionChange`, `AddSubRegionChange`, `MakeSubRegionChange`, `MoveSubRegionChange` and
  `ShareRegionEquallyChange` (all built on `RegionChange`), plus `RemoveItemsChange`, and
  `MoveBuildUnitsChange`, which moves build units to another component in the actual state), with `GenerateCodeChange`'s inputs
  (`ReadOutcome`, `PlannedBuildUnit`) and helpers (`PackageMerge`, `CodeFileRefs`).
- **`Generating/`** — reading build units' code through language adapters. `CodeGeneration`
  runs one generation (or a Refresh All) with a generation limit (the caller's, or
  `IGenerationSettings`'s): `GenerationRun` reads the requested build units, then every build unit
  their code uses that has never been generated, each at most once, adding missing ones with
  `BuildUnitNaming`, and applies the whole run as one `GenerateCodeChange`. It queues the requested
  build units in order and starts each read through `ReadPool`, which runs at most the limit at
  once through the `ICodeReads` port. `GenerationRun` keeps its reads by adapter and full path, so
  each project is read, counted and given a `Finished` report once. It maps finished reads in queue order (`ReadInQueueOrder`), never in the order
  they finish, so planned build units, chained ones and the package merge (`RunPackages`) come out
  as they would reading one after another. When a read reports `ProjectsFound`, `OnProjectsFound`
  starts, right away, the reads the ownership rule below would chain. Nothing waits on another
  read, so loops finish. If the run throws, `ReadPool.CancelAll` cancels every read still going
  through the adapters' `CancellationToken`, and `WhenIdle` waits for them to stop.
  `TaskCodeReads`, the `ICodeReads` implementation, runs each read on `Task.Run` and turns an
  exception into that build unit's problem. A linked
  project is matched to an existing or planned build unit by comparing `ProjectOf` of the reported
  path (by the reading adapter) with `ProjectOf` of each build unit's code path (by its own
  adapter, or the path itself when it has none). `ReadMapping`
  turns an adapter's result into Core's nodes and links (one per pair, through a set), and
  `RunPackages` merges a run's packages.
  It uses every `ICodeAdapter` (from `VizArchitect.CodePort`) registered in DI and never a specific
  one. `GenerationRun` hands each adapter read a `BuildUnitProgress`, which adds the build unit's
  name, the read's number in the run, and `RunCounts`' done and total right then (the total rises
  when a build unit is added), passes every report on to the caller's
  `IProgress<GenerationProgressDto>` under the run's report lock (`RunCounts.ReportLock`), one at a
  time whichever read made it, and sends a `Finished` report when the read ends.
  `CodeLocationPaths.Inside(codeLocation, fullPath)` turns a full path into one inside the code
  location, shared by `GenerationRun` and `ReadMapping`.
- **`CodeMaps/`** — working out what one code level of the map shows (and, for the System level,
  `CodeScope.ForSystem`: a box per component and every code link between two components' build
  units rolled up into a "references code in" line between them; packages aren't shown). `CodeMapBuilder` turns a
  scope, the expanded boxes and the external-packages, platform-libraries and other-build-units
  choices (other build units and the links to and from them are left out below a build unit when
  hidden; the component level always shows them) into boxes and
  lines: children in
  the request's grouping, other build units and packages closed (or holding only their touched
  nodes once expanded, each closed until it's expanded too), links between
  their own two nodes as one line per pattern with a count, links with an end inside a closed box
  rolled up to the nearest shown boxes, under the pattern `IntegrationCatalog.RollUpFor` picks for
  the two boxes' kinds, one line per pair and pattern with a count and a nested breakdown (a plain
  line, with no pattern, only when no pattern in the chain fits); on a component's level, the saved
  links between build units with an end in it, going out or coming in, with the rolled-up lines of the same boxes and pattern merged
  into them (`LineTally`, on every such saved line; it marks a line `IsWhollyRemoved` when every
  link it stands for, and its saved link, is removed, which leaves its plan status as it is) and a missing-reference mark on a rolled-up line
  between build units that no saved link shares; boxes at the edge for far ends (a member
  or a nested type shown as the outermost type holding it, or a member's file in a language
  without types, with the far end inside each holding box that's expanded), each shown in its context: an edge node
  of the scope's own build unit inside the namespaces or folders holding it, inside its build
  unit's box, and every build unit from outside the scope inside a box for its component
  (`CodeOwner.ForComponent`, `ComponentKindLabel`). Those context boxes (`CodeMapBox.IsContext`)
  start open and close when the query lists them in `Collapsed`; a line into a collapsed one ends
  at it. Packages stay on their own, each type box's base types (the
  names its inherits and implements links point to, from `CodeIndex.BaseTypeLinksOf`, shown
  whether or not their packages are), mismatches and the breadcrumb path. Packages go inside a box for their package group
  (`InPackageGroupBoxes`), closed unless the query lists it in `Expanded`; a line into a package
  inside a closed group ends at the group, under the pattern `RollUpFor` picks for
  `ItemKind.PackageGroup`. A group with no shown package isn't shown, except an empty group on its
  home scope. With `ShowsRegions`, `RegionPlacer` picks the regions a level shows (`RegionLevels` says which
  level that is), moves placed boxes into them, and names the closed region a line ends at; each
  region's box carries a `RegionLook`. `CodeMapBuilder` (partial file `CodeMapBuilder.Regions.cs`) also
  builds the world and an opened region. `CodeIndex` indexes nodes, links by the build unit or package at each end,
  and each node's ancestors, for it; each `ReadSnapshot` keeps one. `CodeMapBuilder` remembers
  each line end's deepest shown box for one build. Read only; it changes nothing, and never reads the disk.
  `CodeIndex.LinksAt` gives the code links at a node, either end. `ConnectionTrace` finds the items
  reached from starting boxes: each box's item and the nodes inside it, then the items on branches
  from them, following code links node to node and links between build units
  (`SoftwareSystem.AllLinks`) build unit to build unit, one way per branch (down, source to target,
  or up), any number of steps, each branch cut after its last diff item (an `isDiff` function the
  caller gives); `ReachedItems.Holds` says whether a map box is or holds one. Read only.
  Each code node's box carries the node's description and details (`CodeMapBox.Description`,
  `Details`), so the apps start an edit from them.
- **`CodeSpots/`** — `CodeSpotFinder` fills each box of a worked-out code map with its spot (`WithSpots`),
  or a problem (`NoCodeLocationProblem`, `CodeNotFoundProblemFormat`, which names the missing path,
  `RefreshNeededProblem`), or none when the box has nothing to open. It takes the `CodeIndex`
  it's given (or builds its own) and reads the disk only through `IDiskProbe`.
  `OpenSystemApi.CodeMapFor` calls it right after `CodeMapBuilder`; each `ReadSnapshot` keeps one
  finder, sharing the snapshot's `CodeIndex`. Read only.
- **`Flows/`** — working out a method flow for `MethodFlowFor` (asked as a `MethodFlowQuery`).
  `MethodFlowBuilder` expands every used member with a flow (no depth limit), draws an arrow back
  to a member already on the path, leaves external members as leaves, turns an interface or
  overridable use into a decision over its implementations (`ImplementationFinder`, through
  `CodeIndex`'s inherits and implements links and shown names), leaves out platform libraries
  unless shown, starts each used member below the top with its own flow closed, unless it's in
  `Opened` or `OpensUsedMembers` is set (passed inner functions still show), builds nothing under
  a closed node or a collapsed path, and groups runs of uses of one type into
  class boxes (`ClassBoxRuns`, `FlowClassBox`; none for the scoped member's own type). It refuses a
  member that isn't there, has no flow, or whose build unit was read before flows were
  (`NoSuchMemberReason`, `NoFlowReason`, `NotRefreshedReason`). The result is a `MethodFlowTree` of
  `FlowTreeNode`s and `FlowTreeBranch`es; each node gets a path and a copy key (`FlowCopyKeys`).
  `FlowUses` counts a flow's uses of a member, for plans. Read only; it changes nothing and never
  reads the disk.
- **`Finding/`** — View → Find. `ItemFinder.Find` walks the system's components, build units and
  their code (in the request's grouping, through `CodeIndex`; external packages aren't searched),
  only of the kinds asked for when it's given any (a search for components only doesn't walk
  build units' code), for names that have the search text in them, ignoring case, and gives at most
  `ItemFinder.MaxResults` `FoundItem`s, best match first (`MatchPercentOf`: how much of the name
  the search covers), then by place: each with its name, kind label, the names holding it from
  its component down, its `FoundPlace` from the level being looked at (on it, inside it, or
  elsewhere, found only when the whole system is searched), and the level it's a box on. Regions are
  found only when asked for (`showsRegions`), and inside an opened region, where an item is counts from
  that region. Read only.
- **`Storage/`** — the system folder on disk. `ISystemFolderStore` is the port;
  `JsonSystemFolderStore` is the only implementation. `ItemRef` names one item file (the system's, a
  component's, a build unit's, or an external system's) that a save writes or deletes; changes in `Editing/` use it, and
  `Storage/` depends on nothing in `Editing/`. `ItemRef` also names a build unit's code file and an
  external package's file (`ForBuildUnitCode`, `ForExternalPackage`). `SystemFileDocument`, `ComponentFileDocument`,
  `BuildUnitFileDocument`, `ExternalSystemFileDocument`, `SystemLinkFileDocument`,
  `BuildUnitCodeFileDocument`, `CodeNodeFileDocument`, `CodeLinkFileDocument` and
  `ExternalPackageFileDocument` are the file shapes (`CodeFiles` maps the code ones), `FolderCheck` says whether a folder can take a new
  system, `FolderOf` and `SystemFileIn` find and check the system file (`SystemFileFormat.Extension`,
  from `VizArchitect.Core.Api`), `SystemNameIn` reads only the name from it, for a front end to
  show while the system opens, and `SafeFileWriter` writes files safely. `IEditLockStore` (`JsonEditLockStore`, the
  `.vizarchitect.lock` record, `EditLockRecord`, `EditLockFileDocument`), `IFolderWatcher`
  (`FileSystemFolderWatcher`), `FolderStamp` and `ISystemFolderStore.StampOf` let apps take turns
  and notice each other's saves. `IDiskProbe` (`FileSystemDiskProbe`) says whether a path is a file
  or a folder. `CodeNodeFileDocument` holds a type's or member's `file` and `line`, and a member's
  `details`. A member's
  method flow is a file of its own, `FlowFileDocument` (its `member` key and `steps`, with
  `FlowStepFileDocument` and `FlowBranchFileDocument`), named by `FlowFileNames.NameOf`;
  `CodeFiles.FlowDocumentsOf` gives a build unit's flow files and `CodeFiles.FlowOf` reads one.
  `BuildUnitCodeFileDocument` holds `hasFlowFiles`, which a code file written before flows had
  their own files doesn't have.
  `PackageGroupFileDocument` (with a home level mapped by `MapLevelKeyFiles`) is a package group's file shape, written
  under `JsonSystemFolderStore.PackageGroupsFolderName` and named by `ItemRef.ForPackageGroup`;
  `PackageGroupFiles` maps it (`ToDocument`, `FromDocument`) and works out which group files a
  change writes or deletes (`OfGroupsThatChanged`, which also counts a changed home, and
  `OfGroupsRemoved`).
  `RegionFileDocument` (with `PlacedNodeFileDocument`, `RegionArrangementFileDocument` and
  `RegionLinkFileDocument`) is a region's file shape, written under
  `JsonSystemFolderStore.RegionsFolderName` and named by `ItemRef.ForRegion`; `RegionFiles` maps it and
  works out which region files a change writes or deletes (`OfRegionsThatChanged`).
  `PlanFileDocument` and `PlanEntryFileDocument` are a plan's file shapes, written at the plan's
  place: under `JsonSystemFolderStore.PlansFolderName` (any name, `<plan-id>.vap` by default) or
  anywhere outside (`PlanFileFormat.Extension`, in Core.Api), and named by `ItemRef.ForPlan`. Each
  plan file names its system file by its path from the plan file (`systemFile`, such as
  `../<system-id>.vas`), written from the saving system; a save that renames the system file
  rewrites every plan file. `CopyPlanFile` copies a plan file as it is, `PlanIdsIn` reads the plan
  IDs in a plans folder, and `StampOf(folder, planFiles)` also stamps the open system's plan files
  outside the folder. `PlanFileOf` reads a plan file alone and gives back its system file and plan ID
  (`SavedPlanFile`), for opening a system from a plan file. A folder that can't be read throws
  `VizArchitect.Domain.Common`'s `SystemFolderException`.
  `IPlanNoteStore` / `JsonPlanNoteStore` read and update a plan file's threads (`ThreadsIn`,
  `Update`) and give the file without its threads (`PlanPartOf`); `PlanFileRetry` rereads a plan
  file and its stamp, applies a change, and writes only if the stamp didn't move, up to 5 tries
  (then an `IOException`). `JsonSystemFolderStore` takes an optional `PlanFileRetry`, and its
  `WritePlan` writes through it, keeping the threads on disk (so a save fails rather than
  overwrite a plan file it can't read). `ThreadFileDocument`, `NoteFileDocument` and
  `NoteTargetFileDocument` (mapped by `ThreadFiles`) are the thread shapes inside
  `PlanFileDocument.Threads`. `FolderStamp.PathOf` / `FullPathOf` name a stamp's files and
  `DiffersOnlyIn` says whether two stamps differ only in one file.
  `SystemPlaces` says where a system's files are: its system folder, and the folder its code
  artifacts are in (the same one when `Shared`, another when `Apart`). `CodeArtifactsFileDocument`
  is the shape of a code artifacts folder's `code-artifacts.json`. `ISystemFolderStore` also reads a
  system's choice before loading it (`CodeArtifactsChoiceIn`), and checks, sizes, moves and deletes
  the code artifacts in a folder (`CodeArtifactsHeldIn`, `CodeArtifactsSize`, `MoveCodeArtifacts`,
  `DeleteCodeArtifacts`).
- **`Settings/`** — this machine's own code location settings, kept outside every system folder.
  `ICodeLocationSettings` is the port; `JsonCodeLocationSettings` is the only implementation. Which
  code location is used is `VizArchitect.Domain.Common`'s `CodeLocationSource`.
  `ICodeEditorSettings` / `JsonCodeEditorSettings` keep this machine's code editor pick (a
  `CodeEditorChoice`), whether the hint was shown, and the change list view mode last picked in the
  desktop, in their own file, `code-editor.json` (see decision D2 of
  [request 029](../../../specs/029-change-list-view-modes/architecture/decisions/mode-storage/question.md)).
  `IRecentPlans` / `JsonRecentPlans` keep the recent plans list (the plan files outside a plans
  folder each system used last on this machine) in `recent-plans.json`, noted by `OpenSystem` and
  `SystemSessions`.
  `IGenerationSettings` / `JsonGenerationSettings` keep this machine's generation limit
  (`buildUnitsAtOnce`, read with `BuildUnitsAtOnce()`, a `Task<int>`) in `generation.json`; a
  missing file or a value that isn't a whole number of 1 or more gives 5. Read only; no screen
  writes it yet. `FixedGenerationSettings` always gives the number it's made with.
  `ICodeArtifactsFolders` / `JsonCodeArtifactsFolders` keep this machine's list of code artifacts
  folders, by each system file's full path, in `code-artifacts-folders.json`.

Front ends work through `VizArchitect.Core.Api`, which `ApiAdapters/` implements over
`SystemSessions` and `OpenSystem`. `AddVizArchitectCore` picks the store and settings
implementations from its options; Core's tests hand fakes to `SystemSessions` and `OpenSystem`
directly.

## Every change goes through `OpenSystem.Apply` as an `ISystemChange`

Nothing writes to the system folder until `Save`: the desktop calls it on File → Save, the
command-line app after each change. `Apply` first takes the edit lock and throws
`EditLockedException` if another live app holds it. So a front end never changes a
`SoftwareSystem` directly. It makes an `ISystemChange` and passes it to `OpenSystem.Apply`, which
applies it to the in-memory system, adds it to `PendingChanges`, and raises `Changed` with a
`SystemChangedEventArgs` whose `Change` is that change (`Editing/OpenSystem.cs`). Why: the design keeps a list of pending changes so a save writes only
the files those changes touch
([decision D3](../../../specs/001-initialize-system-components/architecture/decisions/unsaved-work-model/question.md)).

Each change class does two things:

- `ApplyTo(SoftwareSystem)` calls one `SoftwareSystem` method.
- `FilesToWrite` and `FilesToDelete` name the item files (`ItemRef.TheSystem` or
  `ItemRef.ForComponent(id)`) the next save must write or delete.

```csharp
public sealed class RemoveComponentChange : ISystemChange
{
  ...
  public RemoveComponentChange(ItemId id)
  {
    this.id = id;
    FilesToDelete = new[] { ItemRef.ForComponent(id) };
  }

  public IReadOnlyList<ItemRef> FilesToWrite { get; } = Array.Empty<ItemRef>();
  public IReadOnlyList<ItemRef> FilesToDelete { get; }
  public void ApplyTo(SoftwareSystem system) => system.RemoveComponent(id);
}
```

When the files depend on the system's state, work them out in `ApplyTo`, as
`EditSystemDetailsChange` does (a new system ID rewrites every component file, since each records
its owner's ID). `RemoveComponentChange` adds its build units' files to `FilesToDelete`, and
`EditComponentChange` with a new ID rewrites its build units' files under the new ID and deletes the
old ones, since their file names carry the component's ID. A link is saved in its source's file (a
build unit's, an external system's, or the system file), so `AddIntegrationChange` and
`RemoveIntegrationChange` write that file. `RemoveBuildUnitChange`, `RemoveComponentChange`,
`RemoveExternalSystemChange`, and `EditBuildUnitChange` / `EditComponentChange` /
`EditExternalSystemChange` with a new ID also write the files of other items whose links pointed
at what changed,
worked out in `ApplyTo` with `SoftwareSystem.SourcesLinkingTo` / `SourcesLinkingInto` (and the
`LinkFiles` helper). `EditSystemDetailsChange` with a new ID also rewrites every external system
file, since each records its owner's ID. The system file's name follows the ID without the change
listing anything: the store writes `ItemRef.TheSystem` as `<system ID>.vas`, then deletes every
other `.vas` file at the folder's top, new file first so a failed save never leaves the folder
without one
([decision D2](../../../specs/013-system-file-extension/architecture/decisions/file-follows-id/question.md)).
`OpenSystem.Save` merges every change's
lists, drops writes for items that no longer exist, and turns them into deletes. `GenerateCodeChange` writes the code file of each build unit it read (writing
`ItemRef.ForBuildUnitCode` writes its flow files, deletes its stale ones, and writes the code file
last; deleting it deletes its `flows/` folder, then the code file), the build unit files of build
units it added or whose generated "source reference" links changed, and the files of the external
packages it touched, and deletes the files of packages nothing uses any more; after a Refresh All
it also writes the last refreshed time (`ItemRef.TheLastRefresh`). Removing or re-IDing a build unit or component deletes or renames
its code files too, and a new ID rewrites the code files of other build units whose code links end
in it. Reading code is slow, so `CodeGeneration` reads before the change is made and `ApplyTo` only
applies what was read. `GenerateCodeChange` also prunes package groups a refresh emptied and
writes or deletes their files, and `EditComponentChange` and `EditBuildUnitChange` with a new ID
also write the files of package groups whose home they re-pointed. `MoveBuildUnitsChange` does
the same as a build unit ID change for each moved build unit, since its file name carries its
component's ID: it writes the build unit's file and code file under the new component, deletes the
old ones, and rewrites the link, code and package group files that point at it. To add a new kind
of edit, add a class in `Editing/Changes/`; don't add a write path that skips `Apply`.

`SetCodeArtifactsPlaceChange` writes the system file (when the choice changed) and carries this
machine's folder, which reaches `code-artifacts-folders.json` only at `Save`. Like generating and
the code location, it always changes the actual state, never an open plan.
`Save(folderPath, carryOver)` first works out the new `SystemPlaces`; when they changed for a system
already saved in that folder, it moves, deletes or leaves the old place's code artifacts on disk
(`Move` clears the new place first), then writes the pending files and reads the system again. A
save that renames the system file re-keys this machine's entry. After a Refresh All,
`GenerateCodeChange` writes `ItemRef.TheLastRefresh`, which is the system file for This system's
files and `code-artifacts.json` for This machine only.

**Exception:** `RemoveItemsChange` wraps several per-kind removals in one change, so removing a
selection raises `Changed` once
([decision D3](../../../specs/014-external-package-groups/architecture/decisions/multi-remove/question.md)).
It's the only change that wraps others.

The one exception is this machine's own code location (`OpenSystem.SetMachineCodeLocation` and
`PickCodeLocationSource`): it's written to the settings file right away and isn't unsaved work
([decision D4](../../../specs/001-initialize-system-components/architecture/decisions/code-location-storage/question.md)).
For a system never saved, it's held and written at the first save.

The second exception is plan comments: `PlanNotes` writes the open plan file's threads right
away, never through `Apply`, never as unsaved work and never under the edit lock, and raises
`NotesChanged`, not `Changed`
([decision D1](../../../specs/020-plan-comments/architecture/decisions/notes-write-path/question.md)).

While a plan is open, `OpenSystemApi` wraps today's edits in a `SetPlanEntryChange`, whose `ApplyTo`
folds the edit into the plan and refuses it (with the flag's reason) if the merged plan would flag
it. Generating, Refresh All and the code location always change the actual state. The grouping
doesn't change the system at all: each read is given one.

Plan rules never use the caller's grouping, so a plan file comes out the same from any window or
app. The parent an edited code item's planned key is made from is in its language's natural
grouping (`Systems/NaturalGroupings`, from each adapter's `ICodeAdapter.NaturalGrouping`); a code
entry's recorded parent (`CodeNodeEntry`) and the change list's parents (`PlanItemRef.ParentOf`)
are by namespace, which is C#'s natural grouping. The "already in the actual state" check
(`OverlayMerge`) accepts either parent.

## Only the edit lock's holder writes

A system folder holds at most one edit lock record, `.vizarchitect.lock`
(`Storage/EditLockRecord.cs`): the holder (`desktop`, `cli-session` or `cli-command`), its ID,
machine, since and last activity. Taking the lock writes the record only if there's none
(`IEditLockStore.TryTake`); letting go deletes it only with the holder's ID (`Release`); a
stale record, whose holder has done nothing for longer than its limit (2 minutes for the desktop
or a one-off command, 10 for a session, constants on `EditLockRecord`), is broken by the next app
to take the lock. A session takes the lock once, when it starts, and after that only keeps it
fresh; only a session can be taken over (`EditLock.TakeOver`, which then takes the lock for the
taker). Every write goes through `EditLock.Take` first, and a refused take throws
`EditLockedException` naming the holder. Times come from `IClock`, so tests use `FakeClock`.

Except threads: either app writes them, and every plan file write (threads or plan) goes through
`PlanFileRetry`, so a write never loses what the other app wrote in between
([decision D2](../../../specs/020-plan-comments/architecture/decisions/shared-plan-file/question.md)).

## Write methods return nothing; screens reload on `Changed`

Following [Code Style](../../conventions/code-style.md), every method that changes state returns
`void` or `Task`: `OpenSystem.Apply`, `Save`, `SetMachineCodeLocation`, `SetSharedCodeLocation`,
`PickCodeLocationSource`, `TakeOverEditLock`, `Close`, `SystemSessions.EndEditSession`, the
`SoftwareSystem` edit methods, the `Set…` methods on
`ICodeLocationSettings` and `ICodeEditorSettings`, and `CodeGeneration.Run` / `RunAll` (behind `GenerateCode`,
`RefreshAllCode`), and `PlanNotes`' writes (`Start`, `Reply`, `Edit`, `Remove`, which raise
`NotesChanged`, not `Changed`). A run's problems are saved on each
build unit (`CodeProblem`) for screens to read, not returned. `OpenSystem.MarkedNew` and
`IsGenerating` are session state that's never saved. `OpenSystem` raises `Changed` after any of them so screens re-read what
they show. Only reads (`Load`, `Get`, `CheckFolder`, `CodePathFor`), the factories that make an
`OpenSystem` (`SystemSessions.CreateNew`, `Open`) and `SystemSessions.StartEditSession` (which
returns the session's token, like a factory) return values.

Writes are safe from any thread. `OpenSystem.Writes` (a `WriteGate`) lets one write run at a time:
every `OpenSystemApi` write, the watcher and heartbeat follow-ups, and the parts of a generation
run that mark it and apply what it read (reading the code runs outside the gate). Writes that
return `Task` run on a background thread. `OpenSystemApi` raises `Changed`, `NotesChanged` and
`FolderChanged` on the thread that opened the system (posted to its `SynchronizationContext`), so
they reach a front end on that thread; with no `SynchronizationContext`, or when already on it,
they're raised at once, on the writing thread. An event handler must not wait for another write
to finish, since with no `SynchronizationContext` it runs inside the gate.

`Changed` is an `EventHandler<SystemChangedEventArgs>`. `Change` is the change `Apply` just
applied, or null after `Save` and the code location methods. Screens still re-read everything;
they read `Change` only to keep screen state a plain reload would lose (for example, the map
keeping a box's spot when its ID changes). Change classes expose what a screen needs for that,
such as `EditComponentChange`'s `CurrentId` and `Id`, or `EditSystemDetailsChange`'s `PreviousId`
(set when applied) and `Id`, which `SystemMapper.IdChangeOf` reads to give an `ItemIdChange` of kind
`System`.

Each change sets its `Summary` (a `ChangeSummary`) in `ApplyTo` from what it really did;
`OpenSystemApi` raises `Changed` with it as a `ChangeSummaryDto`, adding the open plan, and `Save`
raises a saved summary
([decision D5](../../../specs/014-external-package-groups/architecture/decisions/change-summary/question.md)).
A new change class must set its summary.

## Domain rules live in `Systems/` and throw `DomainRuleException`

Every rule about a system and its components is checked in `SoftwareSystem`, `ItemId` or
`ItemName`, and a broken rule throws `DomainRuleException` with a message written for the user
(the app shows it in the dialog). Rules are checked before anything changes, so a change that
breaks a rule leaves the system as it was, and `OpenSystem.Apply` doesn't add it to the pending
list.

```csharp
public void EditComponent(ItemId currentId, ItemId id, string name, string? description)
{
  int index = IndexOfComponent(currentId);
  RequireComponentIsUnique(currentId, id, name);

  components[index] = new Component(id, name, description, Id);
}
```

Rules in the code today:

- An ID uses only `a-z`, `0-9` and `-` and starts with a letter (`ItemId.Parse`), because item
  files are named after it.
- A name can't be blank (`ItemName.RequireValid`).
- Component IDs and names are unique within a system, and names are compared ignoring capital
  letters (`ItemName.IsSame`).
- A component holds its build units (`Component.BuildUnits`). Build unit IDs use the same format;
  IDs and names are unique within their component, names ignoring capital letters. Removing a
  component removes its build units; a component ID change keeps them.
- External system IDs use the same format; IDs and names (ignoring capital letters) are unique
  among external systems and can't match the open system's, and the open system's can't match
  theirs.
- A link joins a source point on one item to a target point on another, through a pattern that
  pairs the two points: two build units, in any components (a hand-made one is drawn on a
  component's level, and keeps its ends when a build unit moves to another component), or two
  systems (the open system or external systems). Each point must be allowed on its end's kind. There's at most one link per pair between the same two build units. When the source
  point or the pattern blocks loops, a link that would lead back to its source through that
  pattern's links is refused. Removing a build unit or component removes the links touching it; an
  ID change re-points them. A link names the open system by its ID; an ID change re-points it.
  Removing an external system removes the links touching it; an ID change re-points them.
  `LinkTargetsFor` gives a verdict per build unit in the component, or per system, using the same
  checks, with the reasons as constants on `SoftwareSystem` (`AlreadyLinkedReason`, `LoopReason`, …).
- A build unit's language adapter, if set, must be one that's registered (checked in
  `OpenSystemApi`).
- A build unit's generated contents come only from `GenerateCodeChange`; no other change touches
  them.
- A link whose pattern is roll-up only ("references") is never made, by hand or from code
  (`RollUpOnlyReason`).
- Code links follow their own rules, checked in `SetBuildUnitCode`: the source node is in that
  build unit, the pattern pairs the points, the points are allowed on the ends' kinds (`Type`,
  `Member`), one link per pair. A "calls" link may join a node to itself. A far end that isn't
  found is allowed; it's a mismatch, worked out on read and never saved.
- Hand-made links can't touch code nodes (`FromCodeOnlyReason`), and links found in code can't
  be removed by hand (`FoundInCodeReason`). "Source reference" links found in code (`IsFromCode`)
  may join build units in different components; a refresh replaces them, leaving hand-made ones
  alone.
- A build unit added by generation goes in the component of the build unit that uses it, with
  `-2`, `-3`… on a taken ID and " 2", " 3"… on a taken name. A build unit with the same code path
  anywhere in the system is used instead.
- A plan's ID follows `ItemId`'s rules and is unique only among plans in the plans folder
  (`PlanIdTakenReasonFormat`); a plan outside it may share an ID. Two plans can't be at the same
  place (`PlanPlaceTakenReasonFormat`). Its title can't be blank.
- A plan's entries are checked by merging them through `SoftwareSystem`'s own methods; there's no
  second copy of the rules.
- Generated contents still come only from `GenerateCodeChange` in the actual state; the `Planned…`
  methods are only ever called on a plan's shown copy, with the same rules (parent exists, key
  unique in its owner, kind fits the parent, code links pair allowed points).
- Hand-made links can touch code nodes, and links found in code can be removed, only in a plan
  (`FromCodeOnlyReason` and `FoundInCodeReason` apply to the actual state).
- A member's flow comes only from `GenerateCodeChange` in the actual state. A planned flow step
  names an existing member, a key unique in its flow, and a place (parent step, branch, step
  before it) that exists in the planned flow; a member use names the member it uses, and a
  decision has its condition (`FlowStep`). A step's kind can't change, and a step can't move into
  itself.
- A removed item stays in the shown system, so a plan can't add another item with its ID or name.
- A plan can move a code item to another parent in any build unit or external package. Everything
  inside it goes along, every code link end in it is re-pointed, links that start in it move to the
  new owner, and every flow step that uses a moved member is re-pointed. The new place can't hold
  an item of the same kind and name (or the same key), and the move is refused when the build
  units would then depend on each other in a loop (`BuildUnitLoopReasonFormat`, naming the loop).
  Packages and components don't count toward the loop.
- Package group IDs use `ItemId`'s format; IDs and names (ignoring capital letters) are unique
  among groups. A group is made with at least one package name; one emptied later stays, unless a
  refresh emptied it. A package name is in at most one group; adding it to a group takes it out of
  its old one. A component or build unit ID change re-points group homes.
- Region IDs use `ItemId`'s format; IDs and names (ignoring capital letters) are unique among regions.
  A region can't be nested in, or surround, itself or anything around it. A node is placed in at most
  one region, and nothing inside a placed node can be placed in another. A region ID change re-points
  its links and what's nested in it.
- Two regions are joined only by hand-made links: at most one per pair and pattern each way, none if
  one is inside the other, and "depends on" refuses a loop.
- What a region move drops is worked out by one rule, `SoftwareSystem.WhatMoveDrops`, used by both the
  check read and the write.
- The edge between a hollow region and the one it surrounds is saved once, as the outer one's middle
  size, so the two can't disagree.
- A code path (`CodePath`) is relative, uses `/`, and never leaves the code location.
  `OpenSystem.CodePathFor` turns a typed or picked path into one against the code location in use,
  and refuses it when there's no code location or the path is outside it. It doesn't check that the
  path exists.

A saved system is rebuilt with `SoftwareSystem.Restore`, which goes through the same rules as
making one, so a folder edited by hand can't load a system that breaks them.

## Ports with one JSON implementation each, registered by `AddVizArchitectCore`

Anything that touches disk sits behind an interface in this module: `ISystemFolderStore`,
`IEditLockStore`, `IFolderWatcher` (which also watches a single file, `WatchFile`, for each plan file
outside the folder) and `IDiskProbe` (`Storage/`), `ICodeLocationSettings`, `ICodeEditorSettings`,
`IRecentPlans` and `ICodeArtifactsFolders` (`Settings/`), and,
for time, `IClock` and `IHeartbeat` (`Editing/`), and `IPlanNoteStore` (`Storage/`) for plan
files' threads. `Editing/` depends only on the interfaces. `INoteAuthorFinder` (from
`VizArchitect.Core.Api`) is the one port Core doesn't implement: each app passes its own through
`VizArchitectCoreOptions.NoteAuthorFinder`
([decision D4](../../../specs/020-plan-comments/architecture/decisions/author-lookup/question.md)).
`ApiAdapters/ServiceCollectionExtensions.AddVizArchitectCore` registers the real ones as single
shared instances; front ends call it once at startup, and unit tests pass fakes instead.

```csharp
JsonCodeLocationSettings codeLocationSettings = new JsonCodeLocationSettings(options.CodeLocationSettingsFilePath);
services.AddSingleton<ISystemFolderStore, JsonSystemFolderStore>();
services.AddSingleton<ICodeLocationSettings>(codeLocationSettings);
services.AddSingleton<SystemSessions>();
services.AddSingleton<ISystemSessions, SystemSessionsApi>();
```

`JsonCodeLocationSettings` takes its file path from `VizArchitectCoreOptions`; both apps pass
`VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath()`
(`<app-data>/VizArchitect/code-locations.json`), and an open system watches its folder.
`JsonCodeEditorSettings` takes `CodeEditorSettingsFilePathInUse()`; neither app sets
`CodeEditorSettingsFilePath`, so it's `code-editor.json` in the same folder; `JsonRecentPlans` takes
`RecentPlansFilePathInUse()` the same way (`recent-plans.json`), and `JsonCodeArtifactsFolders`
takes `CodeArtifactsFoldersFilePathInUse()` (`code-artifacts-folders.json`). Default code artifacts
folders go under `VizArchitectCoreOptions.CodeArtifactsRoot`
(`<LocalApplicationData>/VizArchitect/code-artifacts` when unset). `JsonGenerationSettings` takes
`GenerationSettingsFilePathInUse()` (`generation.json` beside the code location settings file);
`AddVizArchitectCore` registers `IGenerationSettings` and `ICodeReads` (`TaskCodeReads` over every
registered adapter), and `SystemSessionsApi` builds each `OpenSystemApi`'s `CodeGeneration` from
them. `AddVizArchitectCore`
also registers `IMachineSettings` (`MachineSettingsApi`). `AddVizArchitectCore` throws `ArgumentException` if
the path or `NoteAuthorFinder` isn't set.

## The system folder: one JSON file per item, with its own file shapes

A system folder holds one system file at the root, `<system-id>.vas` (exactly one `.vas` file makes
a folder a system folder; any `.vas` name opens), one `components/<component-id>.json` per
component, recording its owner's ID, and one `build-units/<component-id>.<build-unit-id>.json` per
build unit, recording its owner component's ID, and one `external-systems/<id>.json` per external
system, recording its owner's ID and its outgoing links, one `regions/<id>.json` per region, one `code/<component-id>.<build-unit-id>.json`
per generated build unit, one `flows/<component-id>.<build-unit-id>/` folder per generated build
unit holding one `<Type>.<Member>-<hash>.json` per member with a method flow (the readable part is
the key's last two dotted parts in safe characters, cut to 60; the hash is the first 12 hex
characters of the key's SHA-256), so no file grows with a build unit's flows
([decision D1](../../../specs/020-split-method-flow-files/architecture/decisions/flow-file-names/question.md),
[decision D2](../../../specs/020-split-method-flow-files/architecture/decisions/flow-folder-layout/question.md)).
It's the only kind folder with a subfolder per owner, so a build unit's flows are cleared as one.
And one `external-packages/<name>@<version>.json` (lower case) per external
package, one `package-groups/<id>.json` per package group, and a plan's file at its place:
`plans/<name>.vap` (any name; `<id>.vap` by default) or anywhere outside. Its `systemFile` pointer
is relative to the plan file and is written from the saving system
([decision D2](../../../specs/001-initialize-system-components/architecture/decisions/system-folder-format/question.md)).
A plan file also holds the plan's comments as `threads`; a file without it has none.
A build unit's file name carries its component's ID as an exception to "named after the item",
since build unit IDs are unique only within their component
([decision D4](../../../specs/003-component-build-units/architecture/decisions/build-unit-files/question.md)).
The folder may also hold `.vizarchitect.lock` (`JsonSystemFolderStore.EditLockFileName`), which
isn't part of the system: the store leaves it, and half-written `*.saving` files, out of stamps,
and a folder holding only it is still empty enough for a new system.
`JsonSystemFolderStore` keeps the file names in constants (`SystemFileExtension`, from
`SystemFileFormat.Extension`, `ComponentsFolderName`, `BuildUnitsFolderName`,
`ExternalSystemsFolderName`, `CodeFolderName`, `ExternalPackagesFolderName`,
`PackageGroupsFolderName`, `RegionsFolderName`, `FlowsFolderName`, `ItemFileExtension`),
and its user-facing messages about the system file too (`NoSystemFileMessage`,
`SeveralSystemFilesMessageFormat`, `NotASystemFileMessageFormat`, …). `CheckFolder` refuses a folder
holding any `.vas` file as already holding a system. Enums are written as camelCase strings.

`Load`, `Save` and `StampOf` take a `SystemPlaces`: code, flow, external package and package group
files and `ItemRef.TheLastRefresh` go to its `ArtifactsFolder`, which is the system folder for This
system's files. Region files always go to `SystemPlaces.SystemFolder`. A code artifacts folder on its own holds `code-artifacts.json` (format version,
system ID, last refreshed time) and the same kind folders. The system file records `codeArtifacts`
(`machine` / `systemFiles`; missing means system files) and leaves `lastRefreshedAt` out for This
machine only.

- What a file holds is a separate record in `Storage/` (`SystemFileDocument`,
  `ComponentFileDocument`, `BuildUnitFileDocument`, `ExternalSystemFileDocument`), with IDs as plain strings. A build unit's
  file holds its outgoing links as `integrations` (`IntegrationFileDocument`), by ID.
  The system file and each external system's file hold their outgoing links as `integrations`
  (`SystemLinkFileDocument`), naming the target system by ID. Domain types are
  never serialized directly; the store maps between the two.
- Both JSON classes use `JsonSerializerDefaults.Web` (camelCase names). Files people read and
  review (the system file, component, build unit, external system, package group, region and plan files,
  and `JsonCodeLocationSettings`' file) use `WriteIndented = true` and `IndentSize = 2`.
  **Exception:** the files written from reading code (code, flow and external package files) use
  `CompactJsonOptions`: no indenting, and `null`s and empty lists left out, so they stay small
  enough to push to GitHub
  ([decision D3](../../../specs/020-split-method-flow-files/architecture/decisions/compact-shape/question.md)).
- The system file carries `FormatVersion` (`JsonSystemFolderStore.FormatVersion`, now `12`, which
  adds `regions/`; version 11 and older folders open with none. Version 11 added `codeArtifacts`; version 10 and older folders open as This system's files. Version 10 keeps
  each member's flow in `flows/` with `hasFlowFiles` on code files. Version 9 folders have
  flows on code nodes and `hasFlows` on code files: they still open, but their flows are skipped and
  each build unit reads as not refreshed until it's refreshed. Version 9 has both `package-groups/`
  and method flows, and flow step entries with a `stepKey` in plan files. Version 8 folders have flows but no package
  groups, and version 7 folders package groups but no flows; version 6 added `plans/`. Version 1
  folders, which have no build units, version 2 folders, which have no links, version 3
  folders, which have no external systems, version 4 folders, which have no generated code, and
  folders older than 8, which have no flows, still open). `Load` refuses a folder written with a newer
  version, with a `SystemFolderException` asking the user to update the app.
- A code node's `file` and `line` are optional (written as `null` when absent); nodes saved before
  they existed load without them (format version 5 unchanged).
- A code node's `details` are optional and left out when empty; nodes saved before they existed
  load without them (format version 10 unchanged). A build unit gets them at its next refresh;
  nothing marks or checks a build unit read before then
  ([decision D2](../../../specs/bugs/005-method-edit-renames-method/architecture/decisions/older-reads/question.md)).
- An unreadable `code-locations.json` becomes an `IOException` naming the file, which the app shows
  as an error like any other disk problem.

## Every file write goes through `SafeFileWriter`

`JsonSystemFolderStore`, `JsonCodeLocationSettings` and `JsonCodeArtifactsFolders` write through
`SafeFileWriter.Write` (`Storage/SafeFileWriter.cs`), which writes to `<file>.saving` and then
moves it over the real file. A failure part-way never leaves a half-written file. Don't call
`File.WriteAllText` directly for a file the module owns.

## Bad files become `SystemFolderException` with a message that names the file

When a system folder can't be read, `JsonSystemFolderStore.Load` throws `SystemFolderException`
with a user-facing message naming the file at fault, and keeps the original as the inner
exception. It wraps each kind of problem the same way: a file that isn't a `.vas` file, a
system file that isn't there, a folder with no `.vas` file or with more than one, JSON that can't be
parsed (`ReadDocument`), a bad ID (`ParseId`), a component file owned by another system, a build
unit file whose name doesn't match its data or whose component isn't in the system, an external system file owned by another system, a link to
a system that isn't there, a region that names a missing component, build unit, external system or
region, is nested or surrounded in a circle, or shares a node or the region in its middle with another
region (`SavedRegionException`; a missing code item, package or package group is kept instead, since it may
not be on this machine), a code file whose build unit isn't in the system, an external package
file whose name doesn't match its data, a flows folder with no code file, a flow file not named
after its member or holding the flow of a member its build unit doesn't have, a bad code path, and a domain rule the saved system breaks (around `SoftwareSystem.Restore`).

```csharp
catch (DomainRuleException exception)
{
  throw new SystemFolderException($"{Path.GetFileName(filePath)} has a bad ID: {exception.Message}", exception);
}
```

A component file owned by another system is an error, not skipped.

## Value types are built through named factories

Types with rules for how they're made hide their constructor and expose named static factories:
`ItemRef.TheSystem` / `ItemRef.ForComponent` / `ItemRef.ForBuildUnit` /
`ItemRef.ForExternalSystem`, `LinkEnd.ForBuildUnit` / `ForSystem` / `ForExternalSystem`,
`FolderCheck.Usable` /
`FolderCheck.NotUsable`, and `SoftwareSystem.Restore`. Small value types are immutable, with
get-only properties set in the constructor (`Component`, `MachineCodeLocation`, `FolderCheck`) or
are records (`ItemRef`, the file documents). `ItemId.Parse` and `CodePath.Parse` follow the same
pattern in `VizArchitect.Domain.Common`. Classes are `sealed` (the two exception
classes are the exception).

## Domain names, and `SoftwareSystem`

Types use the domain's words (system, component, code location, pending changes). The domain's
"System" is `SoftwareSystem` in code, because `System` is .NET's root namespace (see the comment
on `Systems/SoftwareSystem.cs`). The XML doc comments and user-facing messages are plain English
("There's no component with the ID …").

## Testing

- Unit tests are in `tests/Core/VizArchitect.Core.Tests`, mirroring the source folders:
  `Systems/SoftwareSystemTests.cs`, `Editing/OpenSystemTests.cs`,
  `Editing/Changes/ComponentChangeTests.cs`, and so on. See [Unit Tests](../test-suites/unit-tests/README.md).
- Use the hand-written fakes in `tests/Core/VizArchitect.Core.Tests/Fakes/` instead of a mocking
  library: `FakeSystemFolderStore` records each save and can be told to fail a load or save, or
  answer a folder check, and scripts stamps; `FakeCodeLocationSettings` keeps settings in memory;
  `FakeEditLockStore`, `FakeFolderWatcher`, `FakeHeartbeat` and `FakeClock` stand in for the lock
  file, the watcher, the heartbeat and the clock, `FakeDiskProbe` and `FakeCodeEditorSettings` for
  the disk checks and the code editor pick, and `CorePorts.With` builds an
  `OpenSystemPorts` from fakes. `EditLock` is unit tested in `Editing/`. Only Core's own tests
  use them: the app's tests fake `VizArchitect.Core.Api` instead.
- `ApiAdapters/` is unit tested in `tests/Core/VizArchitect.Core.Tests/ApiAdapters/`
  (`OpenSystemApiTests.cs`, with `OpenDiffs` cases there and in `OpenSystemApiPlanTests.cs`, `SystemSessionsApiTests.cs`, `SystemMapperTests.cs`,
  `ServiceCollectionExtensionsTests.cs`), and `AddVizArchitectCore`'s settings file wiring in
  `tests/Core/VizArchitect.Core.IntegrationTests/ApiAdapters/`.
- `CodeGeneration` is unit tested with `FakeCodeAdapter` (`tests/Core/VizArchitect.Core.Tests/Fakes/`),
  which hands back scripted `CodeReadResult`s per path. Generation tests also use an in-memory `ICodeReads`
  (`ControllableCodeReads`), which can finish reads in any order, to prove results don't depend
  on the order reads finish. `CodeMapBuilder` is unit tested in
  `CodeMaps/`, with `ConnectionTraceTests` and `ReachedItemsTests` beside it, and `CodeSpotFinder` in `CodeSpots/`. Code and package files are integration tested in `Storage/`.
- `Flows/` is unit tested in `tests/Core/VizArchitect.Core.Tests/Flows/` (`MethodFlowBuilderTests`,
  `ClassBoxRunsTests`, `FlowUsesTests`), and flows on the system in `Systems/` (`FlowStepTests`,
  `SoftwareSystemFlowTests`). Flow files are integration tested in `Storage/`
  (`JsonSystemFolderStoreTests`, `JsonSystemFolderStorePlanTests`).
- How long the map's slow reads, a method flow, and a plan change take on a system the size of MiRead is timed in
  `tests/Core/VizArchitect.Core.PerformanceTests`, in Release only. See
  [Performance Tests](../test-suites/performance-tests/README.md).
- `ItemIdTests` and `CodePathTests` stay in `Systems/`, testing the types now in
  `VizArchitect.Domain.Common`.
- `JsonSystemFolderStore` and `JsonCodeLocationSettings` are tested against real files in
  `tests/Core/VizArchitect.Core.IntegrationTests` (`Storage/`, `Settings/`), each test in its own
  `TempFolder`. `JsonEditLockStore`, `FileSystemFolderWatcher`, `FileSystemDiskProbe`, `StampOf`
  and the folder check are integration tested in `Storage/` too, and `JsonCodeEditorSettings` in
  `Settings/`, with `JsonRecentPlansTests`. Plans outside the plans folder are integration tested
  in `JsonSystemFolderStorePlanTests`. See [Integration Tests](../test-suites/integration-tests/README.md).
- Stores take a `SystemPlaces`; tests for This machine only point `ArtifactsFolder` and
  `CodeArtifactsRoot` at temporary folders. `FakeCodeArtifactsFolders` keeps this machine's list in
  memory.
- `Planning/` is unit tested in `tests/Core/VizArchitect.Core.Tests/Planning/` (`OverlayMergeTests`,
  `PlanEditorTests`, `PlannedSystemTests`, `ChangeFollowersTests`, `SignatureRuleTests`, `DiffFocusTests`, `DiffOpeningTests`; flow step entries use the `FlowPlans` helpers), plan changes in `Editing/Changes/PlanChangeTests.cs`,
  and plan files in `tests/Core/VizArchitect.Core.IntegrationTests/Storage/`.
  `SoftwareSystemPlanTests`, `OpenSystemPlanTests` and `SystemSessionsTests` cover plan places,
  attaching a plan file, Save As, copy and recent plans.
  `FakeCodePlanningHelp` stands in for a language's help (its member details can be marked
  `IsSignature`).
- `Planning/Feedback/` is unit tested in `tests/Core/VizArchitect.Core.Tests/Planning/Feedback/`
  (`PlanThreadsTests`, `ThreadResolverTests`, `ThreadsOnViewTests`, `ThreadFiltersTests`, `ThreadShownPlaceTests`),
  `PlanNotes` in `Editing/PlanNotesTests` (and `OpenSystemNotesTests`) with `FakePlanNoteStore`
  and `FakeNoteAuthorFinder`, and the thread reads and writes in
  `ApiAdapters/OpenSystemApiNotesTests` and `ThreadMapperTests`. `JsonPlanNoteStore` and
  `PlanFileRetry` are integration tested in `Storage/` against real files (including a change
  landing between read and write), with `FixedNoteAuthorFinder`.
- Test names are `Method_WhatHappens` (for example
  `Save_WhenTheFolderCannotBeWritten_ThrowsAndLeavesExistingFilesWhole`), and each test is split
  with `// Given`, `// When`, `// Then` comments.
