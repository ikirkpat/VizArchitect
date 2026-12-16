# Flow: 5. Find links in TypeScript code

Runs inside the read ([flow 3](3-read-code.md)), in the Finding calls and Finding inheritance
stages. What Core does with linked projects is [flow 5.3](5-3-linked-build-units.md).

```mermaid
flowchart TB
  subgraph Node[node reader]
    CF[CallFinder: each shown member's code, MemberCode] --> U[UsedMembers: call, new, property or constant read / write, JSX element]
    U -->|hidden helper of this project| H[follow it, each once; credit shown callers]
    U -->|shown member or type| TR[TargetResolver]
    IF[InheritanceFinder: class extends / implements, interface extends] --> TR
    TR -->|declared in a file of this program, inside the folder| Same[same project]
    TR -->|declared outside the folder, not in node_modules, after realpath| PL[ProjectLinks: nearest folder above with package.json or tsconfig.json]
    TR -->|in node_modules| PK[PackageLocation: name + installed version; @types/x → x]
    TR -->|lib.es*.d.ts / lib.dom*.d.ts / node: module| PF[platform library: ECMAScript / DOM / Node]
    PL --> Refs[projectReferences: folders]
    Pr[ProjectLoader: tsconfig references outside the folder] --> Refs
    PK & PF --> Pkg[packages: only touched modules, types, members]
    Same & PL & PK & PF --> L[CodeLinkInfo: Calls / Inherits / Implements, CodeTargetInfo]
  end
  subgraph Adapter[.NET]
    RO[ReaderOutput] --> R[CodeReadResult: Links, ProjectReferences, Packages]
  end
  subgraph Core
    R --> RM[ReadMapping.Links] --> ST[(system folder: integrations, external packages)]
    R --> GR[GenerationRun: match or add build units, flow 5.3]
  end
  L & Refs & Pkg --> RO
```

Rules (request 5.1–5.5):

- Rendering `<StudentList />` is a "calls" link to `StudentList`. A JSX intrinsic element
  (`<div>`) isn't a link.
- A workspace package is found by the same rule as a file outside the folder. Its import resolves,
  through the `node_modules` link, to a real path outside `node_modules`.
- Links to another project use that project's own keys: paths relative to the reported folder.
- A frontend's calls to a backend over the network aren't seen (5.6, **A**).
