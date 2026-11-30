# Architecture doc changes

No new service, module or test suite. `services.md`, `service-level-diagram.md` and
`external-dependencies.md` don't change. The changes are inside existing module and component
docs.

## `modules/VizArchitect.Core.md`

**`Systems/`**, the `Systems/Integrations/` sentence becomes:

> `Systems/Integrations/` holds the built-in integration catalog (`IntegrationCatalog.BuiltIn`,
> `SourceIntegrationPoint`, `TargetIntegrationPoint`, `IntegrationPattern`, `IntegrationPair`,
> `PatternPair`), with the `package reference` pattern between build units, the `calls out to`
> pattern between systems, `calls`, `inherits` and `implements` between types and members, and
> `references`, which joins any code-level item to another or to a build unit or package and is
> only ever drawn when links roll up. Each pattern has an `Origin` (`Explicit`, or `RollUpOnly`
> for `references`), `NeedsCodeEnd`, and `RollsUpInto`, the pattern its links roll up into
> (calls, inherits, implements → references → package reference). `RollUpFor` climbs that chain
> to the first pattern that can join two kinds of box; the catalog checks at startup that no chain
> loops. It's fixed in code and never saved, and links refer to its entries by ID.

**`CodeMaps/`**, "links with an end inside a closed box rolled up to the nearest shown boxes as one
line per pair of boxes with no pattern (whatever patterns they follow)" becomes:

> links with an end inside a closed box rolled up to the nearest shown boxes, under the pattern
> `IntegrationCatalog.RollUpFor` picks for the two boxes' kinds, one line per pair and pattern with
> a count and a nested breakdown (the plain line, with no pattern, only when no pattern in the
> chain fits); on a component's level, the saved links that start at its build units, with the
> rolled-up "package reference" lines between the same boxes merged into them (`LineTally`) and a
> missing-reference mark on a rolled-up one with no saved link,

## `modules/VizArchitect.Domain.Common.md`

**The project root**, the `ItemKind` entry becomes "`ItemKind` (the kinds of map item: component,
build unit, system and external system; used by the Api's ID change and link ends, and by Core's
integration points; also namespace, code folder, code file, type, member and external package)",
and add "`PatternOrigin` (whether a pattern's links are explicit, made by hand or found in code, or
roll-up only)" after `IntegrationIcon`.

## `modules/VizArchitect.Core.Api.md`

No change: `CodeLineDto` and `IntegrationPatternDto` are already listed, and their fields aren't.

## `components/vizarchitect-app-desktop/conventions.md`

- The line-menu sentence "a line with a mismatch: Refresh; a rolled-up code line: Show Breakdown,
  which says in a message how many of its links follow each pattern" becomes "a hand-made or saved
  link: Remove; a line with a mismatch: Refresh; a line with rolled-up code links: Show Breakdown,
  which says in a message the saved link it shows, if any, and how many of its links follow each
  pattern, with the found patterns under each pattern they rolled up through".
- "On code levels, links between two boxes that are their own nodes get one labeled line per
  pattern; links with an end inside a closed box roll up into one plain arrow per pair of boxes,
  whatever their patterns, with no label or count." becomes "On code levels, links between two
  boxes that are their own nodes get one labeled line per pattern; links with an end inside a
  closed box roll up into one labeled line per pair of boxes and the pattern Core picks for them
  ("references" between code boxes, "package reference" between build units and packages), with a
  count. On a component's level, a saved link and the rolled-up "package reference" links between
  the same two build units share one line."
- "Selecting a mismatched line shows a warning bar with the other build unit's last-generated time
  and a Refresh button." adds "Selecting a rolled-up "package reference" line between two build
  units with no saved link shows the same bar, saying the project file is missing the reference,
  without a Refresh button."

## `components/vizarchitect-app-desktop/components.md`

- `LinkGeometry.cs` entry: "a rolled-up line (`MapLineViewModel.IsRollUp`: links of any pattern
  from inside closed boxes) has no label or count and the open arrowhead. A mismatched line gets a
  warning marker either way." becomes "a plain rolled-up line (no pattern fits) has no label or
  count and the open arrowhead. A mismatched or missing-reference line gets a warning marker
  either way."
- `ComponentLevelViewModel` row: "the packages its code uses and the rolled-up code lines from
  `CodeMapFor`, and a line per hand-made link" becomes "the packages its code uses and every line
  from `CodeMapFor`: rolled-up code lines and the saved links, merged by Core".
- `MapLineViewModel` row: "its label (the pattern's name, or empty for a roll-up)" becomes "its
  label (the pattern's name, or empty for a plain roll-up)"; "`IsRollUp` for a line rolling up
  links of any pattern from inside closed boxes, drawn as a plain arrow" becomes "`IsRollUp` for a
  line holding links rolled up from inside closed boxes, `IsMissingReference` for a rolled-up
  "package reference" line with no saved link"; "`Breakdown`, its count per pattern" becomes
  "`Breakdown`, its count per pattern, each with the found patterns under it".
