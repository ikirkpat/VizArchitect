# Option: Minify and drop empties

## Changes

| Layer | File | Change |
|---|---|---|
| Storage | `Storage/JsonSystemFolderStore.cs` | `CompactJsonOptions` also sets `DefaultIgnoreCondition = WhenWritingNull`. |
| Storage | `Storage/CodeFiles.cs` | Writes empty branch and step lists as `null`, so they're left out. |

## Trade-offs

- ✅ MiRead's biggest file ~44 MB: ~6 MB under the 50 MB warning.
- ⚠️ A field that's absent and one that's empty mean the same; readers must treat both the same
  (they already do, through `?? Array.Empty`).
- ⚠️ Two rules for two kinds of file.

## Shape

```json
{"componentId":"miread-dotnet-tests","buildUnitId":"miread-backend-tests","nodes":[{"key":"N:MiRead","kind":"namespace"}]}
```
