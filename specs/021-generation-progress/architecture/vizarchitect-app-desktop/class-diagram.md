# VizArchitect.App.Desktop: class diagram

```mermaid
classDiagram
  direction LR
  class SystemMapViewModel {
    IsGenerating
    GenerationProgress : GenerationProgressViewModel [NEW]
    GenerateCode(units) [CHANGED]
    RefreshAllCode() [CHANGED]
    RunGeneration(generate) [CHANGED]
  }
  class GenerationProgressViewModel {
    <<ObservableObject>> [NEW]
    BuildUnitText
    StageText
    MemberText
    HasMember
    Report(dto)
    Clear()
  }
  class IOpenSystem {
    <<interface, Core.Api>>
    GenerateCode(units, progress) [CHANGED]
    RefreshAllCode(progress) [CHANGED]
  }
  class MapText {
    GeneratingCode
    GenerationBuildUnitFormat [NEW]
    GenerationMemberCountFormat [NEW]
    stage names [NEW]
  }
  class SystemMapView {
    <<axaml>> BusyOverlay [CHANGED]
  }
  SystemMapViewModel --> GenerationProgressViewModel
  SystemMapViewModel --> IOpenSystem : passes GenerationProgress as progress
  GenerationProgressViewModel ..|> IProgress~GenerationProgressDto~
  GenerationProgressViewModel --> MapText
  SystemMapView --> GenerationProgressViewModel : binds
```

- `GenerationProgressViewModel.Report` is called on Core's reading thread. It keeps only the
  latest report (under a lock) and, if no update is already waiting, posts one to the UI thread's
  `SynchronizationContext` (captured when the view model is made). With no context (unit tests),
  it applies right away. So the UI thread draws the newest progress and never queues up thousands
  of stale updates.
- `RunGeneration` calls `Clear()` before and after a run, so the overlay never shows a past run.
- Every generate path (build unit menu, Refresh All, confirming a new build unit or code path)
  already goes through `SystemMapViewModel.GenerateCode` / `RefreshAllCode`, so all of them show
  progress.

## Overlay (`SystemMapView.axaml`, `BusyOverlay`)

```
Generating code…                                   18pt (as today)
MiRead.Core · build unit 3 of 13                   14pt
Reading method flows · member 120 of 996           14pt, gray   ("Loading project…" with no count)
Service.Place                                      14pt, monospace, cut with … if too wide; hidden with no member
```
