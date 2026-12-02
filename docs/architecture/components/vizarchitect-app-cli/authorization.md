# Authorization

How the VizArchitect command-line app decides what each caller is allowed to do: how a caller is
understood in terms of what it may access, where the code that makes that decision lives, how it's
triggered, how a refusal reaches the caller, and how all of it is tested.

**The app has no authorization.** Like the desktop app, it runs on the user's own machine with no
accounts, no sign-in, no server and no network calls: whoever (or whatever agent) runs it can do
everything it offers, as far as the operating system's file permissions allow. The edit lock is
not authorization: it decides which app may change a system right now, not who may. See
[Edit Lock](../../../domain/storage/edit-lock.md).

## Conceptual Model

There is one kind of caller: whoever runs the command, a person or an AI agent.

| Caller | Identified by | Access granted by | Scoped to |
|---|---|---|---|
| Local user or agent | Nothing — the app doesn't identify the caller; a session token names a session, not a person | Running the app | Every system folder whose system file is named with `--system` (or the current folder's) and the user's own app-data settings file, as far as the OS lets their account read and write them |

A session token (`lock`'s `session`) only lets commands share one hold on the edit lock; anyone
holding the token can use it, and the desktop app can take the session over.

## Code Architecture

### Authentication and Authorization

None. There's no sign-in step and no identity in the app or in `VizArchitect.Core`.

### Where Authorization Logic Lives

Nowhere: there are no permission checks. The checks the app's answers report are domain rules
(`rule`), folder checks (`folder`) and the edit lock (`locked`), all made in `VizArchitect.Core`.
None is about who the caller is.

### How the Checks Are Built

There are no authorization checks to build. If accounts or shared access are ever added, this
section needs writing from scratch.

### Where Checks Are Triggered

Not applicable. Every command is open to whoever runs the app.

```mermaid
sequenceDiagram
    actor Caller
    participant Cmd as ComponentCommands
    participant Run as SystemFolderRunner
    participant OS as Operating system file permissions

    Caller->>Cmd: component add billing --name Billing
    Cmd->>Run: Change(...)
    Run->>OS: read and write the system folder (through VizArchitect.Core)
    alt the OS allows it
        OS-->>Run: done
        Note over Run: ok answer, with no app-level permission check
    else the OS refuses
        OS-->>Run: UnauthorizedAccessException
        Note over Run: answer with kind "disk"
    end
```

### How Failures Are Reported

The app never refuses a command for permission reasons. The only "not allowed" a caller can see
comes from the operating system, or from the edit lock, which isn't about who they are:

| Case | What the caller receives |
|---|---|
| OS refuses a read or write | `{ "ok": false, "error": { "kind": "disk", "message": ... } }`, exit 1, from `SystemFolderRunner.Run` |
| Another app holds the edit lock | `{ "ok": false, "error": { "kind": "locked", "message": ..., "lock": { holder, since, machine } } }`, exit 1 |

## Testing

Nothing tests authorization, because there is none.

| Test suite | What it checks | Where |
|---|---|---|
| [Unit Tests](../../test-suites/unit-tests/README.md) | Not authorization, but closest to it: a change refused by the edit lock answers `locked` with the holder, and saves nothing | `tests/Apps/VizArchitect.App.Cli.Tests/Running/SystemFolderRunnerTests.cs` |

New commands don't need authorization tests until the app gains accounts or shared access.
