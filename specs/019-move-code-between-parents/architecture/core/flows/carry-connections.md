# Flow: Move the item and carry its connections (request 2, 4)

```mermaid
flowchart LR
  subgraph App[Desktop or command line]
    Call[MoveCodeNode node, toParent, removesUnusedLinks]
  end
  subgraph Api[ApiAdapters/OpenSystemApi]
    Call --> Edits[lastMove or PrepareMove, then MoveEditsFor: see keep-build-unit-links]
    Edits --> Change[SetPlanEntryChange: edits]
  end
  subgraph Editing
    Change --> Apply[OpenSystem.Apply: edit lock]
  end
  subgraph Planning
    Apply --> Fold[PlanEditor.Fold: CodeNodeEntry with parent + owner fields]
    Fold --> Merge[OverlayMerge.Build]
    Merge --> Entry[CodeNodeEntry.Edit]
    Entry --> Places[ShownPlaces.Moved: item and everything inside it]
  end
  subgraph Systems[SoftwareSystem, plan's shown copy]
    Entry --> Move[MovePlannedCodeNode owner → toOwner]
    Move --> Verdict[CodeMoveVerdictFor first: refuses before anything moves, D5]
    Move --> Nodes[subtree nodes into the new owner, parent set]
    Move --> Ends[RePointCodeEnds: every link end in the subtree]
    Move --> Home[links starting in the subtree → new owner's list: BuildUnitCode or ExternalPackage.Links]
    Move --> Uses[RePointMemberUses: every flow step using a moved member]
  end
  Merge --> Check{new flag?}
  Check -- yes --> Refuse[DomainRuleException; nothing kept]
  Check -- no --> Save[(plan entries, pending save)]
  Save --> Changed[Changed: summary moved]
```

A moved member's flow is on its node, so it goes with it unchanged. `MethodFlowBuilder` shows a
member's own flow even when its new build unit was never read since flows (a build unit the plan
adds, or one never generated), so the flow still opens after the move. Inside one owner, the move
is the same entry with only `parent`, as today.
