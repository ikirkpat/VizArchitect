# System Architecture: a command-line app for AI agents

```mermaid
flowchart TB
  Agent([AI agent or person]) -->|runs commands, reads JSON| Cli
  User([Desktop user]) --> Desktop

  subgraph Apps["Front ends"]
    Cli["VizArchitect.App.Cli [NEW]\nSystem.CommandLine, own output records,\nlock / unlock sessions with a token"]
    Desktop["VizArchitect.App.Desktop [CHANGED]\nread-only mode + banner, Take Over,\nreload on outside changes"]
  end

  subgraph Shared["Shared libraries"]
    Api["VizArchitect.Core.Api [CHANGED]\nEditLock, Close, TakeOverEditLock,\nedit sessions, FolderChanged"]
    Core["VizArchitect.Core [CHANGED]\nEditLock (heartbeat), IEditLockStore,\nIFolderWatcher, FolderStamp"]
    Common["VizArchitect.Domain.Common [CHANGED]\nEditLockedException"]
    Net["VizArchitect.CodePort.Net"]
  end

  subgraph Stores["Data stores"]
    Folder[("System folder\n+ .vizarchitect.lock [NEW]: the edit lock record")]
    Settings[("Machine code location settings\nshared by both apps")]
    Code[("The user's code")]
  end

  Cli --> Api
  Desktop --> Api
  Api --> Common
  Core -. implements .-> Api
  Core --> Net
  Core -->|"read; write only while holding the edit lock"| Folder
  Core -->|"take / refresh / let go / break the lock; watch for changes"| Folder
  Core -->|"read and written by both apps; watched"| Settings
  Net -->|read only| Code
```

**Nuances:**
- Each app runs in its own process with its own copy of Core. They share only the files.
- **The edit lock** is `.vizarchitect.lock` in the system folder: a JSON record of the holder
  (`desktop`, `cli-session`, `cli-command`), its ID, machine, since and last activity. Taking it
  creates the file only if it's missing. Only the holder may change the system; every write method
  checks first and throws `EditLockedException` (naming the holder) otherwise.
- **Desktop:** Core takes the lock on the first unsaved change (re-reading the folder first if it
  changed since it was loaded), refreshes it every 30 seconds, and lets go on save or close. While
  another app holds it, the desktop is read-only: every editing command is disabled and a banner
  names the holder and time; for a session, the banner offers Take Over. With nothing unsaved,
  the desktop reloads whenever the folder changes (Core's watcher), keeping the user's place.
- **Command line:** `lock` starts a session and prints its token; commands pass it with
  `--session` or `VIZARCHITECT_SESSION`, refreshing its last activity; `unlock` ends it. A change
  outside a session takes a `cli-command` lock just while it runs. A refused change fails at once
  with `kind: "locked"` and the holder. Reads never take the lock; a read re-reads if the folder's
  stamp changed while it was reading, so it never sees half a save.
- **Stale locks:** a lock is stale when its last activity is older than its limit (2 minutes for
  the desktop or a command, 10 for a session); the next app to take the lock replaces it.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How does the desktop merge the folder's changes into its unsaved work? | [folder-merge](decisions/folder-merge/question.md) | Retired: the request replaced the merge with the edit lock |
| D2 | How does the desktop notice that the folder changed? | [notice-folder-changes](decisions/notice-folder-changes/question.md) | Decided: Core watches the folder |
| D3 | How are writes kept safe when both apps write at once? | [write-safety](decisions/write-safety/question.md) | Decided: Lock file in the folder (carried into the edit lock) |
| D4 | How does the command-line app read its commands? | [command-parsing](decisions/command-parsing/question.md) | Decided: System.CommandLine |
| D5 | What does the command-line app print? | [cli-output-shape](decisions/cli-output-shape/question.md) | Decided: CLI output records |
| D6 | Where do the command-line app's tests go? | [cli-tests](decisions/cli-tests/question.md) | Decided: CLI tests with shared fakes |
| D7 | What does the edit lock file hold, and how is a stale one spotted? | [edit-lock-record](decisions/edit-lock-record/question.md) | Decided: Heartbeat |
| D8 | How are an agent's commands tied to its session? | [session-identity](decisions/session-identity/question.md) | Decided: Session token |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred
  decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an
  API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:**
- C1: the merge flows were removed with D1. New flows were added for the desktop going read-only
  and taking over (5.2–5.3), reloading (5.4), and the agent's session (5.2).
- C2: Edit Lock, the new domain concept, added to the Core class diagram (`EditLock`,
  `EditLockRecord`, `IEditLockStore`).
- C3: `lock` / `unlock` and `--session` added to the CLI contract; `TakeOverEditLock`, `Close`,
  `StartEditSession`, `EndEditSession` and `EditLock` added to the Core.Api contract.
- C4: the merge pieces were removed from the doc changes; the edit lock, its record file and the
  new `EditLockedException` added.
- C5: the lock file in the shared folder breaks the System Folder rule; it's recorded as D3's
  decided exception in the request's domain changes.
- Design gap closed: the desktop takes the lock only after re-reading a folder that changed since
  it was loaded, so its first change can't be made on a stale system.
