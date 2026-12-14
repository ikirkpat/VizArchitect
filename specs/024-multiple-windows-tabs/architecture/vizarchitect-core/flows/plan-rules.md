# Flow: plan rules use the language's natural grouping (action 11.1, D4)

```mermaid
flowchart TB
  subgraph Api["Core.Api"]
    W["EditCodeNode / plan entry recording / change list / Apply"]
  end
  subgraph Core["Core"]
    NG["NaturalGroupings.For(system, owner)"]
    E["CodeNodeEntry.FieldsIn: Parent = node.ParentIn(natural)"]
    K["OpenSystemApi.EditCodeNode: parent for KeyFor = ParentIn(natural)"]
    P["PlanItemRef.CodeParentOf: ParentIn(natural)"]
    O["OverlayMerge.HasNodeNamedLike:\nentry Parent matches NamespaceParent or FolderParent"]
  end
  subgraph Store["Storage"]
    V["plans/<id>.vap (same whichever window or app wrote it)"]
  end
  W --> NG
  NG --> E --> V
  NG --> K
  NG --> P
  W --> O
```
