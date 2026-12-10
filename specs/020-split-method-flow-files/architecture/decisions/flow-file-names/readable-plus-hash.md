# Option: Readable name plus hash

Name = readable part + `-` + the first 12 lowercase hex characters of the SHA-256 of the member's
key + `.json`. The readable part is the key without its `X:` prefix and parameter list, keeping
only its last two dotted parts (type and member), with every character outside `A–Z a–z 0–9 . _ -`
turned into `_`, cut to 60 characters.

Example: `M:MiRead.Tests.Domain.Assertions.Authorization.UserPermissionAssertions.AssertEqual(MiRead.Business.Domain.Authorization.UserPermission,MiRead.Business.Domain.Authorization.UserPermission)`
→ `UserPermissionAssertions.AssertEqual-9c1f0a7e42b3.json`

## Changes

| Layer | File | Change |
|---|---|---|
| Storage | `Storage/FlowFileNames.cs` [NEW] | `NameOf(CodeKey)`: the rule above. |
| Storage | `Storage/JsonSystemFolderStore.cs` | Uses `FlowFileNames.NameOf` to write, and to check each flow file it reads is named after the key inside it. Two keys giving the same name in one build unit is refused at save with a `SystemFolderException` (48-bit hash, so in practice never). |

## Trade-offs

- ✅ A person can tell which member a file is for, in the folder and in a pull request.
- ✅ Stable: depends only on the member's own key, so a refresh rewrites only flows that changed.
- ✅ Short (≤ 78 characters) and valid everywhere; case-only differences get different hashes.
- ⚠️ Overloads share the readable part; only the hash tells them apart.
- ⚠️ A small naming rule to own and test.

## Shape

```text
flows/miread-dotnet-tests.miread-backend-tests/
  UserPermissionAssertions.AssertEqual-9c1f0a7e42b3.json
  UserPermissionAssertions.AssertEqual-04be17d9c6aa.json   (an overload)
  SeasonalReadingPlanTests.Test_CannotReturnNonA-5d2e88c01f9b.json
```
