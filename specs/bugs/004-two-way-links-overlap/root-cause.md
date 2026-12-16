- **Verdict**: valid
- **Severity**: medium — one of the two links can't be seen or picked by clicking, in every map view where two boxes link both ways (so it can't be selected, removed from its menu or commented on from the map). No data is lost or changed. Long-standing: present since lines between the same two boxes were first drawn side by side.

# Root Cause

## Found

Yes

## Summary

The map puts lines between the same two boxes "either way round" into one group, and gives each
line in the group a sideways shift by its place in the group (for two lines: −7 and +7 map units).
But each line works out "sideways" from its own direction, from its source box to its target box.
For two lines that run opposite ways, "sideways" points opposite ways too, so −7 on one and +7 on
the other move both lines to the same side by the same amount: they land on exactly the same path.
Their labels land on the same spot as well, because each label is placed at a share of the way
along its own line (1/3 for the first, 2/3 for the second), and 2/3 of the way from B to A is the
same point as 1/3 of the way from A to B. Lines that run the same way are not affected, which is
why the existing tests (all same-direction) pass.

## Detailed Explanation

How a level's lines are laid out (`MapCanvas.DrawnLines`):

1. Lines are grouped by `PairKeyOf`, which sorts the two box keys so A→B and B→A get the same
   key ("Lines between the same two boxes, either way round, are drawn side by side").
2. `AddSideBySide` walks each group and, for line `index` of `count`, asks
   `LinkGeometry.SideOffset(index, count)`: for a pair, −7 for the first and +7 for the second
   (`LineSpacing` 14).
3. `LinkGeometry.LineEnds(from, to, sideOffset)` moves the line by
   `UnitNormal(from.Center, to.Center) * sideOffset`. `UnitNormal` is the direction from `from` to
   `to`, turned a quarter turn. For B→A it is exactly the negative of A→B's.
4. So A→B moves by `n × −7` and B→A by `−n × +7 = n × −7`: the same shift. Both lines run between
   the same two edge points, one from each end, which is what the user sees as "one line with an
   arrowhead at each end".
5. `LinkGeometry.LabelSpot(ends, index, count)` puts label `index` at `(index + 1) / (count + 1)`
   of the way from the line's start. A→B's label is 1/3 of the way from A; B→A's is 2/3 of the way
   from B, the same point. The labels sit on top of each other.

Picking a line (`MapCanvas.LineAt`) returns the first drawn line near the pointer. Both lines cover
the same full path, so the first line of the pair in the level's line list always wins, anywhere
along the line, near either end or on its label. The other link can never be picked by clicking.
This answers the symptoms' second `[NEEDS CLARIFICATION]`.

`DrawnLines` is used for every map level the canvas draws (world view, system, component and code
levels), so any two boxes with lines both ways overlap: two systems that call each other in the
world view, two build units with links each way, or two types or members that call each other on
a code level. This answers the symptoms' first `[NEEDS CLARIFICATION]` (which other view): every
view.

Evidence: a throwaway unit test in the desktop app's test project
(`tests/Apps/VizArchitect.App.Desktop.Tests/Map/Bug004ReproTests.cs`, deleted afterwards) laid out
a pair exactly as `AddSideBySide` does, with boxes `(0,0,100,50)` and `(300,0,100,50)`: index 0 of
2 from the system to the payment service and index 1 of 2 back. The two lines' ends were equal
(swapped), and the two label spots were `(166.67, 18)` and `(166.67, 18)`, equal apart from
floating-point rounding (the test's exact equality on the labels failed only on the last digit).

Why the existing tests miss it: `LinkGeometryTests` checks `SideOffset(0, 2)` and `SideOffset(1, 2)`
on lines that both run the same way, and the label test spreads labels along one line. No test
lays out two lines that run opposite ways.

## Suspected Code Paths

- `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Links.cs:192-209` — `DrawnLines` groups each level's lines by box pair and lays out each group.
- `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Links.cs:526-561` — `PairKeyOf` groups both directions together; `AddSideBySide` gives each line its offset and label share by its index in the group, not by its direction.
- `src/Apps/VizArchitect.App.Desktop/Map/LinkGeometry.cs:30-50` — `SideOffset` and `LineEnds`: the shift is applied along `UnitNormal(from, to)`, which flips for a line running the other way.
- `src/Apps/VizArchitect.App.Desktop/Map/LinkGeometry.cs:97-102` — `LabelSpot(line, index, count)` measures from each line's own start, so opposite lines' labels meet.
- `src/Apps/VizArchitect.App.Desktop/Map/LinkGeometry.cs:222-226` — `UnitNormal`.
- `src/Apps/VizArchitect.App.Desktop/Map/MapCanvas.Links.cs:660-671` — `LineAt` returns the first line near the pointer, so the hidden one is never picked.
- `tests/Apps/VizArchitect.App.Desktop.Tests/Map/LinkGeometryTests.cs:44-55,148-150` — the existing side-by-side and label tests, all with lines running the same way.

## Root Cause Checklist

- [x] It's a cause, not a symptom: it explains *why* the bug happens, not just *what* happens
- [x] It's backed by evidence: a code path, log line, stack trace, screenshot, or failing test
- [x] It explains every symptom in `symptoms.md` (the Actual Behavior, and why it differs from the Expected Behavior)
- [x] It fits the Reproduction Steps in `symptoms.md`

## Investigation

### Attempt 1 — 2026-12-16

Read how the desktop map lays out lines (`MapCanvas.DrawnLines`, `PairKeyOf`, `AddSideBySide`,
`LinkGeometry`). Lines between the same two boxes are meant to be drawn side by side, and both
directions are grouped together for that, so the side-by-side code does run for a two-way pair. The
shift is the problem: it's worked out from each line's own direction, so the two shifts cancel
out. Proved with the throwaway test described above (deleted). Also confirmed from `LineAt` that
clicking always picks the first line of the pair, and that the same layout serves every map level.
The app wasn't run: the code and the test show the cause directly.
