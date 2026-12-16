# Class diagram: VizArchitect.App.Desktop (with the shared modules it uses)

Every action of the desktop app merged. The CLI uses the same shared classes (see
[its class diagram](../vizarchitect-app-cli/class-diagram.md)). The reading classes inside the
reader (levels, links, flows) are left out until D5 is decided.

```mermaid
classDiagram
  direction LR

  namespace Desktop {
    class App { CreateMainWindow() [CHANGED: AddTypeScriptCodeAdapter] }
    class BuildUnitDialogViewModel { LanguageAdapters }
  }

  namespace CodePort {
    class ICodeAdapter {
      <<interface>>
      Id
      Name
      NaturalGrouping
      Read(path, progress)
      ProjectOf(fullPath) [NEW]
    }
    class ICodePlanningHelp {
      <<interface>>
      AdapterId
      Help
      KeyFor()
      NameFor()
    }
    class CodeReadResult
  }

  namespace CodePortNet {
    class CSharpCodeAdapter { ProjectOf() [NEW: path as is] }
  }

  namespace CodePortTypeScript {
    class TypeScriptCodeAdapter {
      [NEW]
      Id = typescript
      Name = TypeScript
      NaturalGrouping = Folder
      Read()
      ProjectOf()
      NotFoundFormat
      NotAProjectFormat
      NoProjectFormat
      NoNodeFormat
      CannotLoadFormat
    }
    class ProjectPath {
      [NEW]
      Check(path)
      FolderOf(path)
    }
    class NodeReader {
      [NEW]
      Run(path, progress)
    }
    class ReaderOutput {
      [NEW]
      progress lines
      result JSON
      problem
    }
    class TypeScriptPlanningHelp {
      [NEW]
      module, class, abstract class,
      interface, enum, type alias, namespace;
      members: function, constant,
      method, property, field, constructor, enum value
    }
    class TypeScriptCodeKeys {
      [NEW]
      folder:path, file:path,
      ns-folder:path, ns-file:path,
      module:path, type:path#Name,
      member:path#Type.name
    }
    class TypeScriptKindLabels { [NEW] «module» «type» «namespace» «function» ... }
    class ServiceCollectionExtensions { [NEW] AddTypeScriptCodeAdapter() }
  }

  namespace Core {
    class GenerationRun {
      -OwnerOfProject()
      -ExistingOrPlanned() [CHANGED: compares ProjectOf]
    }
    class PlanningHelpFinder { HelpFor(adapterId) }
    class NaturalGroupings { For() }
  }

  App ..> ServiceCollectionExtensions
  BuildUnitDialogViewModel ..> ICodeAdapter : listed via IOpenSystem.LanguageAdapters
  ICodeAdapter <|.. CSharpCodeAdapter
  ICodeAdapter <|.. TypeScriptCodeAdapter
  ICodePlanningHelp <|.. TypeScriptPlanningHelp
  TypeScriptCodeAdapter --> ProjectPath
  TypeScriptCodeAdapter --> NodeReader
  NodeReader --> ReaderOutput
  ReaderOutput ..> CodeReadResult
  TypeScriptPlanningHelp --> TypeScriptCodeKeys
  TypeScriptPlanningHelp --> TypeScriptKindLabels
  ServiceCollectionExtensions ..> TypeScriptCodeAdapter
  ServiceCollectionExtensions ..> TypeScriptPlanningHelp
  GenerationRun --> ICodeAdapter
  PlanningHelpFinder --> ICodePlanningHelp
  NaturalGroupings --> ICodeAdapter
```

**Domain concepts → code**

| Concept | Where |
|---|---|
| Language Adapter | `ICodeAdapter`, `TypeScriptCodeAdapter` (ID `typescript`) |
| Build Unit | Core `BuildUnit`; code path checked by `ProjectPath`; matched by `ProjectOf` |
| Code Folder, Code File | `CodeNodeKind.Folder` / `File`, keys `folder:` / `file:`; mirrored as `Namespace` kind `ns-folder:` / `ns-file:` (D6) |
| Module | `CodeNodeKind.Type`, «module», key `module:<path>` |
| Type | `CodeNodeKind.Type`, «class» «abstract class» «interface» «enum» «type» «namespace», key `type:<path>#<Name>` (nested: `#<Outer>.<Name>`) |
| Member | `CodeNodeKind.Member`, key `member:<path>#<Type>.<name>`; functions and methods add `(<param types>)` |
| Namespace (grouping) | the mirrored `ns-folder:` / `ns-file:` nodes |
| External Package | `CodePackageInfo`, `name@version` from the installed `package.json` |
| Plan | `TypeScriptPlanningHelp` kinds and `KeyFor` / `NameFor` |

The `.NET` side's files are under `src/Adapters/VizArchitect.CodePort.TypeScript/`. The reader's
source is under `reader/src/` there (D4).
