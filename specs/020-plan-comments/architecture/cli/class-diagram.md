# Class diagram: VizArchitect.App.Cli

```mermaid
classDiagram
  namespace Startup {
    class Startup { CHANGED: options.NoteAuthorFinder = new GitNoteAuthorFinder(...) }
  }
  namespace Commands {
    class CommandTree { CHANGED: adds CommentCommands }
    class CommentCommands {
      NEW
      +Build() Command
      -BuildList()
      -BuildShow()
      -BuildAdd()
      -BuildReply()
      -BuildEdit()
      -BuildRemove()
    }
    class OptionNames { CHANGED: + Message, On, Waiting, Inside }
    class CommandFailures { CHANGED: + Notes (usage, rule, folder, disk; never locked) }
    class ResultFields { CHANGED: + thread list and thread fields }
  }
  namespace Running {
    class SystemFolderRunner {
      CHANGED
      +ChangeNotes(call, write, answer) int
    }
    class ScopeText { CHANGED: + line:<pattern>:<from>-><to>, note targets }
    class GitNoteAuthorFinder {
      NEW
      +AuthorFor(codeLocationPath) NoteAuthorDto
    }
    class IGitConfig {
      <<interface>>
      NEW
      +UserEmail(folder) string?
    }
    class ProcessGitConfig { NEW }
  }
  namespace Output {
    class OutputMapper { CHANGED: ThreadListOf, ThreadOf }
    class ThreadListOutput { NEW: threads }
    class ThreadSummaryOutput { NEW: id, on, inside, author, replyCount, lastReplyBy }
    class SingleThreadOutput { NEW: thread }
    class ThreadOutput { NEW: id, on, inside, notes }
    class NoteOutput { NEW: id, author, writtenAt, editedAt, text }
    class AuthorOutput { NEW: name, isAgent }
  }
  namespace Text {
    class CliText { CHANGED: comment group, verbs, options, result descriptions }
  }
  namespace CoreApi {
    class IOpenSystem {
      <<interface>>
      +Threads(filter)
      +Thread(id)
      +StartThread / Reply / EditNote / RemoveNote
    }
    class INoteAuthorFinder { <<interface>> }
  }
  CommandTree --> CommentCommands
  CommentCommands --> SystemFolderRunner
  CommentCommands --> ScopeText
  CommentCommands --> OutputMapper
  SystemFolderRunner --> IOpenSystem
  INoteAuthorFinder <|.. GitNoteAuthorFinder
  GitNoteAuthorFinder --> IGitConfig
  IGitConfig <|.. ProcessGitConfig
  Startup --> GitNoteAuthorFinder
  OutputMapper ..> ThreadListOutput
  OutputMapper ..> SingleThreadOutput
  ThreadListOutput *-- ThreadSummaryOutput
  SingleThreadOutput *-- ThreadOutput
  ThreadOutput *-- NoteOutput
  NoteOutput --> AuthorOutput
  ThreadSummaryOutput --> AuthorOutput
```

Notes:

- `ChangeNotes` opens the system and the named plan, runs one note write, prints, and closes, with no
  `Save` and no edit lock, the same shape as `ChangeThisMachine`. So a comment command never fails
  as `locked`, even while the desktop has unsaved work.
- `ProcessGitConfig` is a second copy of the desktop's (D4 chose each app finding its own author).
