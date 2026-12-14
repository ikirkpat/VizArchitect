## Decision (2026-12-14)

A. Second mark.

# D1: How does Core tell the desktop which boxes Primarily Nodes hides?

## What this decision is solving

With Primarily Nodes on, Show Only Diffs must also hide the unchanged target of a changed line that
comes from a diff node, plus anything kept only because it holds such a target. Today Core works
out one answer per box, and the desktop just hides the boxes Core marks.

| Today | Where |
|---|---|
| One rule decides what stays: diff boxes, both ends of a changed line, holders | `src/Core/VizArchitect.Core/Planning/DiffFocus.cs:99` (target kept at `:112`) |
| Each box carries one mark, `IsOutsideDiffs` | `src/Core/VizArchitect.Core.Api/CodeBoxDto.cs:49`, `FlowNodeDto.cs:42`, `SystemDto.cs:40`, `ExternalSystemDto.cs:18` |
| Code reads set the mark from the focus result | `src/Core/VizArchitect.Core/ApiAdapters/OpenSystemApi.cs:131`, `CodeMapMapper.cs:123` |
| The world level's marks come with `Current`, which takes no request | `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:34`, `ApiAdapters/SystemMapper.cs:39` |
| A desktop level hides marked boxes while Diffs Only is on | `src/Apps/VizArchitect.App.Desktop/ViewModels/MapLevelViewModel.cs:1632` |

## What's fixed either way

- Core keeps owning the rule. The desktop conventions say levels "don't work out which boxes Diffs
  Only hides; Core marks them" (`vizarchitect-app-desktop/conventions.md:504`). Working it out in
  the desktop isn't an option.
- `DiffFocus` gains a "primarily nodes" mode: a changed line keeps its unchanged **source** but not
  its unchanged **target** (request Q4). Holders work as they do today.
- Primarily Nodes is a desktop View setting on `SystemMapViewModel`, set on every level like
  `IsDiffsOnly`, copied to new windows in `MapViewState`, never saved.
- The command-line app doesn't change (request Q7).

## The question

> "Does Core send both answers on every box, or does the desktop ask for the one it wants?"

## Why it matters

The Core.Api module doc says every DTO a front end shows carries what it needs to draw itself, and
reads stay plain records with defaulted fields (`docs/architecture/modules/VizArchitect.Core.Api.md:35-46`).
The world level reads `Current`, which has no request to carry a flag. So the choice decides
whether `IOpenSystem` changes shape or only the DTOs grow.

## Options

| Option | File | Summary |
|---|---|---|
| A. Second mark | [second-mark.md](second-mark.md) | Every box gets `IsOutsideDiffs` and a new `IsOutsidePrimaryDiffs`. The desktop picks one. |
| B. Request flag | [request-flag.md](request-flag.md) | `CodeMapRequest` and `MethodFlowRequest` get `PrimarilyNodes`; `IsOutsideDiffs` follows it. The world still needs a second mark, since `Current` has no request. |

## Recommendation

**A. Second mark.** It works the same on every level, the world included. `IOpenSystem` keeps its
shape, and flipping Primarily Nodes needs no new request field. B only saves one field on code
boxes, and still needs A's second mark on the world. B would be better only if marking both
answers became slow on very large levels, and `DiffFocus` already walks every line once.
