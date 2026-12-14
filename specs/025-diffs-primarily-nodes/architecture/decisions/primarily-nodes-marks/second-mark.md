# D1 option A: Second mark

## Changes

| Layer | File | Change |
|---|---|---|
| Core | `Planning/DiffFocus.cs` | `Focus` works out two kept sets in one pass: today's, and one that skips unchanged targets. |
| Core | `Planning/DiffFocusResult.cs` | + `OutsidePrimary`, + `IsOutsidePrimary(key)`. |
| Core | `ApiAdapters/CodeMapMapper.cs`, `FlowMapper.cs`, `SystemMapper.cs` | Set `IsOutsidePrimaryDiffs`. |
| Core.Api | `CodeBoxDto`, `FlowNodeDto`, `SystemDto`, `ExternalSystemDto` | + `IsOutsidePrimaryDiffs bool = false`. |
| Desktop | `MapBoxViewModel` | + `IsOutsidePrimaryDiffs`. |
| Desktop | `MapLevelViewModel` | + `IsPrimarilyNodes`; hides `IsOutsidePrimaryDiffs` boxes instead of `IsOutsideDiffs` while it's on. |
| Desktop | `SystemLevelViewModel`, `WorldLevelViewModel`, other levels | Pass the second mark through. |
| Desktop | `SystemMapViewModel`, `MainWindowViewModel`, `MapViewState`, `MainWindow.axaml`, `WindowText` | Diffs submenu, Primarily Nodes toggle. |

## API contract change

```text
CodeBoxDto / FlowNodeDto / SystemDto / ExternalSystemDto
  + IsOutsidePrimaryDiffs bool = false   (plan open: Show Only Diffs with Primarily Nodes would hide it)
(requests unchanged)
```

## Trade-offs

- ✅ One shape for every level, the world included.
- ✅ No change to `IOpenSystem` or the requests; the CLI is untouched.
- ✅ Flipping Primarily Nodes only re-applies marks the level already has.
- ⚠️ One more field on four DTOs, and Core always works out both answers under a plan.

## Class diagram

```mermaid
classDiagram
  class DiffFocus { +ForCodeMap() +ForFlow() +ForWorld() -Focus() CHANGED }
  class DiffFocusResult { +Outside +OutsidePrimary NEW +IsOutsidePrimary() NEW }
  class CodeBoxDto { +IsOutsideDiffs +IsOutsidePrimaryDiffs NEW }
  class MapLevelViewModel { +IsDiffsOnly +IsPrimarilyNodes NEW }
  DiffFocus --> DiffFocusResult
  CodeBoxDto ..> DiffFocusResult : marked from
  MapLevelViewModel ..> CodeBoxDto : reads marks
```

## Flow: turn Primarily Nodes on or off

```mermaid
flowchart TB
  U([Architect]) --> M[View → Diffs → Primarily Nodes]
  M --> S[SystemMapViewModel.IsPrimarilyNodes, set on every level]
  S --> R[shown level reloads]
  R --> C[Core read: boxes carry both marks]
  C --> H[hide IsOutsidePrimaryDiffs while on, else IsOutsideDiffs]
```
