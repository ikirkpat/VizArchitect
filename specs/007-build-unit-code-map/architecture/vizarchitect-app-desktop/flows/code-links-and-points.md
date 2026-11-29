# Flow: See "calls", "inherits" and "implements" links and their points (request 3.1, 3.2, 3.2.1, 3.5–3.8, 4.5)

```mermaid
flowchart TB
  U((Architect)) -->|hover a type or member box| H
  U -->|try to link from a code point, or Remove a code line| T

  subgraph View["Map"]
    H[MapCanvas.Links: point icons beside the box<br/>IntegrationIcons Call, Inherits, Implements; tooltip names]
    LN[lines: arrowhead, label calls / inherits / implements,<br/>self-loop for a self call]
  end

  subgraph VM["App view models"]
    SP[CodeLevelViewModel.SourcePointsOf box<br/>→ SourcePointsOn Type or Member]
    T[CodeLevelViewModel: no linking, no Remove on code lines<br/>shows MapText.FromCodeOnly]
    LV[MapLineViewModel per CodeLineDto]
  end

  subgraph Api["Core.Api"]
    SPO[IOpenSystem.SourcePointsOn kind]
    AI[IOpenSystem.AddIntegration / RemoveIntegration]
    CM[IOpenSystem.CodeMapFor]
  end

  subgraph Core
    CAT[IntegrationCatalog.BuiltIn:<br/>calls reference → target, Type + Member, no loop block<br/>inherits derived → base, Type, blocks loops<br/>implements type → interface, Type, blocks loops]
    RF[SoftwareSystem: code end → DomainRuleException FromCodeOnlyReason]
    LK[CodeMapBuilder: links in both directions<br/>between viewed and other build units]
  end

  H --> SP --> SPO --> CAT
  T --> AI --> RF
  LV --> CM --> LK
  LK --> LN
```

- Points are automatic on every type and member from the moment it's generated; namespaces,
  folders, files and build units have none of the new ones (3.2).
- At most one code link per source point → target point pair between two nodes (3.6); calling a
  method several times is still one link.
- Links into the viewed build unit from another build unit show once that build unit has been
  generated (4.5).
