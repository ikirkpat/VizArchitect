# Option: `flows/` folder per build unit

## Changes

| Layer | File | Change |
|---|---|---|
| Storage | `Storage/JsonSystemFolderStore.cs` | New `FlowsFolderName = "flows"`. Writing `ForBuildUnitCode` writes each flow file into `flows/<c>.<b>/` (each through `SafeFileWriter`), deletes the folder's files for flows no longer there, then writes the code file last. Deleting it deletes the folder, then the code file. `AddCode` reads each build unit's folder. |

## Trade-offs

- ✅ Follows one-top-level-folder-per-kind.
- ✅ A build unit's flows are cleared and replaced as one folder: no stale files.
- ✅ The flat `code/` folder is untouched, so `AddCode`'s file listing stays as it is.
- ⚠️ First subfolders inside a kind folder; the module doc needs a line on it.

## Shape

```text
<system-folder>/
  code/miread-dotnet-tests.miread-backend-tests.json
  flows/miread-dotnet-tests.miread-backend-tests/
    UserPermissionAssertions.AssertEqual-9c1f0a7e42b3.json
```
