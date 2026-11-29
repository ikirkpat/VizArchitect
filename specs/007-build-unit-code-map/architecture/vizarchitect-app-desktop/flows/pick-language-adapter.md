# Flow: Pick a build unit's language adapter (request 1.2)

```mermaid
flowchart TB
  U((Architect)) -->|Add or Edit build unit| D

  subgraph View["Views"]
    D[BuildUnitDialog: + language adapter ComboBox<br/>items from LanguageAdapters, plus None]
  end

  subgraph VM["App view models"]
    VMD[BuildUnitDialogViewModel<br/>LanguageAdapters, SelectedAdapter<br/>ForAdd: C# preselected when it's the only one]
  end

  subgraph Api["Core.Api"]
    LA[IOpenSystem.LanguageAdapters]
    AB[AddBuildUnit / EditBuildUnit + languageAdapterId]
  end

  subgraph Core
    OA[OpenSystemApi: from every registered ICodeAdapter]
    CH[AddBuildUnitChange / EditBuildUnitChange<br/>→ SoftwareSystem checks the adapter ID is known]
    P[(pending: build-units/c.b.json + languageAdapter)]
  end

  D --> VMD --> LA --> OA
  VMD -->|OK| AB --> CH --> P
  CH -->|unknown adapter: DomainRuleException| VMD
```

A build unit with no adapter can still be added; generating it reports "Pick a language adapter
first."
