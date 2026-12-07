# API contract: VizArchitect.Core.Api

## Shapes

```text
CodeMoveCheckDto [NEW] sealed record (
                         string? RefusedReason,                       null when the move is allowed
                         string FromOwnerName,                        the build unit or package it leaves
                         IReadOnlyList<CodeMoveLinkDto> LinksAdded,   package references the move would add
                         IReadOnlyList<CodeMoveLinkDto> LinksLeftUnused) saved package references no code would use
CodeMoveLinkDto  [NEW] sealed record (IntegrationDto Link, string SourceName, string TargetName)
CodeMoveTargetsDto [NEW] sealed record (
                         IReadOnlyDictionary<CodeBoxRef, string?> RefusedReasons)  every code box and owner top
                                                                                   the item could go to; null when allowed
PlanChangeDto    [CHANGED] + Follows PlanItemRef?   the moved item a link change came with (D1), else null
```

## `IOpenSystem`

```text
void MoveCodeNode(CodeBoxRef node, CodeBoxRef toParent, bool removesUnusedLinks = false)   [CHANGED]
     was (CodeBoxRef node, CodeKey? toParent)
     toParent: a code node, or CodeBoxRef.ForOwner(owner) for the top of a build unit or package
     throws DomainRuleException  no plan open; no such node or parent; kind doesn't fit; parent is the
                                 item or inside it; same kind and name already there; build-unit loop
                                 (names the loop)
     throws EditLockedException

CodeMoveCheckFor(CodeBoxRef node, CodeBoxRef toParent) → CodeMoveCheckDto                  [NEW]
     read; changes nothing; safe from any thread (the snapshot of the last Changed)
     throws DomainRuleException  no plan open; no such node

CodeMoveTargetsFor(CodeBoxRef node) → CodeMoveTargetsDto                                   [NEW]
     read; changes nothing; safe from any thread (the snapshot of the last Changed)
     verdicts only (kind, inside itself, same name, build-unit loop); no links
     throws DomainRuleException  no plan open; no such node
```

`MoveCodeNode` is still called on the thread that opened the system. It reuses the last
`CodeMoveCheckFor` answer when that was for the same move and the snapshot hasn't changed since;
otherwise it works the move out itself. Callers see no difference.

`ChangeSummaryDto` for a move: action "moved", the item's kind and name, the target's name.

## Unchanged, used by these flows

`RevertPlanItem(PlanItemRef)` (take back), `PlanChanges` and `CodeMapFor` (show the move): same
shapes; their answers now include the move's statuses and `PlanChangeDto.Follows`.
