# Class diagram: VizArchitect.App.Desktop

```mermaid
classDiagram
  namespace Startup {
    class App { CHANGED: options.NoteAuthorFinder = new GitNoteAuthorFinder() }
  }
  namespace Launching {
    class GitNoteAuthorFinder {
      NEW
      +AuthorFor(codeLocationPath) NoteAuthorDto
    }
    class IGitConfig {
      <<interface>>
      NEW
      +UserEmail(folder) string?
    }
    class ProcessGitConfig { NEW: runs git config user.email, 2 s timeout }
  }
  namespace ViewModels {
    class MapLevelViewModel {
      CHANGED
      +Comments CommentThreadsViewModel
      #ThreadView ThreadViewRef
      #TargetOf(box) NoteTargetRef?
      #TargetOf(line) NoteTargetRef?
    }
    class CommentMenu {
      NEW
      +BoxItems(level) items
      +LineItems(level) items
      +SelectionItems(level) items
      +MapItems(level) items
    }
    class CommentThreadsViewModel {
      NEW
      +Threads IReadOnlyList~ThreadMatch~
      +Inside IReadOnlyList~CommentThreadViewModel~
      +OpenAnchors set
      +Toggle(anchor)
      +Start(place) Task
      +Reload() Task
    }
    class ThreadMatch { NEW: thread, drawn box keys, drawn line keys }
    class CommentThreadViewModel {
      NEW
      +Notes IReadOnlyList~NoteViewModel~
      +ReplyText string
      +ReplyCommand
    }
    class NoteViewModel {
      NEW
      +AuthorText, WrittenText, EditedText, Text
      +IsMine bool
      +EditCommand, SaveEditCommand, DeleteCommand
    }
    class CommentDialogViewModel { NEW: Text; collect, then apply }
    class PlanItemRefs { CHANGED: + NoteTargetOf(box), NoteLineOf(line) }
    class SystemMapViewModel { CHANGED: passes NotesChanged to shown level }
  }
  namespace Map {
    class MapCanvas { CHANGED: partial MapCanvas.Comments.cs }
    class CommentMarkerLayout {
      NEW
      +Place(matches, placements, viewport) IReadOnlyList~CommentMarker~
    }
    class CommentMarker { NEW: anchor key, spot, count, thread ids }
    class CommentLayer { NEW: overlay Canvas holding open CommentThreadViews }
  }
  namespace Views {
    class CommentThreadView { NEW: notes, reply box; Markdown control per note (D5) }
    class CommentDialog { NEW }
    class MapText { CHANGED: Comment, Reply, Edit, Delete, Save, "edited {0}", agent label, delete-thread question }
  }
  namespace Dialogs {
    class IDialogService { CHANGED: + AskComment(vm), ConfirmDeleteThread }
  }
  namespace CoreApi {
    class IOpenSystem {
      <<interface>>
      +ThreadsOn(view)
      +StartThread(place, text)
      +Reply / EditNote / RemoveNote
      +NotesChanged
    }
    class INoteAuthorFinder { <<interface>> }
  }
  App --> GitNoteAuthorFinder
  INoteAuthorFinder <|.. GitNoteAuthorFinder
  GitNoteAuthorFinder --> IGitConfig
  IGitConfig <|.. ProcessGitConfig
  MapLevelViewModel --> CommentThreadsViewModel
  MapLevelViewModel --> CommentMenu
  MapLevelViewModel --> PlanItemRefs
  CommentThreadsViewModel --> IOpenSystem
  CommentThreadsViewModel *-- ThreadMatch
  CommentThreadsViewModel *-- CommentThreadViewModel
  CommentThreadViewModel *-- NoteViewModel
  CommentThreadViewModel --> IOpenSystem
  CommentMenu --> IDialogService
  IDialogService ..> CommentDialogViewModel
  MapCanvas --> CommentMarkerLayout
  CommentMarkerLayout ..> CommentMarker
  MapCanvas --> CommentLayer
  CommentLayer *-- CommentThreadView
  CommentThreadView --> CommentThreadViewModel
```

Notes:

- Each level gives its `ThreadView` (world: null scope; System level: the system; a component's
  level: the component; a code level: its scope box; a flow: its member) and turns a box or line
  into a `NoteTargetRef` through `PlanItemRefs`. A member-use flow node gives its used member; other
  steps give `PlanItemRef.ForFlowStep`. A line gives `NoteLineRef` (its two boxes and its pattern's
  ID from `IOpenSystem.IntegrationPatterns`).
- Comment items, markers and threads show only while a plan is open, and they don't check
  `CanEdit()`, so they work while read only (notes skip the lock).
- `CommentThreadsViewModel` keeps only targets the level draws (`ReplaceBoxes`/`ReplaceLines`
  already leave out hidden, closed and Diffs Only boxes). `CommentMarkerLayout` (plain class, unit
  tested) puts one marker per thread group on its top-left drawn item and counts threads per item;
  inside threads share one marker in the top-right corner of the map view.
- Open threads stay open until their marker is clicked again (Q17); several can be open. Opening
  one highlights its other drawn items (`BoxLook.Highlighted`).
- Writes stay on the UI thread; `ThreadsOn` is read through `MapActivity.RunInBackground` like the
  other map reads.
