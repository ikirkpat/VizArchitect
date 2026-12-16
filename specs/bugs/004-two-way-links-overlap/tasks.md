# Tasks: two links between the same two boxes, one each way, are drawn as two lines (bug 004)

**Focused tests:** `dotnet test <test project> --filter "FullyQualifiedName~<TestClass>"`
(unit: `tests/Apps/VizArchitect.App.Desktop.Tests`; headless UI: `tests/Apps/VizArchitect.App.Desktop.UiTests`)
**Full suite:** `dotnet test VizArchitect.sln`

A RED task whose test fails for the reason it states has succeeded. It isn't a failure to stop on.

## Phase 3: A1 See links both ways (request 1, 1.1, 1.2)

**Goal:** lines between the same two boxes are drawn apart, with their labels apart, whichever way
each runs.
**Test on its own:** `LinkGeometry.SideBySide` with two boxes, no window.

- [x] T001 [A1] RED (unit): `SideBySide_TwoLinesRunningOppositeWays_AreApartWithTheirLabelsApart` and `SideBySide_ThreeLinesBothWays_AreEvenlySpaced` in `tests/Apps/VizArchitect.App.Desktop.Tests/Map/LinkGeometryTests.cs`. Fail today: `LinkGeometry.SideBySide` doesn't exist (won't compile).
- [x] T002 [A1] GREEN: add `src/Apps/VizArchitect.App.Desktop/Map/SideBySideLine.cs` (ends and label spot) and `LinkGeometry.SideBySide(from, to, index, count, runsBack)` in `src/Apps/VizArchitect.App.Desktop/Map/LinkGeometry.cs`: a line that runs back has its side offset flipped and its label share counted from the pair's first box.
- [x] T003 [A1] REFACTOR: review T002; no cleanup needed (one small method built on the existing `SideOffset`, `LineEnds` and `LabelSpot`).

## Phase 4: A2 Pick a link (request 2)

**Goal:** the map draws a two-way pair as two lines apart, so a click on each picks that link.
**Test on its own:** the world view with the shop and the payment service linked both ways.

- [x] T004 [A2] RED (headless UI): `TwoSystemsLinkedBothWays_DrawTwoLinesThatCanEachBeClicked` in `tests/Apps/VizArchitect.App.Desktop.UiTests/WorldLinkTests.cs`. Fails today: both lines share one path and label spot, so clicking the second line's label selects the first link.
- [x] T005 [A2] GREEN: in `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Links.cs`, `AddSideBySide` lays out each line with `LinkGeometry.SideBySide`, passing whether it runs back (`RunsBack`: its source is the second box in `PairKeyOf`'s order).
- [x] T006 [A2] REFACTOR: in `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Links.cs`, `PairKeyOf` orders the two keys with `RunsBack`, so the pair's order is defined once. Re-run the link UI tests and `LinkGeometryTests`.

## Dependencies

- A1 (Phase 3) stands alone: the geometry, tested without a window.
- A2 (Phase 4) builds on A1: the canvas uses `SideBySide`, and the click test needs the lines apart.
- Request action 3 (act on a picked link) is unchanged and needs no task.

**Implementation strategy:** geometry first (A1), then the canvas and its headless UI test (A2).

**Suites not used:** integration (no file or disk change), performance (one comparison per line),
release (no dependency change), Core unit tests (no Core change).

## Completion checks

- [x] C1 every action with a flow chart has a phase.
- [x] C2 every class, table, endpoint and chosen decision option in the design has a task.
- [x] C3 every task traces back to the design, a decision or an answered open question.
- [x] C4 every change to behavior is covered test-first: a RED task (or a marked guard test) before its GREEN task, and a REFACTOR task after it, as step 2 lays out.
- [x] C5 every change has a RED task in each test suite whose When to use calls for one, and every RED task names its suite.

Checked after the run: see-links-both-ways is Phase 3 and pick-a-link Phase 4 (C1).
`LinkGeometry.SideBySide`, `SideBySideLine` (T002) and `MapCanvas.RunsBack`, `AddSideBySide`
(T005) (C2); no tables, endpoints or decisions. Unit (T001) for the geometry, and headless UI
(T004) because what the map shows changes (C5). The desktop component doc was updated in the
finish step; no domain change. Built differently from the plan: `PairKeyOf` now orders the pair
with `RunsBack` (T006), so the order is defined once.
