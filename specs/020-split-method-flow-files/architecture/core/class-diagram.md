# VizArchitect.Core: class diagram

Only `Storage/` changes. Domain types (`BuildUnitCode`, `CodeNode`, `MethodFlow`, `FlowStep`)
are unchanged and shown for context.

```mermaid
classDiagram
  class ISystemFolderStore {
    <<interface>>
    Load(folder)
    Save(system, folder, filesToWrite, filesToDelete)
    StampOf(folder, planFiles)
  }
  class JsonSystemFolderStore {
    [CHANGED]
    FormatVersion = 10
    FlowsFolderName = "flows" [NEW]
    JsonOptions (indented)
    CompactJsonOptions [NEW] (no indent, nulls left out)
    AddCode(folder, components) [CHANGED: reads flows/c.b/]
    WriteItem(system, folder, item) [CHANGED: code ⇒ flow files, stale deletes, code file]
    DeleteItem(system, folder, item) [NEW: code ⇒ flows folder, then code file]
    SerializeItem(system, item) [CHANGED: compact for code and packages]
  }
  class CodeFiles {
    [CHANGED]
    ToDocument(buildUnit, code) BuildUnitCodeFileDocument
    FlowDocumentsOf(code) List~FlowFileDocument~ [NEW]
    FromDocument(document, flows, owner, filePath) BuildUnitCode [CHANGED]
  }
  class FlowFileNames {
    [NEW]
    NameOf(memberKey) string
  }
  class BuildUnitCodeFileDocument {
    [CHANGED]
    componentId, buildUnitId, lastGeneratedAt, codeProblem
    nodes, links
    hasFlowFiles [NEW, replaces hasFlows]
  }
  class CodeNodeFileDocument {
    [CHANGED]
    key, kind, kindLabel, name, namespaceParent, folderParent, file, line
    flow [REMOVED]
  }
  class FlowFileDocument {
    [CHANGED]
    member [NEW]
    steps
  }
  class FlowStepFileDocument {
    key, kind, uses…, text, name, line, branches
  }
  class FlowBranchFileDocument {
    label, steps
  }
  class SafeFileWriter {
    Write(path, text)
  }
  class BuildUnitCode {
    Nodes, Links, HasFlows
  }
  class CodeNode {
    Key, Flow
  }
  class MethodFlow {
    Steps
  }

  ISystemFolderStore <|.. JsonSystemFolderStore
  JsonSystemFolderStore --> CodeFiles
  JsonSystemFolderStore --> FlowFileNames
  JsonSystemFolderStore --> SafeFileWriter
  CodeFiles --> BuildUnitCodeFileDocument
  CodeFiles --> FlowFileDocument
  BuildUnitCodeFileDocument --> CodeNodeFileDocument
  FlowFileDocument --> FlowStepFileDocument
  FlowStepFileDocument --> FlowBranchFileDocument
  FlowBranchFileDocument --> FlowStepFileDocument
  CodeFiles ..> BuildUnitCode : maps
  BuildUnitCode --> CodeNode
  CodeNode --> MethodFlow
```

Notes:

- `FlowFileNames.NameOf`: the key without its `X:` prefix and parameter list, its last two dotted
  parts, every character outside `A–Z a–z 0–9 . _ -` as `_`, cut to 60 characters, then `-`, the
  first 12 lowercase hex characters of the key's SHA-256, then `.json` (D1).
- `CodeFiles` writes empty step and branch lists as `null` so `CompactJsonOptions` leaves them out
  (D3). Readers already treat `null` as empty.
- `ExternalPackageFileDocument` reuses `CodeNodeFileDocument`; package nodes never had flows.
