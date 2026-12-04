# D2: How does a desktop level keep Diffs Only's hiding apart from Hide?

## Decision (2026-12-04)

Decided: A. Work it out on every reload.

## What this decision is solving

Under Diffs Only a level hides nodes for two reasons: the box menu's Hide, and Diffs Only. They
behave differently: turning Diffs Only off undoes only its own hiding (request 5.1), Diffs Only
follows plan changes right away (4.3), and nodes the user brings back stay shown (5.1, 7.1).

| Today | Where |
|---|---|
| Each level keeps one `hidden` list of `HiddenBoxViewModel`, in the order hidden | `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs:26`, `:127` |
| `ReplaceBoxes` leaves out hidden boxes (and their insides); `ReplaceLines` leaves out lines to them | `MapLevelViewModel.cs:876`, `:897` |
| Hide, Show Hidden… and Show All Hidden change that list | `MapLevelViewModel.cs:1170`, `:1206`, `:1213`, `:570` |
| The View toggles live on `SystemMapViewModel` and reach levels through `CodeShowOptions` | `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs:645`, `CodeShowOptions.cs` |

## Fixed whatever is picked

- Diffs Only is one on/off flag for the whole map (request 4.1), on `SystemMapViewModel`, shown
  as a check item in the View menu only while a plan is open (1.2).
- Core marks which boxes are outside the diffs (D1).
- Hidden state stays screen state: kept while the system is open, never saved.

## The question

> "Does a level work out Diffs Only's hiding fresh on every reload, or write Diffs Only's picks into
> its hidden list, tagged with why?"

## Why it matters

The desktop conventions say screens re-read what they show on `Changed` and "a command doesn't
patch its own screen state from the result of a change"
(`docs/architecture/components/vizarchitect-app-desktop/conventions.md`). Code Style asks for
plain, explicit code.

## Options

| Option | File | Summary |
|---|---|---|
| A. Work it out on every reload | [worked-out.md](worked-out.md) | The `hidden` list stays Hide's only. On reload, while Diffs Only is on, the level also hides boxes Core marks outside, except a per-level `shownByHand` set. |
| B. Tagged hidden list | [tagged-list.md](tagged-list.md) | Diffs Only writes its picks into `hidden`, each tagged "by Diffs Only"; every reload adds and removes tagged entries to match the marks. |

## Recommendation

**A.** Nothing has to be kept in step: the marks come fresh from Core on every reload, so plan
changes show right away, and turning Diffs Only off is just clearing a flag. B makes every reload
rewrite saved screen state, which is the patching the conventions warn against. B would be better
only if Diffs Only had to stay fixed when the plan changes, which request 4.3 rules out.
