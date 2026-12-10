# System architecture: Keep each member's method flow in its own file

Only `VizArchitect.Core`'s `Storage/` changes. The desktop app, the command-line app,
`VizArchitect.Core.Api`, the language adapter and every `Editing/` change are untouched: a build
unit's flows are written and deleted as part of its code (`ItemRef.ForBuildUnitCode`), so no change
lists flow files, and the whole system, flows included, is still loaded into memory at once.

```mermaid
flowchart LR
  Desktop[VizArchitect.App.Desktop]
  Cli[VizArchitect.App.Cli]
  Api[VizArchitect.Core.Api]
  subgraph Core[VizArchitect.Core]
    Editing[Editing: OpenSystem, changes]
    Store["Storage: JsonSystemFolderStore [CHANGED]"]
    Names["Storage: FlowFileNames [NEW]"]
  end
  subgraph Folder[System folder on disk]
    CodeFiles["code/&lt;c&gt;.&lt;b&gt;.json [CHANGED: no flows, minified]"]
    FlowFiles["flows/&lt;c&gt;.&lt;b&gt;/&lt;Type.Member-hash&gt;.json [NEW, minified]"]
    PackageFiles["external-packages/*.json [CHANGED: minified]"]
    Readable["system file, components, build units, external systems, package groups, plans [unchanged, indented]"]
  end
  Desktop --> Api
  Cli --> Api
  Api --> Editing
  Editing -->|ISystemFolderStore| Store
  Store --> Names
  Store --> CodeFiles
  Store --> FlowFiles
  Store --> PackageFiles
  Store --> Readable
```

Nuances:

- **Old folders (BC3).** The code file's `hasFlows` becomes `hasFlowFiles`. A code file written
  before this change has no `hasFlowFiles`, so it loads with `HasFlows = false`, its inline `flow`s
  are skipped, and scoping into one of its methods gives today's `NotRefreshedReason` ("Refresh this
  build unit to see its method flows."). A refresh writes the new layout. `FormatVersion` goes to
  `10`, so an older app refuses a folder this one wrote.
- **Flows still reference, never copy** (request goal 3). A flow file holds only its member's own
  steps; a member use names the member it uses, exactly as `FlowStepFileDocument` does today.
- **Save order** keeps today's guarantee that no file is ever half written: flow files first, then
  the build unit's stale flow files are deleted, then the code file last. Deleting goes flows folder
  first, then code file.
- **Sample system.** `sample_systems/MiRead` (used by the performance tests, not in git) must be
  refreshed after the change, or its flows read as not refreshed.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | What is each member's flow file named? | [flow-file-names](decisions/flow-file-names/question.md) | Decided: Readable name plus hash |
| D2 | Where do flow files go in the system folder? | [flow-folder-layout](decisions/flow-folder-layout/question.md) | Decided: `flows/` folder per build unit |
| D3 | How far are generated files shrunk? | [compact-shape](decisions/compact-shape/question.md) | Decided: Minify and drop empties |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:** the D2 option's save step said flows would be written to a temporary
folder and swapped in. That leaves a window with no flows, and files inside a `*.saving` folder
aren't left out of stamps. Changed to writing each file through `SafeFileWriter` in the real folder,
matching today's per-file guarantee. Request actions 2, 4, 5, 6 and 7 got flow charts by folding
them into the save, load and view flows (their actions say which). No endpoint changes, so C3 holds
with no API contract.
