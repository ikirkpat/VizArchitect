# API contract: VizArchitect.Core.Api (`IOpenSystem`)

No new members. `CodeMapFor` takes one more optional request field and returns one more optional
field. Both default to null, so callers that don't set them (the command-line app) compile and
behave unchanged.

## `DiffOpeningRequest` [NEW]

```text
sealed record DiffOpeningRequest(
  StartingBoxes IReadOnlyList<CodeBoxRef>)   empty: every diff box; else only boxes holding
                                             something reached from these
```

## `CodeMapFor` [CHANGED]

```text
CodeMapRequest + OpenDiffs DiffOpeningRequest? = null
                 opens, at every depth, each closed diff box with contents (that holds something
                 reached), as if added to Expanded (and taken out of Collapsed)
CodeMapDto     + OpenedDiffs IReadOnlyList<CodeBoxRef>? = null
                 the boxes OpenDiffs opened, outermost first; null when OpenDiffs wasn't asked
               + CallStack IReadOnlyList<CodeBoxRef>? = null   [NEW after Q21–Q23]
                 the boxes on the answered map, at any depth, that are or hold an item reached
                 from the starting boxes; empty with no starting boxes; null when OpenDiffs
                 wasn't asked
errors         + DomainRuleException when OpenDiffs is asked with no plan open
(other fields, the scope rules and the other errors unchanged)
```

## Used unchanged

```text
CodeBoxDto.DiffMarks, PlanStatus   the desktop's hiding rules over the opened map
CodeBoxDto.CanExpand, IsExpanded   which boxes have contents, and are open
Expanded, Collapsed                the level's open list, which now also takes the kept boxes
```
