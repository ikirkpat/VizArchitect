# D2: How do levels that aren't on screen keep up with changes?

## Decision (2026-12-02)

A. Each level listens, and reloads only when shown ([level-reloads-when-shown.md](level-reloads-when-shown.md))

## What this decision is solving

Every level opened in the session reloads on every change, including levels not on screen and
levels already closed. The component level behind a class level alone costs about 1.8 s per change
in Debug. The request (breakdown 2.1) only needs a level to be current when the planner goes back
to it.

| Today | Where |
|---|---|
| Each level subscribes to `Changed` in its constructor and never unsubscribes | `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs:48` |
| Every change reloads the level, on screen or not | `MapLevelViewModel.cs:1001–1007` |
| Component and code levels are kept until the system closes | `SystemMapViewModel.cs:127–158` |
| Closing a code level, and a grouping change, only unhook `PropertyChanged` | `SystemMapViewModel.cs:458–462`, `:574` |

## Fixed whichever option is picked

- Only the level on screen reloads after a change. A level the planner goes back to reloads before
  it's shown, through `MapActivity`, so the bar covers it.
- Closed levels stop listening.
- Any change still ends linking.
- Each level keeps its screen state (box spots, expanded boxes) as today.

## The question

> "Who listens for changes: each level, which reloads only while it's on screen, or the system map
> on behalf of the level shown?"

## Why it matters

The desktop's [conventions](../../../../../../docs/architecture/components/vizarchitect-app-desktop/conventions.md)
say: "Each level subscribes to `IOpenSystem.Changed` and reloads itself", and "A view model that
shows the open system subscribes to `IOpenSystem.Changed` and re-reads everything it shows". Both
options are allowed. A keeps the convention as written, with one added rule. B changes who
subscribes.

## Options

| Option | File | Summary |
|---|---|---|
| A. Each level listens, and reloads only when shown | [level-reloads-when-shown.md](level-reloads-when-shown.md) | Levels keep their subscription. A hidden level just marks itself out of date, and reloads when it's shown again. `SystemMapViewModel` sets `IsShown`, and calls `Close()` on levels it drops. |
| B. The system map listens for the level shown | [system-map-reloads-shown-level.md](system-map-reloads-shown-level.md) | Levels stop subscribing. `SystemMapViewModel` holds the one subscription, reloads the shown level, and marks the others out of date. |

## Recommendation

**A.** It keeps the convention that each level reloads itself, and needs only a flag and a
`Close()`. It also keeps "any change ends linking" inside the level, where linking lives. B would
be better if levels later needed to coordinate their reloads, such as sharing one code map.
