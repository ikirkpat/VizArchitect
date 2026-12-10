# Flow: Save a build unit's code and flows

Request actions 1.1–1.6, 2.1, 2.2, 6.1. Runs at File → Save in the desktop app, or as soon as a
generate or refresh command runs in the command-line app. Unchanged above `Save`.

```mermaid
flowchart TB
  subgraph Front[Desktop or CLI]
    U[Generate / Refresh, then Save]
  end
  subgraph Editing[Core Editing]
    G[GenerateCodeChange: FilesToWrite += ForBuildUnitCode]
    S[OpenSystem.Save]
  end
  subgraph Storage[Core Storage]
    W["JsonSystemFolderStore.WriteItem [CHANGED]"]
    M["CodeFiles.ToDocument + FlowDocumentsOf [CHANGED]"]
    N["FlowFileNames.NameOf [NEW]"]
    F["write each flow file, compact (SafeFileWriter)"]
    X["delete files in flows/c.b/ not written this time"]
    C["write code/c.b.json last, compact, hasFlowFiles"]
    P["external-packages/*.json, compact [CHANGED]"]
  end
  subgraph Disk[System folder]
    D1[(flows/c.b/*.json)]
    D2[(code/c.b.json)]
    D3[(external-packages/)]
  end
  U --> G --> S --> W
  W --> M --> N --> F --> D1
  F --> X --> D1
  X --> C --> D2
  S --> P --> D3
```

- A flow names the members it uses; it never holds their flows (1.3).
- Two members whose names collide in one build unit fail the save with a `SystemFolderException`
  naming both, and the folder keeps every file whole (1.5).
- Plan changes to a flow still go to the plan file only (7).
