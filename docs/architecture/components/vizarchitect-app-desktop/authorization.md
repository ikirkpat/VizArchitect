# Authorization

How the VizArchitect desktop app decides what each caller is allowed to do: how a caller is
understood in terms of what it may access, where the code that makes that decision lives, how it's
triggered, how a refusal reaches the caller, and how all of it is tested.

**The app has no authorization.** It's a desktop app run by one person on their own machine, with
no accounts, no sign-in, no server and no network calls. Whoever runs it can do everything it
offers. The sections below say so plainly, so a reader doesn't go looking for checks that don't
exist. What the user can reach on disk is decided by the operating system's own file permissions,
not by the app.

## Conceptual Model

There is one kind of caller: the person running the app.

| Caller | Identified by | Access granted by | Scoped to |
|---|---|---|---|
| Local user | Nothing — the app doesn't identify the user | Running the app | Every system folder they pick and their own app-data settings file, as far as the OS lets their account read and write them |

There are no roles, permissions, admins or shared access. Sharing a system folder with other
people (through git, a file share, a zip) happens outside the app
([discovery Q13](../../../product/discovery/general.md)), and each person then opens it in their own copy
of the app.

## Code Architecture

### Authentication and Authorization

None. There's no sign-in step, no user object and no identity anywhere in the app or in
`VizArchitect.Core`.

### Where Authorization Logic Lives

Nowhere: there are no permission checks. The checks the app does make are domain rules (in
`VizArchitect.Core`'s `Systems/`, thrown as `DomainRuleException`) and folder checks (whether a
folder can take a new system, `JsonSystemFolderStore.CheckFolder`). Neither is about who the user
is.

### How the Checks Are Built

There are no authorization checks to build. If accounts or shared access are ever added, this
section needs writing from scratch.

### Where Checks Are Triggered

Not applicable. Every entry point is a menu item, button or dialog in the one window, and all are
open to whoever runs the app.

```mermaid
sequenceDiagram
    actor User
    participant App as MainWindowViewModel
    participant OS as Operating system file permissions

    User->>App: File → Open system
    App->>OS: read the picked system folder (through VizArchitect.Core)
    alt the OS allows the read
        OS-->>App: files
        Note over App: system opens, with no app-level permission check
    else the OS refuses
        OS-->>App: UnauthorizedAccessException
        Note over App: not an app authorization check, see Open Questions
    end
```

### How Failures Are Reported

The app never refuses an action for permission reasons. The only "not allowed" the user can see
comes from the operating system:

| Case | What the user sees |
|---|---|
| OS refuses a write during File → Save or Edit → Edit System Code Location | An error message box (`IDialogService.ShowError`); for a save, the unsaved work is kept |
| OS refuses a read during File → Open system | Not handled yet — see [Open Questions](open-questions.md) |

## Testing

Nothing tests authorization, because there is none.

| Test suite | What it checks | Where |
|---|---|---|
| [Integration Tests](../../test-suites/integration-tests/README.md) | Not authorization, but closest to it: a save to a folder that can't be written throws and leaves existing files whole | `tests/Core/VizArchitect.Core.IntegrationTests/Storage/JsonSystemFolderStoreTests.cs` |

New entry points don't need authorization tests until the app gains accounts or shared access.
