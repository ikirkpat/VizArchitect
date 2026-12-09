# Class diagram: VizArchitect.Core and VizArchitect.Core.Api

```mermaid
classDiagram
  namespace CoreApi {
    class IOpenSystem {
      <<interface>>
      +Threads(filter) IReadOnlyList~ThreadDto~ NEW
      +Thread(threadId) ThreadDto NEW
      +ThreadsOn(view) IReadOnlyList~ThreadDto~ NEW
      +StartThread(place, text) Task NEW
      +Reply(threadId, text) Task NEW
      +EditNote(threadId, noteId, text) Task NEW
      +RemoveNote(threadId, noteId) Task NEW
      +NotesChanged event NEW
    }
    class INoteAuthorFinder {
      <<interface>>
      NEW
      +AuthorFor(codeLocationPath) NoteAuthorDto
    }
    class ThreadDto { NEW }
    class NoteDto { NEW }
    class NoteAuthorDto { NEW }
    class ThreadPlaceDto { NEW }
    class NoteTargetRef { NEW }
    class NoteLineRef { NEW }
    class ThreadViewRef { NEW }
    class ThreadFilter { NEW }
    class PlanItemRefDto["PlanItemRef"]
  }
  namespace ApiAdapters {
    class OpenSystemApi { CHANGED }
    class ThreadMapper { NEW }
    class ReadSnapshot { CHANGED: + Threads }
    class VizArchitectCoreOptions { CHANGED: + NoteAuthorFinder }
  }
  namespace Editing {
    class OpenSystem {
      CHANGED
      +Notes PlanNotes
      +Save(folder) Task
      +SavePlanAs(file, folder) Task
    }
    class PlanNotes {
      NEW
      +Threads PlanThreads
      +Start(place, text) Task
      +Reply(threadId, text) Task
      +Edit(threadId, noteId, text) Task
      +Remove(threadId, noteId) Task
      +UsePlanFile(planFile, isSaved)
      +Flush(planFile) Task
      +CarryOver(fromFile, toFile) Task
      +Reread() Task
      +NotesChanged event
    }
  }
  namespace Feedback {
    class PlanThreads {
      NEW
      +All IReadOnlyList~NoteThread~
      +Start(place, note) PlanThreads
      +Reply(threadId, note) PlanThreads
      +Edit(threadId, noteId, text, by, at) PlanThreads
      +Remove(threadId, noteId, by) PlanThreads
    }
    class NoteThread { NEW: Id, Place, Comment, Replies }
    class Note { NEW: Id, Text, Author, WrittenAt, EditedAt }
    class NoteAuthor { NEW: Name, IsAgent }
    class ThreadPlace { NEW: Targets | Inside scope | InsideWorld }
    class NoteTarget { NEW: Item | Line }
    class NoteLine { NEW: From, To, PatternId }
    class ThreadResolver {
      NEW
      +FoundTargets(thread) IReadOnlyList~NoteTarget~
    }
    class ThreadsOnView {
      NEW
      +For(view, resolved) IReadOnlyList
    }
    class ThreadFilters {
      NEW
      +Match(filter, resolved) IReadOnlyList
    }
  }
  namespace Planning {
    class PlanItemRef
    class PlannedSystem
    class Plan
  }
  namespace CodeMaps {
    class CodeIndex
  }
  namespace Storage {
    class IPlanNoteStore {
      <<interface>>
      NEW
      +ThreadsIn(planFile) Task~PlanThreads~
      +Update(planFile, change) Task
    }
    class JsonPlanNoteStore { NEW }
    class PlanFileRetry {
      NEW
      +Update(planFile, change) Task
    }
    class JsonSystemFolderStore { CHANGED: WritePlan keeps threads }
    class PlanFileDocument { CHANGED: + Threads }
    class ThreadFiles { NEW: ToDocument, FromDocument }
    class ThreadFileDocument { NEW }
    class NoteFileDocument { NEW }
    class NoteTargetFileDocument { NEW }
  }

  IOpenSystem <|.. OpenSystemApi
  OpenSystemApi --> OpenSystem
  OpenSystemApi --> ReadSnapshot
  OpenSystemApi --> ThreadMapper
  ThreadMapper ..> ThreadDto
  ReadSnapshot --> ThreadResolver
  ReadSnapshot --> ThreadsOnView
  ReadSnapshot --> ThreadFilters
  ThreadResolver --> PlannedSystem
  ThreadResolver --> CodeIndex
  OpenSystem --> PlanNotes
  OpenSystem --> Plan
  PlanNotes --> PlanThreads
  PlanNotes --> IPlanNoteStore
  PlanNotes --> INoteAuthorFinder
  VizArchitectCoreOptions --> INoteAuthorFinder
  PlanThreads *-- NoteThread
  NoteThread *-- Note
  NoteThread --> ThreadPlace
  Note --> NoteAuthor
  ThreadPlace *-- NoteTarget
  NoteTarget --> PlanItemRef
  NoteTarget --> NoteLine
  NoteLine --> PlanItemRef
  IPlanNoteStore <|.. JsonPlanNoteStore
  JsonPlanNoteStore --> PlanFileRetry
  JsonSystemFolderStore --> PlanFileRetry
  JsonPlanNoteStore --> ThreadFiles
  JsonSystemFolderStore --> ThreadFiles
  PlanFileDocument *-- ThreadFileDocument
  ThreadFileDocument *-- NoteFileDocument
  ThreadFileDocument *-- NoteTargetFileDocument
  ThreadDto *-- NoteDto
  ThreadDto --> ThreadPlaceDto
  NoteDto --> NoteAuthorDto
  ThreadPlaceDto *-- NoteTargetRef
  NoteTargetRef --> PlanItemRefDto
  NoteTargetRef --> NoteLineRef
```

Notes:

- `Planning/Feedback/` is a new folder under `Planning/` (threads belong to a plan), not a new
  project. Its rules throw `DomainRuleException` with messages as constants on `PlanThreads`
  (`BlankNoteReason`, `NoSuchThreadReasonFormat`, `NoSuchNoteReasonFormat`, `NotYourNoteReason`).
- `PlanThreads` is immutable: each write returns a new one, so `PlanFileRetry` can rerun the same
  change on a fresh read.
- IDs: a thread is `t-` and 8 hex characters, a note `n-` and 8 hex, both valid `ItemId`s, unique
  in their plan file.
- `ReadSnapshot` keeps the threads `PlanNotes` held when it was taken (on every `Changed` and every
  `NotesChanged`), so the three reads are safe from any thread, like `CodeMapFor`.
- `OpenSystem` keeps `PlanNotes`'s plan file in step with the open plan (`UsePlanFile` on open,
  close, start and attach) and records the author once per open system.
