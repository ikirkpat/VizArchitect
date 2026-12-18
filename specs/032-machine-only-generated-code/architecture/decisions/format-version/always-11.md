# D4 option A: Always version 11

## Changes

| Layer | File | Change |
| --- | --- | --- |
| Data | `Storage/JsonSystemFolderStore.cs` [CHANGED] | `FormatVersion = 11`; every system file is written with it. |
| Data | `Storage/SystemFileDocument.cs` [CHANGED] | `CodeArtifacts` (`"machine"` / `"systemFiles"`, missing → system files). |

## Shape

```json
{ "formatVersion": 11, "id": "shop", "name": "Shop", "codeArtifacts": "machine" }
```

## Trade-offs

- ✅ One rule, the same as every earlier format change.
- ✅ No older app can ever mis-save any system written by this version.
- ⚠️ Once anyone saves a system with this version, everyone on the team must update to open it.
