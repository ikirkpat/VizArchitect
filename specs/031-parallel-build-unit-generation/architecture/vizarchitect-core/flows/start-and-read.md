# Flow: starting a run and reading side by side (breakdown 1, 2, 3, 3.1, 3.2, 3.3, 5)

The child's side of each read (below `ICodeReads`) waits on D1.

```mermaid
flowchart TB
  subgraph App["App (desktop or CLI)"]
    Start["Generate / Refresh All / code generate / code refresh-all"]
  end
  subgraph Api["Core.Api"]
    Gen["IOpenSystem.GenerateCode / RefreshAllCode\n(progress, buildUnitsAtOnce?)"]
  end
  subgraph CoreGen["Core: Generating"]
    CG["CodeGeneration.RunFor"]
    Limit{"buildUnitsAtOnce given?"}
    Set["IGenerationSettings.BuildUnitsAtOnce()\nmissing/bad → 5"]
    Begin["OpenSystem.BeginGenerating\n(write gate, edit lock)"]
    Run["GenerationRun.ReadAll\nqueue = requested, in order"]
    Pre{"problem before reading?\n(no adapter / code path / location)"}
    Pool["ReadPool.ReadOf(adapter, path)\nwaits for 1 of N slots"]
    Replay["MapInOrder: take next queued item,\nawait its read, map it (ReadMapping, RunPackages)"]
    More{"queue empty?"}
    Apply["GenerationRun.Apply → one GenerateCodeChange\n(write gate)"]
    End["OpenSystem.EndGenerating"]
  end
  subgraph Port["Port"]
    CR["«port» ICodeReads.Read (child: D1)"]
  end
  Store[("System folder: saved now (CLI)\nor on File → Save (desktop)")]

  Start --> Gen --> CG --> Limit
  Limit -- no --> Set --> Begin
  Limit -- yes --> Begin
  Begin --> Run --> Pre
  Pre -- yes --> Replay
  Pre -- no --> Pool --> CR
  CR -. "result" .-> Replay
  Replay --> More
  More -- no --> Replay
  More -- yes --> Apply --> End --> Store
```

- Every queued item's read is started as soon as it's queued. The pool holds it until a slot is free,
  so up to N run while the replay waits on the one whose turn it is.
- A build unit with a problem before reading takes no slot (BC2 answer 3.1.1: only units that are
  read get a child).
