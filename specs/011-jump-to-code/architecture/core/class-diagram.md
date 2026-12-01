# Core class diagram (Core, Core.Api, CodePort, CodePort.Net)

```mermaid
classDiagram
  namespace CodePort {
    class CodeNodeInfo {
      [CHANGED]
      +Spot: CodeSpotInfo?
    }
    class CodeSpotInfo {
      [NEW] record
      +FilePath: string (full)
      +Line: int
    }
  }
  namespace CodePort_Net {
    class SymbolReader {
      [CHANGED]
      type → first file by path order + line
      member → own file + line
    }
  }
  namespace Core_Api {
    class IOpenSystem {
      <<interface>>
      +CodeMapFor(request) CodeMapDto
    }
    class CodeBoxDto {
      [CHANGED]
      +Spot: CodeSpotDto?
    }
    class CodeSpotDto {
      [NEW] record
      +FilePath: string?
      +Path: CodePath?
      +Line: int?
      +Problem: string?
    }
    class IMachineSettings {
      [NEW]
      <<interface>>
      +CodeEditor() Task~CodeEditorDto?~
      +SetCodeEditor(CodeEditorDto) Task
      +HasShownEditorHint() Task~bool~
      +MarkEditorHintShown() Task
    }
    class CodeEditorDto {
      [NEW] record
      +EditorId: string
      +Command: string?
    }
  }
  namespace Core {
    class CodeNode {
      [CHANGED]
      +Spot: CodeSpot?
    }
    class CodeSpot {
      [NEW] record, Systems/
      +File: CodePath
      +Line: int
    }
    class ReadMapping {
      [CHANGED]
      full path → CodePath inside code location
    }
    class CodeNodeFileDocument {
      [CHANGED]
      +File: string?
      +Line: int?
    }
    class CodeSpotFinder {
      [NEW] CodeSpots/
      +WithSpots(CodeMapDto) CodeMapDto
      +NoCodeLocationProblem
      +CodeNotFoundProblem
      +RefreshNeededProblem
    }
    class IDiskProbe {
      [NEW] Storage/
      <<interface>>
      +IsFile(path) bool
      +IsFolder(path) bool
    }
    class OpenSystemApi {
      [CHANGED]
      CodeMapFor fills spots
    }
    class CodeMapBuilder {
      unchanged, disk-free
    }
    class MachineSettingsApi {
      [NEW] ApiAdapters/
    }
    class ICodeEditorSettings {
      [NEW] Settings/
      <<interface>>
    }
    class VizArchitectCoreOptions {
      [CHANGED]
      +CodeEditorSettingsFilePath
      +DefaultCodeEditorSettingsFilePath()
    }
  }

  CodeNodeInfo --> CodeSpotInfo
  SymbolReader --> CodeNodeInfo
  ReadMapping --> CodeNodeInfo
  ReadMapping --> CodeNode
  CodeNode --> CodeSpot
  CodeNodeFileDocument ..> CodeNode : CodeFiles maps
  OpenSystemApi ..|> IOpenSystem
  OpenSystemApi --> CodeMapBuilder
  OpenSystemApi --> CodeSpotFinder
  CodeSpotFinder --> IDiskProbe
  CodeSpotFinder --> CodeNode
  CodeBoxDto --> CodeSpotDto
  MachineSettingsApi ..|> IMachineSettings
  MachineSettingsApi --> ICodeEditorSettings
  IMachineSettings --> CodeEditorDto
```

**What `CodeSpotFinder` answers per box** (null = nothing to open; the item isn't offered)

| Box | Spot |
|---|---|
| Component, package, package node, namespace, folder | null |
| Build unit, no code path | null |
| Build unit, code path is a folder on disk | null |
| Build unit, no code location on this machine | Problem: no code location set |
| Build unit, code path missing on disk | Problem: code not found |
| Build unit, code path is a file | FilePath, Path, Line = null |
| Code file | Path = build unit's project folder + folder names + file name; Line = null; Problem if missing / no code location |
| Type or member with no noted place | Problem: refresh needed |
| Type or member | FilePath, Path, Line; Problem if missing / no code location |

Problem texts are constants on `CodeSpotFinder`, written for the user, in the style of
`CodeGeneration.NoCodeLocationProblem`. `IDiskProbe`'s only implementation is
`FileSystemDiskProbe` (`Storage/`), registered in `AddVizArchitectCore`. Core's tests use
`FakeDiskProbe`.
