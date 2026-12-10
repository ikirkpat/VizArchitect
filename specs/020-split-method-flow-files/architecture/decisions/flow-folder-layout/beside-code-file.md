# Option: Beside the code file

## Changes

| Layer | File | Change |
|---|---|---|
| Storage | `Storage/JsonSystemFolderStore.cs` | Writing `ForBuildUnitCode` writes `code/<c>.<b>/` and `code/<c>.<b>.json`; deleting removes both. `AddCode` lists only `*.json` at the top of `code/` (it already does), then reads each build unit's subfolder. |

## Trade-offs

- ✅ Everything generated for one build unit sits together.
- ✅ Clearing flows is one folder delete.
- ⚠️ Mixes two kinds of item in `code/`, which breaks the one-folder-per-kind pattern.

## Shape

```text
<system-folder>/
  code/
    miread-dotnet-tests.miread-backend-tests.json
    miread-dotnet-tests.miread-backend-tests/
      UserPermissionAssertions.AssertEqual-9c1f0a7e42b3.json
```
