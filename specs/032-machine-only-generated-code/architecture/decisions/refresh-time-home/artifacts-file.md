# D3 option A: File in the artifacts folder

## Changes

| Layer | File | Change |
| --- | --- | --- |
| Data | `Storage/CodeArtifactsFileDocument.cs` [NEW] | `record(int FormatVersion, string SystemId, DateTimeOffset? LastRefreshedAt)`, indented JSON. |
| Data | `Storage/JsonSystemFolderStore.cs` [CHANGED] | For This machine only: `TheLastRefresh` writes `code-artifacts.json`; `Load` reads the time from it; the system file leaves `lastRefreshedAt` out. `HasCodeArtifacts` also counts this file. |
| Data | `Storage/ItemRef.cs` [CHANGED] | `TheLastRefresh` [NEW]. |
| Application | `Editing/Changes/GenerateCodeChange.cs` [CHANGED] | Writes `TheLastRefresh` instead of `TheSystem`. |

## Folder layout

```text
<code artifacts folder>/
  code-artifacts.json      { "formatVersion": 11, "systemId": "shop", "lastRefreshedAt": "…" }
  code/
  flows/
  external-packages/
  package-groups/
```

## Trade-offs

- ✅ The time goes wherever the data goes, including folders moved by hand.
- ✅ The folder says which system it was saved for, so the "already has data" warning can name it.
- ⚠️ One more small file in each code artifacts folder.

## Flow: refresh all, then save (This machine only)

```mermaid
flowchart LR
  subgraph Core
    G[GenerateCodeChange] -->|TheLastRefresh| O[OpenSystem.Save]
  end
  subgraph Data
    ST[JsonSystemFolderStore]
    M[(code-artifacts.json)]
  end
  O --> ST --> M
```
