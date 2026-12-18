# D3 option B: Machine list entry

## Changes

| Layer | File | Change |
| --- | --- | --- |
| Data | `Settings/ICodeArtifactsFolders.cs` [CHANGED] | Entry gains `LastRefreshedAt`; `SetLastRefreshedAt(systemFile, time)`. |
| Data | `Settings/JsonCodeArtifactsFolders.cs` [CHANGED] | Writes it right away, through `SafeFileWriter`. |
| Data | `Storage/ItemRef.cs` [CHANGED] | `TheLastRefresh` [NEW]. |
| Application | `Editing/OpenSystem.cs` [CHANGED] | At save, writes `TheLastRefresh` to the list for This machine only, and to the system file otherwise; at load, takes the time from the list. |

## Trade-offs

- ✅ Code artifacts folders keep exactly today's layout.
- ⚠️ A folder moved by hand loses its time; the system shows "Never refreshed" after re-pointing.
- ⚠️ The save writes to two kinds of store (the store and the settings file), so a failure
  part-way can leave the time out of step with the code.
- ⚠️ Nothing in the folder says which system it was saved for.

## Flow: refresh all, then save (This machine only)

```mermaid
flowchart LR
  subgraph Core
    G[GenerateCodeChange] -->|TheLastRefresh| O[OpenSystem.Save]
  end
  subgraph Data
    L[ICodeArtifactsFolders]
    J[(code-artifacts-folders.json)]
  end
  O --> L --> J
```
