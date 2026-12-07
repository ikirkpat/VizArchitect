# Flow: Keep build-unit links in step (request 5)

```mermaid
flowchart LR
  subgraph Owner[OpenSystemApi.MoveCodeNode, owner thread]
    Start[MoveCodeNode node, toParent, removesUnusedLinks] --> Same{lastMove is this move and its snapshot is the current one? D4}
    Same -- yes --> Prep[use lastMove]
    Same -- no --> Work[PrepareMove on the current snapshot]
    Work --> Prep
    Prep --> Refused{RefusedReason?}
    Refused -- yes --> Throw[DomainRuleException]
    Refused -- no --> Edits[MoveEditsFor preparation, removesUnusedLinks]
    Edits --> AddEdits[PlanEdit Add per LinksAdded, tagged with the item]
    Edits --> Removes{removesUnusedLinks?}
    Removes -- yes --> RemoveEdits[PlanEdit Remove per LinksUnused, tagged]
    Removes -- no --> Keep[keep them]
  end
  subgraph Planning
    AddEdits --> Follow[PlanEditor.FollowMoveLinks: LinkEntry with follows… fields]
    RemoveEdits --> Follow
  end
  Follow --> One[same SetPlanEntryChange as the move, through OpenSystem.Apply: all or nothing]
```

The links were worked out by `PrepareMove` (see `check-move.md`), in the background when the
desktop checked first; the owner thread only builds the edits and applies them. A build unit's use
of an external package needs no saved link, so none is added for packages.
