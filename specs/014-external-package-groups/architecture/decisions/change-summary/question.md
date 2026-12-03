# D5: Where does a toast learn what a change just did?

## Decision (2026-12-03)

**B. Core describes, the desktop words it.**

## What this decision is solving

Every change to the system or the open plan made in the desktop app shows one toast saying what it
did, naming the plan when one is open, summing up actions that change several things, and covering
only what succeeded when part of an action is refused (request 9, OQ21–OQ26). A reload caused by
another app shows one toast too (OQ27).

| Today | Where |
|---|---|
| Writes return nothing; screens re-read on `Changed` | `docs/conventions/code-style.md` ("Write operations … don't return a result") |
| `Changed` carries only an optional ID change | `src/Core/VizArchitect.Core.Api/OpenSystemChangedEventArgs.cs` |
| Raised in one place in the Api adapter | `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:611` |
| `FolderChanged` is raised after another app's save is reloaded | `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:22`, `OpenSystemApi.cs:603` |
| The desktop shows only errors, through `IDialogService` | `docs/architecture/components/vizarchitect-app-desktop/conventions.md` |

## What's fixed no matter which option

- The desktop gets a new port, `IToastService` (like `IDialogService`), implemented over Avalonia's
  window notification manager: toasts stack, fade after a few seconds and can be closed early.
- Every toast's words are `const` format strings in a new desktop text class, `ToastText`.
- `FolderChanged` shows one "changed by another app and reloaded" toast.
- Panning, opening boxes, selecting and layout drags never reach Core, so they never toast.
- The command-line app doesn't change.

## The question

> "Should each desktop command word its own toast from what it asked Core to do, or should Core say
> what each change did and the desktop word it in one place?"

## Why it matters

The code style convention says write operations return nothing so callers don't have to know
exactly what changed, and screens learn about changes through `Changed`. A toast is exactly
"knowing what changed", so where that knowledge lives decides whether ~40 commands each word their
own message, or one place does, and whether the message reflects what really happened (for example,
how many items a batch removal actually removed).

## Options

| Option | File | Summary |
|---|---|---|
| A. Each command words its toast | [command-words-it.md](command-words-it.md) | After a write returns, the command calls `IToastService.Show` with text built from its own inputs. |
| B. Core describes, the desktop words it | [core-describes.md](core-describes.md) | `OpenSystemChangedEventArgs.Summary` (`ChangeSummaryDto`: what was done, to what, how many, under which plan); one desktop class, `ToastWording`, turns it into text on every `Changed`. |

## Recommendation

**B. Core describes, the desktop words it.** It follows the convention (the caller doesn't need to
know what changed; `Changed` tells it), covers every change in one place including generation and
any future change kind, and reports what actually happened rather than what was asked. A would be
the better choice if toasts were wanted for only a handful of actions.
