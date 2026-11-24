# D5: How is the desktop app's screen code organized?

## Decision (2026-11-24)

**MVVM with CommunityToolkit.Mvvm.**

## What this decision is solving

The desktop app needs a main window with a File menu, dialogs (new system, component details,
save/discard/cancel, errors), the System-level map, and a status bar. Its code needs a structure.

| Current state | Where |
|---|---|
| Built with Avalonia; our own canvas control; MSAGL for layout | `docs/product/design-notes.md:220-236` |
| Follow S.O.L.I.D.; write tests for new functionality | `docs/conventions/code-style.md:10`, `:23` |
| No code exists yet | — |

## What's fixed

- Avalonia 12, our own Skia-drawn `MapCanvas` control, MSAGL to place the boxes (D5 design note).
- All product logic stays in Core; the app only turns user input into Core calls and shows results.
- File pickers and message boxes go through an app-side `IDialogService`, so screen logic can be
  tested without real windows.

## The question

> "Which pattern and helper library organize the app's screens?"

## Why it matters

Every later screen (drill-down, planning, search) will follow this pattern, so it's costly to
change. The code style asks for tests on new functionality (`docs/conventions/code-style.md:23`),
and screen logic is only easy to test if it lives outside the window classes.

## Options

| Option | File | Summary |
|---|---|---|
| MVVM with CommunityToolkit.Mvvm | [mvvm-community-toolkit.md](mvvm-community-toolkit.md) | View models (screen logic) apart from views; the toolkit writes the change-notification code. |
| MVVM with ReactiveUI | [mvvm-reactiveui.md](mvvm-reactiveui.md) | Same split, built on reactive streams. |
| Code-behind | [code-behind.md](code-behind.md) | Screen logic in each window's own code file. |

## Recommendation

**MVVM with CommunityToolkit.Mvvm.** It keeps screen logic testable without Avalonia, and the
toolkit is plain C# with little to learn, which fits "don't get fancy with the language"
(`docs/conventions/code-style.md`). ReactiveUI is the better pick if the app grows a lot of
event-driven behavior, such as live refresh as files change.
