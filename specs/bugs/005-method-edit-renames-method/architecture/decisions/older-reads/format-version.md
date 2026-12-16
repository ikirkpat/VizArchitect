# D2 option B: Format version 11

## Changes

| Layer | File | Change |
|---|---|---|
| Core store | `Storage/JsonSystemFolderStore.cs` | `[CHANGED]` `FormatVersion` 11; on loading 10 or lower, every build unit's code loads as not having member details |
| Core model | `Systems/BuildUnitCode.cs` | `[CHANGED]` `HasMemberDetails` (still needed in memory) |
| Core API | `ApiAdapters/OpenSystemApi.cs` | `[CHANGED]` same refusal as option A |

## API contract change

Same as option A.

## Trade-offs

- ✅ Follows the version history the Core doc keeps.
- ⚠️ Still needs the in-memory flag, plus the version logic on top.
- ⚠️ After one build unit is refreshed, the folder saves as 11 and the other build units' "not refreshed" state has to be saved per build unit anyway, which is option A.
- ⚠️ Older apps refuse to open the folder once it's saved at 11.

## Shape

```mermaid
flowchart LR
  L[Load folder] --> V{version >= 11?}
  V -- no --> N[every build unit: no member details]
  V -- yes --> Y[per build unit, as saved]
```
