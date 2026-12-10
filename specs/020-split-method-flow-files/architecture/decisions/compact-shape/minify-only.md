# Option: Minify only

## Changes

| Layer | File | Change |
|---|---|---|
| Storage | `Storage/JsonSystemFolderStore.cs` | A second options object, `CompactJsonOptions` (as `JsonOptions` but `WriteIndented = false`), used to write code, flow and external package files. |

## Trade-offs

- ✅ Exactly what was asked; every field still in every file.
- ✅ MiRead's biggest file ~47 MB (under 50 MB and 100 MB).
- ⚠️ Only ~3 MB under GitHub's 50 MB warning for MiRead's backend tests.

## Shape

```json
{"componentId":"miread-dotnet-tests","buildUnitId":"miread-backend-tests","nodes":[{"key":"N:MiRead","kind":"namespace","file":null,"line":null}]}
```
