# D4 option B: Version 11 only for This machine only

## Changes

| Layer | File | Change |
| --- | --- | --- |
| Data | `Storage/JsonSystemFolderStore.cs` [CHANGED] | `FormatVersion = 11` stays the highest version read; `SerializeSystem` writes 10 for This system's files (leaving `codeArtifacts` out) and 11 for This machine only. |
| Data | `Storage/SystemFileDocument.cs` [CHANGED] | `CodeArtifacts`, left out when system files. |

## Shape

```json
{ "formatVersion": 10, "id": "shop", "name": "Shop" }
{ "formatVersion": 11, "id": "shop", "name": "Shop", "codeArtifacts": "machine" }
```

## Trade-offs

- ✅ Shared systems still open in older apps; only machine-only ones need the update.
- ⚠️ The version written depends on the system, which no earlier change did.
- ⚠️ A test must pin that a This system's files system round-trips through version 10.
