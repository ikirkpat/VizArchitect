# Class diagram: VizArchitect.App.Desktop (with the Core.Api and Core parts it uses)

No entity relationship diagram: nothing stored changes. No API contract: the app has no endpoints.

```mermaid
classDiagram
  direction LR

  namespace CoreApi {
    class IOpenSystem {
      <<interface>>
      Threads(filter) ThreadDto[]
      ThreadsOn(view) ThreadDto[]
      ThreadList() ListedThreadDto[] [NEW]
      NotesChanged
      Changed
    }
    class ThreadDto { Id; Place; Comment; Replies }
    class ListedThreadDto {
      [NEW]
      Thread: ThreadDto
      Targets: NamedTargetDto[]
      InsideName: string?
      ShowsIn: ThreadViewRef
    }
    class NamedTargetDto {
      [NEW]
      Target: NoteTargetRef
      Name: string
      ToName: string?
    }
    class ThreadViewRef { Scope: PlanItemRef? }
    class NoteDto { Author: NoteAuthorDto }
  }

  namespace Core {
    class OpenSystemApi { [CHANGED] ThreadList() }
    class ThreadMapper { [CHANGED] ListedOf(thread, author, system) [NEW] }
    class ThreadShownPlace { [NEW] For(place, system) PlanItemRef? }
    class PlanItemNames
    class NoteThread
  }

  namespace ViewModels {
    class SystemMapViewModel {
      [CHANGED]
      PlanChanges
      ShowThread(ListedThreadDto) [NEW]
      OpenView(ThreadViewRef) [NEW]
    }
    class PlanChangesViewModel {
      [CHANGED]
      IsCollapsed; IsTreeShown
      Comments: PlanCommentsViewModel [NEW]
    }
    class PlanCommentsViewModel {
      [NEW]
      Rows; Count; IsEmpty
      Reload()
    }
    class PlanCommentRowViewModel {
      [NEW]
      Where; Author; IsAgent
      ReplyCountText; LastReplier; LastIsAgent
      ShowCommand
    }
    class MapLevelViewModel {
      [CHANGED]
      Selection; HiddenBoxes
      Reveal(ThreadDto) [NEW]
    }
    class CommentThreadsViewModel {
      [CHANGED]
      OpenAnchors
      OpenThreadIds [NEW]
      OpenAlone(threadId) [NEW]
      Reveal(threadId) [NEW]
      ThreadRevealed event [NEW]
      Toggle(anchor, threadIds) [CHANGED]
    }
    class PlanItemRefs { BoxKeyOf(NoteTargetRef) [NEW] }
    class MapActivity { RunAside() }
  }

  namespace Views {
    class PlanChangesPanel { [CHANGED] hosts PlanCommentsList }
    class PlanCommentsList { [NEW] }
    class MapCanvas { [CHANGED] marker open look, click, center on lines }
    class CommentLayer { [CHANGED] open-alone threads }
    class MapText { [CHANGED] comments text }
  }

  OpenSystemApi ..|> IOpenSystem
  OpenSystemApi ..> ThreadMapper
  ThreadMapper ..> ThreadShownPlace
  ThreadMapper ..> PlanItemNames
  ThreadMapper ..> NoteThread
  ListedThreadDto --> ThreadDto
  ListedThreadDto --> NamedTargetDto
  ListedThreadDto --> ThreadViewRef
  ThreadDto --> NoteDto

  SystemMapViewModel --> PlanChangesViewModel
  PlanChangesViewModel --> PlanCommentsViewModel
  PlanCommentsViewModel --> PlanCommentRowViewModel
  PlanCommentsViewModel ..> IOpenSystem
  PlanCommentsViewModel ..> MapActivity
  PlanCommentRowViewModel ..> ListedThreadDto
  PlanCommentRowViewModel ..> SystemMapViewModel : show callback
  SystemMapViewModel --> MapLevelViewModel
  MapLevelViewModel --> CommentThreadsViewModel
  MapLevelViewModel ..> PlanItemRefs
  CommentThreadsViewModel ..> IOpenSystem

  PlanChangesPanel --> PlanCommentsList
  PlanCommentsList ..> PlanCommentsViewModel
  PlanCommentsList ..> MapText
  MapCanvas ..> CommentThreadsViewModel
  CommentLayer ..> CommentThreadsViewModel
```

Domain concepts: Plan (`OpenPlanId`), Thread (`ListedThreadDto`, `ThreadDto`, `NoteThread`), Comment (`ThreadDto.Comment`,
`Place`), Reply (`Replies`), Note and its author (`NoteDto`, `NoteAuthorDto`), Folded Box (handled
by the existing `MapLevelViewModel` box keys).
