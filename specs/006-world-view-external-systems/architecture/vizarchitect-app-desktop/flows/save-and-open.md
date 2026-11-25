# Flow: Keep external systems and system links in the folder (request breakdown 2.3)

```mermaid
flowchart TB
  U((Architect)) -->|File → Save / Open system| MW

  subgraph VM["App"]
    MW[MainWindowViewModel: unchanged]
  end

  subgraph Core
    OS[OpenSystem.Save: merge FilesToWrite / FilesToDelete;<br/>ExistsNow handles ItemRef.ForExternalSystem]
    ST[JsonSystemFolderStore.Save:<br/>system.json + integrations from the open system;<br/>external-systems/id.json: owner system ID + its links]
    LD[JsonSystemFolderStore.Load: format ≤ 4;<br/>read external-systems/*.json; resolve each TargetSystem ID<br/>to the open system or an external system]
    RS[SoftwareSystem.Restore: same rules as editing]
    BAD[SystemFolderException naming the file]
  end

  subgraph Disk
    F[(System folder)]
  end

  MW -->|Save| OS --> ST --> F
  MW -->|Open| LD --> F
  LD --> RS
  LD -->|bad file, unknown target, owned by another system| BAD
  RS -->|DomainRuleException| BAD
```

Folders saved at version 1 to 3 have no external systems or system links, and still open.
