## Decision (2026-12-15)

B. One marks value.

# D2: How does Core tell the desktop what Show Only Diffs keeps while Show Removed is off?

## What this decision is solving

With Show Removed off, Show Only Diffs must also drop an unchanged box that a removed line alone
joins to a diff box (request 5.3, Q10). That changes which boxes Show Only Diffs keeps, so Core has
to work it out (the desktop doesn't work out what Show Only Diffs hides). Today each box carries
two answers, one per Primarily Nodes setting. Show Removed doubles that to four.

| Today | Where |
|---|---|
| One pass works out two kept sets: plain and primary | `src/Core/VizArchitect.Core/Planning/DiffFocus.cs:101` |
| The result carries both | `src/Core/VizArchitect.Core/Planning/DiffFocusResult.cs:15` |
| Each box carries `IsOutsideDiffs` and `IsOutsidePrimaryDiffs` | `src/Core/VizArchitect.Core.Api/CodeBoxDto.cs:50-52`, `FlowNodeDto.cs`, `SystemDto.cs`, `ExternalSystemDto.cs` |
| The desktop picks the mark in force | `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs:1671` |
| A rolled-up line is "removed" when every *changed* link is removed, even with unchanged links in it | `src/Core/VizArchitect.Core/Planning/PlanStatusSet.cs:40` |

## What's fixed either way

- Core keeps owning the Show Only Diffs rule (`vizarchitect-app-desktop/conventions.md:505`).
  With Show Removed off, `DiffFocus` treats removed boxes as not diffs, and ignores lines that are
  wholly removed or touch a removed box.
- A code line gets a new `IsWhollyRemoved` flag: every link it stands for is removed (request Q9).
  Its `PlanStatus` can't say that, and changing how lines are colored is out of scope. World and
  System-level hand-made lines are one link each, so their `PlanStatus` is enough.
- The desktop hides removed boxes by their `PlanStatus` (Core already marks everything inside a
  removed item as removed), and wholly removed lines by the new flag.
- Show Removed is a View setting on `SystemMapViewModel`, like Primarily Nodes (request Q12).
- `IOpenSystem` keeps its shape. As in D1, `Current` has no request, so no request flag.

## The question

> "Do the two new answers go on each box as two more marks, or do all four go into one small value?"

## Why it matters

The Core.Api module doc says reads are plain records with defaulted fields, and every DTO carries
what a front end needs to draw it (`docs/architecture/modules/VizArchitect.Core.Api.md:35-46`).
Both options follow that. The choice decides how many fields the four box DTOs grow, and whether
the two marks shipped with Primarily Nodes change shape. (Only the desktop and the test fakes read them; the command-line app's diffs-only read leaves boxes out in Core instead.)

## Options

| Option | File | Summary |
|---|---|---|
| A. Two more marks | [more-marks.md](more-marks.md) | Add `IsOutsideDiffsLessRemoved` and `IsOutsidePrimaryDiffsLessRemoved` next to the two marks today. |
| B. One marks value | [marks-value.md](marks-value.md) | Replace the two marks with one `DiffMarksDto` holding all four answers. |

## Recommendation

**A. Two more marks.** It extends D1's choice the same way, changes nothing that already ships. B is tidier to read, but it reworks fields shipped a day
ago, and every desktop test and fake that sets them, for no change in behavior. B would be better if
more Diffs settings that change what's kept are planned soon.
