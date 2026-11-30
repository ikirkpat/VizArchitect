# D1: How does a pattern say what it may join and who may make its links?

## Decision (2026-11-30)

**Two plain settings, amended.** See [two-settings.md](two-settings.md). The amendment:

- `MadeBy` is renamed **`Origin`**, with two values only: **`Explicit`** (made by hand or found in
  code: every pattern today) and **`RollUpOnly`** ("references"). There's no "found in code"
  value.
- The problem a "found in code" value would have solved (a hand-made "calls" link between build
  units, and "reference" offered when drawing a link on a build unit) is removed at its source
  instead: request OQ13 was revised so "references" pairs its own points, "referrer" →
  "referenced", and "reference" → "target" stay on types and members only. The existing rule that
  links touching code come only from the code keeps covering "calls", "inherits" and
  "implements".
- **`NeedsCodeEnd`** stays as a plain setting, true only for "references".

## What this decision is solving

The request spreads the "reference" and "target" points to every namespace, code folder, code
file, type, member, build unit and external package (OQ13), and adds "references" on them. Two
rules then can't be told from the points alone:

- "References" needs at least one code-level end (OQ10). Without that rule, two build units match
  "references" before "package reference" when a link climbs its chain, and MiRead's build units
  would get "references" lines.
- Some patterns can't be made by hand: "calls", "inherits" and "implements" come only from code,
  and "references" is never made at all (request 2.4). Today the hand-link check refuses them only
  because their ends are code. Once build units carry "reference", a hand-made "calls" link
  between two build units would pass, and the link-drawing menu on the component level would offer
  the "reference" point.

| Current state | Where |
|---|---|
| A pattern is an ID, a name, its pairs, whether it blocks loops, and its arrowhead | `src/Core/VizArchitect.Core/Systems/Integrations/IntegrationPattern.cs:19` |
| A point lists the item kinds it may be on | `IntegrationCatalog.cs:283` (`AddCodePattern`), `SourceIntegrationPoint.IsAllowedOn` |
| Hand-made links are refused only when an end is code | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Integrations.cs:160` (`RequireNotCode`) |
| Found code links are checked for points and pair only | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.Code.cs:200` (`RequireCodeLinkFits`) |
| The link-drawing menu lists every automatic point on the item's kind | `IntegrationCatalog.cs:112` (`SourcePointsOn`) |

## What's fixed

- The rules live on the pattern, in `Systems/Integrations/`, as domain knowledge, and are checked
  in `SoftwareSystem` like every other link rule (`docs/architecture/modules/VizArchitect.Core.md`).
- `ItemKind` gains `Namespace`, `CodeFolder`, `CodeFile` and `ExternalPackage`, so points can name
  them.
- Each pattern gains `RollsUpInto: ItemId?`, and the catalog works out the roll-up for two box
  kinds. Neither option changes that.

## The question

> "Do we add two plain settings to a pattern (who makes its links, and whether it needs a code
> end), or one general join rule listing the end kinds it may join?"

## Why it matters

`docs/conventions/code-style.md` asks for explicit code over clever constructs, and for DRY: the
points already say which item kinds a pattern can join, so a second, general rule overlaps them.
Both options follow the conventions; they differ in how much they plan ahead. Built-in
patterns are code today, but user-defined patterns are planned (Integration Pattern doc, "Watch
out"), and whatever we add here is what their creators will fill in.

## Options

| Option | File | Summary |
|---|---|---|
| Two plain settings | [two-settings.md](two-settings.md) | `MadeBy` (`Hand`, `Code`, `RollUpOnly`) and `NeedsCodeEnd: bool` on the pattern. |
| General join rule | [join-rule.md](join-rule.md) | `MadeBy` plus `Joins`: the list of (source kind group, target kind group) pairs the pattern allows, e.g. "code → any", "any → code". |

## Recommendation

**Two plain settings.** They say exactly what the request needs in words a pattern's creator will
understand, and each one is checked in one place. The general join rule is better if you expect
user-defined patterns to need other end combinations soon, such as "build unit → system only".
