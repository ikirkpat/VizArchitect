# Flow: Move build units, with or without a plan (request 1, 2, 2.1–2.3, 3, 8)

```mermaid
flowchart LR
  Caller([Desktop / CLI]) --> API[IOpenSystem.MoveBuildUnits list, to]
  subgraph Adapter[ApiAdapters: OpenSystemApi]
    API --> Lock[Writes.Run: edit lock]
    Lock --> Plan{plan open?}
    Plan -- no --> Change[new MoveBuildUnitsChange]
    Plan -- yes --> Refuse{ShownSystem.MoveRefusalFor?}
    Refuse -- reason --> Throw[DomainRuleException]
    Refuse -- none --> Needed[ShownSystem.MovesNeeded]
    Needed -- empty --> Done([no change])
    Needed --> Edits[one PlanEdit Edit per moved unit: BuildUnitFields + ComponentId]
    Edits --> Entry[SetPlanEntryChange edits, summary Moved]
  end
  subgraph Editing[Editing]
    Change --> Apply[OpenSystem.Apply]
    Entry --> Apply
  end
  subgraph Domain[Systems: SoftwareSystem]
    Apply -->|no plan| Moves[MoveBuildUnits: MovesNeeded → MoveRefusalFor → MoveBuildUnit each]
    Moves --> Repoint[RePointLinks, RePointCodeLinks, RePointGroupHomes]
    Apply -->|plan| Overlay[BuildUnitEntry → shown.MoveBuildUnit]
  end
  Moves -- refusal --> Throw
  Apply --> Unsaved[(unsaved work: files to write / delete)]
  Unsaved -->|File → Save, or CLI saves straight away| Store[(build-units/to.id.json written, from.id.json deleted, code + link files)]
  Apply --> Changed[Changed + summary → screens reload, toast]
```

A planned move is still taken back with `RevertPlanItem`, and a move back to the build unit's
actual component folds the entry away, as today.
