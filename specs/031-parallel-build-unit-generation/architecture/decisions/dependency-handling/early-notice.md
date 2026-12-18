# Option A: Early notice, no answer

`CodeReadProgress` gets one more kind of report, **projects found**, carrying the full paths of
the projects the code references. The C# adapter sends it right after opening the project. The
TypeScript reader sends it after parsing `tsconfig` / `package.json`. The worker passes it up as a
`projects` line. When the parent gets it, it runs today's ownership rule on each path, without
planning anything yet:

- an existing build unit that was already generated: nothing to do;
- an existing build unit that was never generated, or a project inside the code location with no
  build unit: start its read now (keyed by adapter + path), if it isn't read or reading already;
- a project outside the code location: nothing (it's an external package).

The read carries on and never waits. The final mapping in today's order (fixed above) finds the
read already done or under way.

## Changes

| Layer | File | Change |
|---|---|---|
| CodePort | `CodeReadProgress.cs` | `[CHANGED]` `ProjectsFound(paths)` report; `ProjectPaths` field |
| CodePort.Net | `ProjectLoader.cs` / `CSharpCodeAdapter.cs` | `[CHANGED]` reports projects found after opening the project |
| CodePort.TypeScript | `reader/src/projectLoader.ts`, `ReaderOutput.cs` | `[CHANGED]` writes and takes a `projects` line |
| Core | `Generating/ReadPool.cs` | `[NEW]` the slots, the reads by project, `StartEarly(path, adapter)` |
| Core | `Generating/GenerationRun.cs` | `[CHANGED]` replays today's order over the pool; handles projects found |
| Core | `Generating/BuildUnitProgress.cs` | `[CHANGED]` hands projects found to the run instead of the caller |

## Trade-offs

- ✅ A dependency starts reading as soon as it's known, so chains overlap.
- ✅ Nothing waits on anything but a free slot, so loops and full slots can't freeze the run.
- ✅ A read that sends no notice (an older adapter, a fake in tests) still works: the replay starts
  its chained reads when it maps it.
- ⚠️ Changes the language port and both adapters.
- ⚠️ An early read might start for a project whose read later fails. That's harmless: it's the same
  read today's rules would make.

## Class diagram

```mermaid
classDiagram
  class CodeReadProgress["CodeReadProgress [CHANGED]"] {
    +ProjectPaths
    +ProjectsFound(paths)$
  }
  class GenerationRun["GenerationRun [CHANGED]"] {
    +ReadAll(requested)
    -OnProjectsFound(item, paths)
    -MapInOrder()
  }
  class ReadPool["ReadPool [NEW]"] {
    +ReadOf(adapterId, fullPath, name)
  }
  class ICodeReads["«port» ICodeReads [NEW]"]
  GenerationRun --> ReadPool
  ReadPool --> ICodeReads
  GenerationRun ..> CodeReadProgress
```

## Flow: using another build unit (breakdown 4)

```mermaid
flowchart TB
  subgraph Child["Child: reading A"]
    Open["open project"] --> Notice["report projects found [B]"] --> Rest["read members, calls, flows"] --> Res["result"]
  end
  subgraph Parent["Parent: GenerationRun"]
    Rule{"B owner by today's rule"}
    Start["ReadPool: start B's read"]
    Skip["nothing to start"]
    Map["map in today's order: A, then B, plan names"]
  end
  Notice -. "projects line" .-> Rule
  Rule -- "never generated / new" --> Start
  Rule -- "generated / outside package" --> Skip
  Res --> Map
  Start --> Map
```
