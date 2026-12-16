# Class diagram: VizArchitect.Core.Api and VizArchitect.Core

```mermaid
classDiagram
  class ISystemSessions {
    <<interface>>
    +PlanFileOf(path) PlanFileDto
    +SystemNameIn(path) string
    +Open(systemFile, editorId) IOpenSystem
  }
  class IOpenSystem {
    <<interface>>
    +FolderPath string?
    +HasUnsavedChanges bool
    +IsSystemOf(PlanFileDto) bool [NEW]
    +OpenPlanFile(path)
  }
  class PlanFileDto {
    <<record>>
    SystemFilePath
    PlanId
    Title
    IsSystemFileFound
  }
  class SystemFileFormat { Extension = ".vas" }
  class PlanFileFormat { Extension = ".vap" }
  class OpenSystem {
    +IsSystemOf(PlanFileDto) bool [NEW]
    -PathsAreSame(a, b)$
  }
  ISystemSessions ..> PlanFileDto
  IOpenSystem ..> PlanFileDto
  OpenSystem ..|> IOpenSystem
```
