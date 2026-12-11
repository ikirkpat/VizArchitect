# D3 option B: each app limits the rate itself

## Changes

| Layer | File | Change |
|---|---|---|
| Desktop | `GenerationProgressViewModel.cs` | [NEW]/[CHANGED] ignores a member report less than 1 s after the last shown |
| CLI | `ProgressLog.cs` | [CHANGED] writes a member line only 1 s after the last |
| Both | a clock each | [NEW] for their tests |

## Trade-offs

- ✅ Each app can pick its own rate.
- ⚠️ The same rule written twice (Code Style: DRY).
- ⚠️ Every member report is posted to the desktop's UI thread before it's dropped.

## Class diagram

```mermaid
classDiagram
  class GenerationProgressViewModel {
    [NEW] drops fast members
  }
  class ProgressLog {
    [NEW] drops fast members
  }
```

## Flow

```mermaid
flowchart LR
  Run[GenerationRun] -- every report --> D[Desktop: drop if under 1 s] 
  Run -- every report --> C[CLI: drop if under 1 s]
```
