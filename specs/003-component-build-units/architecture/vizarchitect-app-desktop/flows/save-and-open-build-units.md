# Flow: Save and open build units (request breakdown 6)

```mermaid
flowchart TB
  U((Architect)) -->|File → Save| SV
  U -->|File → Open system| OP

  subgraph VM["View models"]
    SV[MainWindowViewModel.SaveOpenSystem]
    OP[MainWindowViewModel.OpenSystem]
  end

  subgraph Core
    OS[OpenSystem.Save:<br/>merge FilesToWrite / FilesToDelete,<br/>ExistsNow knows build units]
    SE[SystemSessions.Open]
  end

  subgraph Storage
    ST[JsonSystemFolderStore.Save:<br/>build-units/componentId.id.json<br/>via SafeFileWriter<br/>system.json formatVersion 2]
    LD[JsonSystemFolderStore.Load:<br/>version ≤ 2,<br/>components then build units]
    CK{file name matches data,<br/>component exists,<br/>ID and code path valid?}
    RS[SoftwareSystem.Restore<br/>same rules as adding]
    ERR[SystemFolderException<br/>names the file]
  end

  DISK[(System folder)]

  SV --> OS --> ST --> DISK
  OP --> SE --> LD --> DISK
  LD --> CK
  CK -->|no| ERR
  CK -->|yes| RS
```

A version 1 folder (no `build-units/`) opens with no build units, and is written as version 2 at
its next save.
