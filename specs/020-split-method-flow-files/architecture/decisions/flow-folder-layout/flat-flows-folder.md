# Option: Flat `flows/` folder

## Changes

| Layer | File | Change |
|---|---|---|
| Storage | `Storage/JsonSystemFolderStore.cs` | Writes `flows/<c>.<b>.<flow-file>`. Clearing a build unit's flows lists `flows/` and deletes every file starting with `<c>.<b>.`. |

## Trade-offs

- ✅ Matches today's flat folders exactly.
- ⚠️ 4,872 files in one folder for MiRead; slow to browse.
- ⚠️ Clearing a build unit means filtering by name prefix, and longer names.

## Shape

```text
<system-folder>/
  flows/
    miread-dotnet-tests.miread-backend-tests.UserPermissionAssertions.AssertEqual-9c1f0a7e42b3.json
```
