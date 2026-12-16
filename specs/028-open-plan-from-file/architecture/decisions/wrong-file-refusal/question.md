# D2: Where do File → Open…'s file routing and its "wrong kind of file" message live?

## Decision (2026-12-16)

**A. View model refuses.** No amendment.

## What this decision is solving

File → Open… takes a `.vas` or a `.vap` file. Anything else is refused with a message naming both
(request 2.1). Today only `.vas` is accepted, and the refusal comes from Core.

| Today | Where |
|---|---|
| Startup file routed by extension, in the view model | `AppSessionViewModel.IsPlanFile`, `src/Apps/VizArchitect.App.Desktop/ViewModels/AppSessionViewModel.cs:308` |
| Refusal of a non-`.vas` file, from Core | `JsonSystemFolderStore.NotASystemFileMessageFormat`, `src/Core/VizArchitect.Core/Storage/JsonSystemFolderStore.cs:49` |
| The extensions | `SystemFileFormat.Extension`, `PlanFileFormat.Extension` (Core.Api) |

## Fixed either way

- `.vas` goes to the open-a-system flow and `.vap` to the open-a-plan-file flow.
- Core's own message for a non-`.vas` system file stays as it is: the command-line app uses it for
  `--system`.
- The picker filters to `.vas` and `.vap`, so the message shows only when the user gets past the
  filter (by typing a name, or choosing "all files" on some systems).

## The question

> "Should the desktop view model refuse a file that's neither `.vas` nor `.vap` with its own
> message, or should Core.Api gain a member that sorts the file and throws the refusal?"

## Why it matters

The desktop conventions say "Messages about broken rules or unreadable folders come from Core's
exceptions" and that product rules go to Core (`conventions.md`, *Text the user sees* and
*Thematic Rules*). The domain doc records this as a System File rule. But which files one menu item
takes is also a screen choice, and the view model already routes the startup file by extension.

## Options

| Option | File | Summary |
|---|---|---|
| A. View model refuses | [view-model-refuses.md](view-model-refuses.md) | The view model routes by extension and shows a new `DialogText` message for anything else. |
| B. Core sorts the file | [core-sorts-file.md](core-sorts-file.md) | New `ISystemSessions.KindOfFile(path)` returns system or plan file, or throws `SystemFolderException` with the message. |

## Recommendation

**A. The view model refuses.** It follows the startup file's routing, which already sorts by extension
in the view model. It needs no new Core.Api member for a check that can't touch a file. B is the
better choice if we expect the command-line app to get a single "open either kind" option later, so
the rule would have two users.
