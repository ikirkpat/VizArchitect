# Class diagram: VizArchitect.App.Desktop (with the shared modules it uses)

Every action of the desktop app merged. The CLI uses the same shared classes (see
[its class diagram](../vizarchitect-app-cli/class-diagram.md)). The `Reader` namespace is the Node
reader's TypeScript modules (D5: Node writes the port's records); each is a file in `reader/src/`,
named in camelCase there.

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
      Parse(line)
      ToResult() CodeReadResult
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

  namespace Reader {
    class Main {
      [NEW]
      run(path)
      writes progress / result / problem lines
    }
    class ProjectLoader {
      [NEW]
      tsconfig files of the path
      references inside the folder
      one program: allowJs, ignoreDeprecations
      packages installed?
    }
    class ProjectReader { [NEW] runs the stages, counts shown members }
    class SymbolReader {
      [NEW]
      folders, files, ns copies (D6)
      modules, types, members
      default exports; skips re-exports
      getter+setter = one property
      spots
      shownMembersOf()
    }
    class Visibility { [NEW] isShown(): exported; not private / protected / #name }
    class CallFinder { [NEW] calls, new, property and constant use, JSX elements; follows hidden helpers }
    class InheritanceFinder { [NEW] class extends / implements, interface extends }
    class UsedMembers { [NEW] the shown member a node uses, via the checker }
    class MemberCode { [NEW] a member's body: function, method, accessor, const with function }
    class TargetResolver { [NEW] same project / other project folder / package / platform }
    class PackageLocation { [NEW] node_modules name + installed version; @types → its package; platform: ECMAScript, DOM, Node }
    class ProjectLinks { [NEW] linked project folders: references, workspace packages, files outside the folder }
    class FlowReader { [NEW] each shown member with code }
    class StatementSteps { [NEW] statements and expressions → steps }
    class JsxSteps { [NEW] elements → uses; && / || in JSX → decisions }
    class ArrayLoops { [NEW] map, forEach, filter, reduce, some, every, find... → loop with callback steps }
    class HelperInliner { [NEW] hidden helpers in line, once per path }
    class InnerFunctions { [NEW] arrow functions, function expressions, nested functions }
    class FlowStepKeys { [NEW] keys like 2.0.1 }
    class FlowLabels { [NEW] branch and exit words }
    class CodeKeys { [NEW] keys, same as TypeScriptCodeKeys }
    class NodeNames { [NEW] shown names; progressNameOf() }
    class KindLabels { [NEW] «module» «class» «type» ... }
    class MemberDetails { [NEW] parameters, returnType }
    class ReadProgress { [NEW] stage and member lines }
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
  NodeReader ..> Main : node process, stdout lines
  Main --> ProjectLoader
  Main --> ProjectReader
  ProjectReader --> SymbolReader
  ProjectReader --> CallFinder
  ProjectReader --> InheritanceFinder
  ProjectReader --> FlowReader
  ProjectReader --> ProjectLinks
  ProjectReader --> ReadProgress
  SymbolReader --> Visibility
  SymbolReader --> CodeKeys
  SymbolReader --> NodeNames
  SymbolReader --> KindLabels
  SymbolReader --> MemberDetails
  CallFinder --> UsedMembers
  CallFinder --> MemberCode
  CallFinder --> TargetResolver
  InheritanceFinder --> TargetResolver
  FlowReader --> StatementSteps
  FlowReader --> MemberCode
  StatementSteps --> JsxSteps
  StatementSteps --> ArrayLoops
  StatementSteps --> HelperInliner
  StatementSteps --> InnerFunctions
  StatementSteps --> FlowStepKeys
  StatementSteps --> FlowLabels
  StatementSteps --> UsedMembers
  TargetResolver --> PackageLocation
  TargetResolver --> ProjectLinks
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
| Member | `CodeNodeKind.Member`, key `member:<path>#<Type>.<name>` (a module's own: `member:<path>#<name>`); functions and methods add `(<param types>)` |
| Namespace (grouping) | the mirrored `ns-folder:` / `ns-file:` nodes |
| External Package | `CodePackageInfo`, `name@version` from the installed `package.json` (`@types/x` counts as `x`); its touched modules at its top, named by import path (`react`, `react-dom/client`) |
| Platform library | `CodePackageInfo.IsPlatform`: `ECMAScript` (the compiler's `lib.es*.d.ts`), `DOM` (`lib.dom*.d.ts`), `Node` (`node:` modules, from `@types/node`) |
| Integration ("calls", "inherits", "implements") | `CodeLinkInfo` from `CallFinder` and `InheritanceFinder` |
| Method Flow, Member Use, Decision, Loop, Try Block, Exit, Inner Function | `CodeFlowInfo` / `CodeStepInfo` from `FlowReader` |
| Plan | `TypeScriptPlanningHelp` kinds and `KeyFor` / `NameFor` |

The `.NET` side's files are under `src/Adapters/VizArchitect.CodePort.TypeScript/`. The reader's
source is under `reader/src/` there (D4).

## Reader output (stdout, one JSON object per line)

| Line | Fields |
|---|---|
| progress | `{ "progress": { stage, memberName?, memberNumber, memberTotal } }` |
| result (last) | `{ "result": { nodes, links, projectReferences, packages, flows } }`, the port's records in camelCase, `kind`s as the enum names |
| problem (last) | `{ "problem": string }`, written for the user |

`ReaderOutput` turns each line into a `CodeReadProgress`, or the last into a `CodeReadResult`.
Anything else (no last line, bad JSON, a non-zero exit) is `CannotLoadFormat` with standard error's
first line.
