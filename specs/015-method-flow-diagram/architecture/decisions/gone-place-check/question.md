# D7: How does Back or Forward find out a place no longer exists before leaving where the architect is?

## Decision (2026-12-04)

Decided: C. Show it, then come back. A place whose level the map has already dropped or closed is still caught before showing it, with no flash (see "Fixed whatever is picked"). The user prefers this behavior; the request's OQ36 answer and breakdown 9.6 were refined to match.

## What this decision is solving

When a place in the history is gone (its component removed, its type refreshed away, its planned
method's plan closed), Back or Forward must stop, say so, stay put, and drop the place (OQ36,
OQ38). The map often learns that a place is gone only when it shows it.

| Today | Where |
|---|---|
| A removed component's level is dropped straight away, when the system changes | `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs:548` |
| A code level finds out its scope is gone only when it reloads, and levels reload only while shown. Then the map closes it and goes up to its component | `CodeLevelViewModel.cs:79`, `:200`; `SystemMapViewModel.cs:648`, `:667` |
| A flow level finds out its member is gone when `MethodFlowFor` throws `DomainRuleException` | `MethodFlowLevelViewModel.cs:205`; `src/Core/VizArchitect.Core/Flows/MethodFlowBuilder.cs:53` |

## Fixed whatever is picked

- The world view and the system level are never gone.
- A place whose level the map has already dropped or closed is gone, with no read needed.
- The check runs through `MapActivity`, so the loading bar shows after 250 ms.
- When gone: show `MapText.PlaceGone` through `IDialogService.ShowError`, stay on the level shown,
  and drop the place, so the next Back moves past it.

## The question

> "Before showing a place from the history, how does the map find out whether it still exists?"

## Why it matters

The [desktop conventions](../../../../../docs/architecture/components/vizarchitect-app-desktop/conventions.md)
say Core works out what a level shows, and slow reads run off the UI thread. The
[Core.Api module doc](../../../../../docs/architecture/modules/VizArchitect.Core.Api.md) wants one
method per user action. The request says the architect stays where they are (OQ36), so the map
mustn't show the gone place first.

## Options

| Option | File | Summary |
|---|---|---|
| A. The level's own read | [level-read.md](level-read.md) | Each level can check itself with the read it already uses (`CodeMapFor`, `MethodFlowFor`) before it's shown. |
| B. A new Core read | [core-read.md](core-read.md) | `IOpenSystem.HasPlace(CodeScopeRef or member)` answers yes or no from the read snapshot. |
| C. Show it, then come back | [show-and-return.md](show-and-return.md) | Show the place as today. If its reload finds it gone, go back to where the architect was and say so. |

## Recommendation

**A.** It uses the reads that already decide whether a level can show anything, so "gone" means
exactly what the level would find. It needs no new Core API. The cost is a second read when the
place is shown, which is small now that flows start collapsed. B is better if that second read
ever gets too slow. C is the least code, but it briefly shows the gone place, which goes against
"stay where they are".
