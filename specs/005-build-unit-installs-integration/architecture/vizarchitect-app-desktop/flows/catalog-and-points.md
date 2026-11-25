# Flow: Built-in patterns and points, on every build unit (request breakdown 1, 2)

Nothing is stored. The catalog is fixed in Core, and a build unit has every point the catalog marks
automatic for build units.

```mermaid
flowchart TB
  subgraph VM["App view models"]
    L[ComponentLevelViewModel.SourcePointsOf box]
  end
  subgraph Api["Core.Api"]
    S[IOpenSystem.SourcePointsOn BuildUnit]
  end
  subgraph Core
    O[OpenSystemApi]
    C[IntegrationCatalog.BuiltIn<br/>package manager, source reference → package, source code<br/>package reference: both pairs, blocks loops]
    R[SoftwareSystem rules read the catalog:<br/>pairs, ItemKinds, IsAutomatic, DoesBlockLoops]
  end
  L --> S --> O --> C
  C -->|SourcePointDto Id, Name, Icon| L
  C --> R
```
