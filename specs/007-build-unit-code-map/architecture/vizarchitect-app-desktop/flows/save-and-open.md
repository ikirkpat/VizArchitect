# Flow: Keep generated contents in the system folder (request 1.8, 1.9; "opening never reads code")

```mermaid
flowchart TB
  U((Architect)) -->|File → Save| S
  U -->|File → Open system| O

  subgraph VM["App view models"]
    S[MainWindowViewModel.SaveOpenSystem]
    O[MainWindowViewModel.Open]
  end

  subgraph Api["Core.Api"]
    SV[IOpenSystem.Save]
    OP[ISystemSessions.Open]
  end

  subgraph Core
    OS[OpenSystem.Save: files from pending changes<br/>+ ItemRef.ForBuildUnitCode / ForExternalPackage]
    ST[JsonSystemFolderStore.Save<br/>SafeFileWriter per file]
    LD[JsonSystemFolderStore.Load<br/>reads code/ and external-packages/;<br/>v1–v4 open with no code]
    RS[SoftwareSystem.Restore<br/>+ SetBuildUnitCode, SetExternalPackages, CodeGrouping]
    ERR[bad code or package file → SystemFolderException naming the file]
  end

  subgraph Disk["System folder"]
    F[(system.json v5, build-units/*.json,<br/>code/c.b.json, external-packages/name@version.json)]
  end

  S --> SV --> OS --> ST --> F
  O --> OP --> LD --> F
  LD --> RS
  LD --> ERR
```

- Nothing here touches the user's code or an adapter: a machine without the code sees the whole
  map (Q22).
- Saved files hold only code paths, keys and names, nothing tied to one machine.
- Removing or re-IDing a build unit or component deletes or renames its `code/` file as it does its
  build unit file.
- There's no way to change a code node by hand: no change class touches `BuildUnitCode` except
  `GenerateCodeChange` (1.9, OQ4).
