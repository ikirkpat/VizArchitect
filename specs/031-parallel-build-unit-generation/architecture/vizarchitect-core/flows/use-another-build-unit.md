# Flow: a read finds another build unit (breakdown 4, 4.1–4.4)

```mermaid
flowchart TB
  subgraph Child["Read of A (task, via ICodeReads)"]
    Open["project opened"] --> PF["report ProjectsFound([B, P])"] --> Rest["rest of the read"] --> Res["result (ProjectReferences [B, P])"]
  end
  subgraph Parent["Core: GenerationRun (parent)"]
    BUP["BuildUnitProgress: ProjectsFound → run"]
    OPF["OnProjectsFound: for each path"]
    In{"inside code location?"}
    Own{"owner by today's rule"}
    Early["ReadPool.ReadOf(path) now\n(adapter: B's own, or A's for a new one)"]
    None["nothing to start"]
    Map["MapInOrder reaches A:\nOwnerOfProject per reference"]
    Plan["existing → its key\nalready planned → its key\nnew → BuildUnitNaming.FreeIdAndName (today's order)"]
    Chain["never generated or new → queue\n(read already under way from Early)"]
  end

  PF -. "CodeReadProgress.ProjectsFound" .-> BUP --> OPF --> In
  In -- no --> None
  In -- yes --> Own
  Own -- "generated already, or already read/reading" --> None
  Own -- "never generated, or no build unit yet" --> Early
  Res -. "result" .-> Map --> Plan --> Chain
```

- Loops: A finds B and B finds A. Each is read once (`ReadPool` keeps reads by project), and nothing
  waits on the other, so the run finishes (4.4).
- A read that sends no projects-found report still works. Its chained reads start when the replay
  maps it.
