# D2 option A: A flag on the build unit's code

## Changes

| Layer | File | Change |
|---|---|---|
| Core model | `Systems/BuildUnitCode.cs` | `[CHANGED]` `HasMemberDetails`, kept wherever `HasFlows` is copied |
| Core read | `Editing/Changes/ReadOutcome.cs`, `GenerateCodeChange.cs` | `[CHANGED]` a read sets it |
| Core store | `Storage/BuildUnitCodeFileDocument.cs`, `CodeFiles.cs` | `[CHANGED]` `hasMemberDetails`, false when missing |
| Core API | `ApiAdapters/OpenSystemApi.cs` | `[CHANGED]` `EditCodeNode` refuses a signature change when the member's build unit lacks it (`RefreshForMemberChangeReason`) |

## API contract change

`IOpenSystem.EditCodeNode`: may throw `DomainRuleException` with
`OpenSystemApi.RefreshForMemberChangeReason`. Signature unchanged.

## Trade-offs

- ✅ Same shape as `HasFlows`; refresh one build unit to clear it.
- ✅ No format version bump.
- ⚠️ One more flag to carry wherever `BuildUnitCode` is rebuilt (five places today).

## Shape

```mermaid
flowchart LR
  E[EditCodeNode] --> C{name, kind or a detail changed?}
  C -- no --> OK[fold the edit]
  C -- yes --> F{build unit code HasMemberDetails?}
  F -- yes --> OK
  F -- no --> X[refuse: refresh this build unit first]
```
