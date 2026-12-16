# Flow: 4. Fill the levels below a TypeScript build unit

Runs inside the read ([flow 3](3-read-code.md)), in the Reading members stage.

```mermaid
flowchart TB
  subgraph Node[node reader]
    PR[ProjectReader] -->|Reading members, total| RP[ReadProgress]
    PR --> SR[SymbolReader]
    SR --> F[each source file of the program]
    F -->|exports anything, per checker.getExportsOfModule, declared in this file| M[module node «module», named after the file; default export under its own name or the file's]
    F -->|no exports| Skip[no module]
    F --> FF[folder chain + file node; ns-folder / ns-file copies D6]
    M --> T[types inside: class, abstract class, interface, enum, «type» alias, «namespace»]
    T --> TM[members: shownMembersOf]
    M --> MM[module members: exported functions «function», constants «constant»]
    TM & MM --> V{Visibility.isShown}
    V -->|private, protected, #name| Hide[hidden]
    V -->|shown| N[CodeNodeInfo: key, kind, label, name, both parents, spot, details]
    N -->|each member| RP
  end
  subgraph Adapter[.NET]
    RO[ReaderOutput] --> R[CodeReadResult.Nodes]
  end
  subgraph Core
    R --> RM[ReadMapping.Nodes] --> ST[(system folder: code nodes)]
  end
  N --> RO
```

Rules (request 4.1–4.8):

- **Parents.** A folder's parent is its folder. A file's parent is its folder. A module's folder
  parent is its file, and its namespace parent is the file's `ns-file:` copy. Types and module
  members have their module as both parents. A type's members have the type as both. A
  «namespace» holds its own exported functions, constants and types, like a module.
- **Re-exports** (`export { x } from './x'`, `export * from …`) aren't nodes. Only the declaration
  where it's written is.
- **Type alias members.** An object-shaped alias (a type literal) has its properties and methods as
  members. Any other shape has none.
- **Class members.** A getter and setter of the same name are one property. Constructors, fields,
  static members and methods are members. Enum values are members of their enum.
- **Spot.** Each type and member gets its file and the 1-based line of its name. A module gets its
  file at line 1.
- **Details.** Each member carries `parameters` and `returnType` in `TypeScriptPlanningHelp`'s field
  names, as written. `KeyFor` / `NameFor` must give back the same key and name (integration test).
