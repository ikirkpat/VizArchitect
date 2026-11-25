# D3: How does the app learn which build units can be the target while linking?

## Decision (2026-11-25)

**Ask once when linking starts.** `IOpenSystem.LinkTargetsFor` returns the pairs and a verdict per build unit; pointer moves look it up.

## What this decision is solving

While linking, each build unit under the pointer shows the target look (with its paired target
point's icon) or the not-allowed look with a reason, such as "This would make a loop" or "Already
linked" (request breakdown 4, 4.1.3). Those verdicts come from domain rules: the pairs in a
pattern, the loop check, and the one-link-per-pair rule. Activating on empty space also needs to
know which target point and pattern the new build unit is linked through (6.1).

| Current state | Where |
|---|---|
| The app reads the system only through `IOpenSystem.Current` and a few reads (`CodeLocation`, `CodePathFor`) | `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:20` |
| Domain rules live in Core and throw `DomainRuleException`; view models check only what a screen needs | `docs/architecture/components/vizarchitect-app-desktop/conventions.md`, "Thematic Rules" |
| The canvas asks the level view model about boxes on every pointer move today only for panning and dragging, not Core | `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.cs:225` |

## What's fixed

- The rules are in `SoftwareSystem` (D1). `AddIntegration` still checks them all and throws
  `DomainRuleException`, whatever the app was told before.
- The app never works out loops or duplicates itself.
- The reason text is written by Core, for the user, like every rule message.
- Linking state (source, source point, the verdicts) is held by the component level's view model.
  The canvas only draws it and reports pointer input.

## The question

> "Does the app ask Core once, when linking starts, for a verdict on every build unit, or ask about
> each build unit as the pointer reaches it?"

## Why it matters

The canvas must answer "target or not, and why" as the pointer moves, smoothly (request NFR
"Smooth to link"). The desktop conventions say product logic stays in Core, behind Core.Api, with
one method per user action and reads returning DTOs. The shape decides how many Api members there
are and how often the canvas calls through to Core.

## Options

| Option | File | Summary |
|---|---|---|
| Ask once when linking starts | [ask-once.md](ask-once.md) | `IOpenSystem.LinkTargetsFor(componentId, buildUnitId, sourcePointId)` returns `LinkTargetsDto`: the pairs for that source point, and a verdict (target point, pattern, or reason) per build unit on the level. |
| Ask per build unit | [ask-per-target.md](ask-per-target.md) | `IOpenSystem.CheckLink(componentId, sourceId, sourcePointId, targetId)` returns `LinkCheckDto` each time the pointer reaches a new build unit, plus `PairsFor(sourcePointId)` for empty space. |

## Recommendation

**Ask once when linking starts.** Nothing changes during linking, so one answer stays right until
it ends. Pointer moves then only look up a dictionary, which keeps the arrow smooth. It also gives
the empty-space path its pair from the same call. Asking per build unit would be the better choice
if a level could hold so many build units that checking them all at once took noticeable time.
