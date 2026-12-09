# API contract: VizArchitect.Core.Api

## Shapes

```text
NoteAuthorDto   [NEW] readonly record struct (string Name, bool IsAgent)
NoteLineRef     [NEW] readonly record struct (PlanItemRef From, PlanItemRef To, ItemId? PatternId)
                      PatternId null: a plain rolled-up line with no pattern
NoteTargetRef   [NEW] readonly record struct (PlanItemRef? Item, NoteLineRef? Line)
                      ForItem(item) | ForLine(line)
ThreadPlaceDto  [NEW] sealed record (IReadOnlyList<NoteTargetRef> Targets, PlanItemRef? Inside, bool IsInsideWorld)
                      OnItems(targets) | InsideOf(scope) | InsideWorld()
ThreadViewRef   [NEW] readonly record struct (PlanItemRef? Scope)          null Scope: the world view
ThreadFilter    [NEW] readonly record struct (NoteTargetRef? On, bool IsWaitingForAgent)
NoteDto         [NEW] sealed record (string Id, string Text, NoteAuthorDto Author,
                      DateTimeOffset WrittenAt, DateTimeOffset? EditedAt, bool IsMine)
ThreadDto       [NEW] sealed record (string Id, ThreadPlaceDto Place, NoteDto Comment,
                      IReadOnlyList<NoteDto> Replies)
                      Place.Targets: only the targets found in the plan now
```

## `INoteAuthorFinder` [NEW]

```text
NoteAuthorDto AuthorFor(string? codeLocationPath)
     implemented by each app, passed to AddVizArchitectCore as VizArchitectCoreOptions.NoteAuthorFinder
     never throws; falls back to the login name
```

## `IOpenSystem`

```text
IReadOnlyList<ThreadDto> Threads(ThreadFilter filter)                         [NEW]
     read; safe from any thread (the snapshot of the last Changed or NotesChanged)
     out-of-date threads left out; oldest first
     throws DomainRuleException  no plan open; filter's target names nothing in the plan

ThreadDto Thread(string threadId)                                             [NEW]
     read; safe from any thread
     throws DomainRuleException  no plan open; no such thread, or out of date

IReadOnlyList<ThreadDto> ThreadsOn(ThreadViewRef view)                        [NEW]
     read; safe from any thread
     on-node threads with a target on the view (never the scope's own), and inside threads of the scope
     empty with no plan open

Task StartThread(ThreadPlaceDto place, string text)                           [NEW]
Task Reply(string threadId, string text)                                      [NEW]
Task EditNote(string threadId, string noteId, string text)                    [NEW]
Task RemoveNote(string threadId, string noteId)                               [NEW]
     writes; no edit lock; saved at once (held until the first save for a plan never saved)
     raise NotesChanged, never Changed
     throw DomainRuleException  no plan open; blank text; no such thread or note; a target not in the
                                plan (StartThread); not your note (EditNote, RemoveNote)
     throw IOException          the plan file couldn't be read or written, or another app kept writing
                                it ("… is being written by another app; try again.")
     throw UnauthorizedAccessException

event EventHandler? NotesChanged                                              [NEW]
     raised on the thread that opened the system, after a note write and after another app's notes
     are read; screens re-read Threads / ThreadsOn
```

## Unchanged, used by these flows

`PlanItemRef` (all factories), `OpenPlan`, `ClosePlan`, `StartPlan`, `OpenPlanFile`, `Save`,
`SavePlanAs`, `EditPlan`, `CodeLocations`, `IntegrationPatterns`, `FolderChanged`: same shapes.
`Save` and `SavePlanAs` now also keep and carry threads; callers see no difference.
