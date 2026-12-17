# VizArchitect.App.Desktop: class diagram

```mermaid
classDiagram
  class SystemMapViewModel {
    +GenerateCode(list)
    +RefreshAllCode()
  }
  class GenerationProgressViewModel["GenerationProgressViewModel [CHANGED]"] {
    +OverallText
    +Lines
    +Report(GenerationProgressDto)
    +Clear()
  }
  class BuildUnitProgressLineViewModel["BuildUnitProgressLineViewModel [NEW]"] {
    +BuildUnitText
    +StageText
    +MemberText
  }
  class MapText["MapText [CHANGED]"]
  class IOpenSystem["«Core.Api» IOpenSystem"]
  SystemMapViewModel --> GenerationProgressViewModel
  SystemMapViewModel ..> IOpenSystem : GenerateCode(units, progress)
  GenerationProgressViewModel *-- BuildUnitProgressLineViewModel : one per build unit being read
  GenerationProgressViewModel ..> MapText
```

- The view model keeps a dictionary of lines by `BuildUnit`. It adds a line on a build unit's first
  report, updates it on later ones, and removes it on `Finished`. It still posts at most one UI
  update at a time, then applies every report received since the last update.
- `SystemMapView.axaml` `[CHANGED]`: under "Generating code…", the overall line, then an
  `ItemsControl` of build unit lines.
- If D1 picks option A, `Program.cs` and `App.axaml.cs` also change. That's in D1's write-up.
