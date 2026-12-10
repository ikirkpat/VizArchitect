# Option: Hash only

Name = the first 16 lowercase hex characters of the SHA-256 of the member's key + `.json`.

## Changes

| Layer | File | Change |
|---|---|---|
| Storage | `Storage/FlowFileNames.cs` [NEW] | `NameOf(CodeKey)`: the hash. |
| Storage | `Storage/JsonSystemFolderStore.cs` | As in [readable-plus-hash.md](readable-plus-hash.md). |

## Trade-offs

- ✅ The simplest rule; always 21 characters; stable across refreshes.
- ⚠️ A person can't tell which member a file is for without opening it (and it's minified).
- ⚠️ Pull request diffs list only hashes.

## Shape

```text
flows/miread-dotnet-tests.miread-backend-tests/
  9c1f0a7e42b3d815.json
  04be17d9c6aa7f20.json
```
