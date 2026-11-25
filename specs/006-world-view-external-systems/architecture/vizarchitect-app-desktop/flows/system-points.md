# Flow: Systems get the "system dependency" points; "calls out to" is built in (request breakdown 5, 5.1, 5.2, 6)

```mermaid
flowchart TB
  U((Architect)) -->|hover a system's box in the world view| CV

  subgraph View["Map"]
    CV[MapCanvas: hovered box → Level.SourcePointsOf box]
    IC[IntegrationIcons.Draw Arrow beside the box;<br/>tooltip: point name]
  end

  subgraph VM["App view models"]
    SP[WorldLevelViewModel.SourcePointsOf:<br/>IsExternal ? ExternalSystem : System]
  end

  subgraph Api["Core.Api"]
    SPO[IOpenSystem.SourcePointsOn kind]
  end

  subgraph Core
    CAT[IntegrationCatalog.BuiltIn<br/>system-dependency → system-dependency-target in calls-out-to;<br/>on System + ExternalSystem; automatic; no loop blocking; Arrow icon]
  end

  CV --> SP --> SPO --> CAT
  CAT --> SPO --> SP --> CV --> IC
```

Nothing is stored per system: a system has every point the catalog marks automatic for its kind.
