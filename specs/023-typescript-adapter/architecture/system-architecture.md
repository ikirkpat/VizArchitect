# System Architecture: TypeScript adapter

```mermaid
flowchart LR
  subgraph Machine[Architect's machine]
    Desktop[VizArchitect.App.Desktop]
    Cli[VizArchitect.App.Cli]
    subgraph Shared[shared modules]
      Core[VizArchitect.Core]
      Port[VizArchitect.CodePort CHANGED]
      Net[VizArchitect.CodePort.Net CHANGED]
      TS[VizArchitect.CodePort.TypeScript NEW]
    end
    Node[[node process NEW: typescript-reader/reader.js]]
    Proj[(TypeScript project + node_modules)]
    Dotnet[[.NET SDK build host]]
  end

  Desktop --> Core
  Cli --> Core
  Desktop -.AddTypeScriptCodeAdapter NEW.-> TS
  Cli -.AddTypeScriptCodeAdapter NEW.-> TS
  Desktop -.AddCSharpCodeAdapter.-> Net
  Cli -.AddCSharpCodeAdapter.-> Net
  Core --> Port
  Net --> Port
  TS --> Port
  Net --> Dotnet
  TS -->|starts, reads stdout| Node
  Node -->|reads| Proj
```

Notes:

- **The reader is a helper process, like Roslyn's build host** (D2). `TypeScriptCodeAdapter` starts
  `node typescript-reader/reader.js <path>` from the app's folder. The reader writes one progress
  line per stage and member, then the result as JSON. A missing `node`, a crash or bad output
  becomes a problem text, never an exception.
- **The compiler is our own, TypeScript 6.x** (D3). It's bundled into the reader, so the project's
  own TypeScript version doesn't matter, 7.x included. The reader sets `ignoreDeprecations` and
  reads past diagnostics, so old `tsconfig` settings don't stop a read.
- **The reader is TypeScript, bundled at build time** (D4). An MSBuild target in the adapter
  project runs `npm ci` and esbuild (bundling the pinned `typescript` 6.x) and copies `reader.js` to
  `typescript-reader/` in the output. A single-file publish keeps that folder on disk.
- **Grouping by namespace is handled in the adapter** (D6). It writes a namespace-kind copy of each
  folder and file, so Core's groupings need no change.
- **Linked projects are matched through the port** (D7). `ICodeAdapter.ProjectOf(path)` says which
  path stands for a project. Core compares it for each existing and planned build unit. The C#
  adapter returns the path unchanged, so C# matching stays the same.
- **The reading rules are not designed yet** (D5 deferred). Request actions 4 (levels), 5 (links)
  and 6 (method flows) wait on where the rules live. Their designs are in D5's option write-ups.
  Their code keys are fixed here, because planning needs them (see the class diagram).
- **No API endpoints and no database.** Both apps are local. Nothing in the system folder's file
  format changes.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | Where does the TypeScript adapter's code live? | [new-projects](decisions/new-projects/question.md) | Decided: New adapter and test projects |
| D2 | How does the .NET app read TypeScript code? | [reading-engine](decisions/reading-engine/question.md) | Decided: Node helper process |
| D3 | Which copy of the TypeScript compiler does the reader use? | [compiler-version](decisions/compiler-version/question.md) | Decided: Ship our own, amended (pinned to 6.x) |
| D4 | What is the Node reader written in, and how is it built? | [reader-source](decisions/reader-source/question.md) | Decided: TypeScript, bundled by MSBuild |
| D5 | Which side applies the reading rules, Node or .NET? | [rules-split](decisions/rules-split/question.md) | Deferred |
| D6 | How does grouping by namespace show folders for a TypeScript build unit? | [namespace-grouping](decisions/namespace-grouping/question.md) | Decided: Adapter: mirror folders as namespaces |
| D7 | How is a linked TypeScript project matched to a build unit? | [linked-build-units](decisions/linked-build-units/question.md) | Decided: Port: adapter says which folder a path is |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred
  decision affects. (Actions 4, 5 and 6 are left out for D5. 5.3's matching in Core has a flow,
  since D7 decided it.)
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an
  API contract is in a flow chart. (No endpoints.)
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise. (D6 departs from the CodePort rule that a node's kind decides its place
  in each grouping, as decided.)
- [ ] C6 no decision is deferred. **Fails:** D5 (rules-split) is deferred. Run `/mich-architect 023`
  again to decide it, which also designs actions 4, 5 and 6.

**Fixed while checking:**

- C2: Module, Type, Member, Namespace, Code Folder and Code File were only in the deferred actions.
  The planning help (action 8) touches them, so they were added to the desktop class diagram as
  `TypeScriptPlanningHelp`'s kinds and `TypeScriptCodeKeys`.
- C4: added `docs/conventions/typescript-code-style.md` (D4), the `Directory.Build.targets` note
  in both component docs, and the CodePort doc's new `ProjectOf` (D7).
- C1: action 7 (view, **A**) had no flow; added one to show that no layer changes.
