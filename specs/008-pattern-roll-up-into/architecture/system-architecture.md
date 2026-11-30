# System architecture: Let each pattern name the pattern its links roll up into

Still one deployed service, `VizArchitect.App.Desktop`, in one process. No new modules or
projects. The change sits mostly in Core: patterns gain three settings (D1), the catalog gains
"references" and works out the roll-up for two shown boxes, and `CodeMapBuilder` uses that
instead of the plain line. On the component level, Core now also draws the saved build-unit links
and merges them with rolled-up "package reference" lines, so the app gets every line from one
call and no longer adds the saved links itself.

```mermaid
flowchart LR
  User((Architect))

  subgraph Proc["Desktop process"]
    App["VizArchitect.App.Desktop [CHANGED]<br/>component level: lines from CodeMapFor only;<br/>labeled roll-ups, nested breakdown,<br/>missing-reference warning"]
    Api["VizArchitect.Core.Api [CHANGED]<br/>CodeLineDto + Link, IsRollUp, IsMissingReference;<br/>PatternCountDto + Parts"]
    Core["VizArchitect.Core [CHANGED]<br/>IntegrationPattern + Origin, NeedsCodeEnd, RollsUpInto;<br/>catalog + references, RollUpFor;<br/>CodeMapBuilder + LineTally merge saved links"]
    Common["VizArchitect.Domain.Common [CHANGED]<br/>ItemKind + Namespace, CodeFolder, CodeFile, ExternalPackage;<br/>PatternOrigin [NEW]"]
  end

  subgraph Disk["This machine's disk"]
    Folder[("System folder<br/>unchanged: patterns aren't saved")]
  end

  User --> App
  App -->|calls| Api
  Core -.->|implements| Api
  App --> Common
  Api --> Common
  Core --> Common
  Core --> Folder
```

Nuances:

- **Pattern settings (D1, amended).** `IntegrationPattern` gains `Origin` (`Explicit` or
  `RollUpOnly`), `NeedsCodeEnd` and `RollsUpInto: ItemId?`. Built in: calls, inherits, implements
  → references → package reference; package reference and calls out to → none. "References" is
  `RollUpOnly` and `NeedsCodeEnd`, pairing "referrer" → "referenced" on every namespace, code
  folder, code file, type, member, build unit and external package. The catalog checks at startup
  that every roll-up names a real pattern and that no chain loops.
- **Picking a rolled-up line's pattern** (OQ6) is domain knowledge, so it lives in the catalog:
  `RollUpFor(patternId, fromKind, toKind)` climbs the chain from the pattern's `RollsUpInto` and
  returns the first pattern that `CanJoin` the two kinds, or null for the plain line. `CanJoin`
  is true when one of the pattern's pairs has its source point on `fromKind` and its target point
  on `toKind`, and, for `NeedsCodeEnd`, one kind is code-level.
- **A box's kind.** `CodeMapBuilder` gives each shown box an `ItemKind`: an owner box is
  `BuildUnit` or `ExternalPackage`; a node box takes its node's kind; a stand-in is `Type` or
  `Member`. `SoftwareSystem.ItemKindOf(CodeNodeKind)` maps namespaces, folders and files to their
  new kinds instead of `Type`.
- **Saved links join the component level in Core.** Merging needs both the saved links and the
  rolled-up ones, and product logic belongs in Core (`components/vizarchitect-app-desktop/conventions.md`).
  `BuildComponentLevel` adds each saved link that starts at one of the component's build units as
  a line with that link. `LineTally.All()` then copies each rolled-up line's counts onto every
  saved line of the same boxes, direction and pattern (OQ2), and marks a rolled-up "package
  reference" line between two build units with no saved line as `IsMissingReference` (OQ3). A
  saved link to a build unit in another component ends at that build unit's edge box, as code
  links to it already do.
- **Breakdown is nested** (OQ8, OQ12). Each rolled-up link is counted under the step just below the
  line's pattern in its chain, and under that, its own pattern. A step that *is* the found pattern
  (a references line holding calls) has no parts.
- **Rules for explicit links.** Hand-made links and found "source reference" links whose pattern is
  `RollUpOnly` are refused (`SoftwareSystem.RequireLinkIsAllowed`), and so are found code links
  (`RequireCodeLinkFits`). `SourcePointsOn` leaves out points no `Explicit` pattern uses, so the
  link-drawing menu never offers "referrer".
- **No storage change.** Patterns are built in and never saved; lines are worked out on every read.
- **Speed** (non-functional). `RollUpFor` is a walk of a chain of at most a few patterns per link;
  the merge is one pass over the lines. Building a level stays one pass over the links, as today.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How does a pattern say what it may join and who may make its links? | [pattern-join-rules](decisions/pattern-join-rules/question.md) | Decided: Two plain settings, amended (`Origin`: `Explicit` / `RollUpOnly`; `NeedsCodeEnd`) |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a
  deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an
  API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

Fixed while checking: the first draft left the saved-link merge in the app's
`ComponentLevelViewModel`; moved to Core, since the app's conventions keep product logic out of
view models. Added the "refresh" flow (request 8), which only notes that nothing changes. Added the
Line Labels submenu to doc changes, since it now lists "references".
