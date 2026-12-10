# Option: Number in build unit

Name = the member's place among its build unit's members that have a flow, in node order
(`0.json`, `1.json`, …).

## Changes

| Layer | File | Change |
|---|---|---|
| Storage | `Storage/JsonSystemFolderStore.cs` | Numbers flows while writing; reads them in any order (the key inside says which member). |

## Trade-offs

- ✅ No naming rule or hashing at all; shortest names.
- ⚠️ Not stable: adding one method near the top renumbers every flow after it, so a refresh shows
  as hundreds of changed files in git, and merges conflict far more.
- ⚠️ A person can't tell which member a file is for.

## Shape

```text
flows/miread-dotnet-tests.miread-backend-tests/
  0.json
  1.json
  2.json
```
