# Option B: Cancel through the port

## Changes

| Layer | File | Change |
|---|---|---|
| CodePort | `ICodeAdapter.cs` | `[CHANGED]` `Read(path, progress, CancellationToken)` |
| CodePort.Net | `ProjectLoader.cs`, `ProjectReader.cs` | `[CHANGED]` pass the token to `OpenProjectAsync`; check it between members |
| CodePort.TypeScript | `NodeReader.cs` | `[CHANGED]` kill `node` when the token is set |
| Core | `ReadPool.cs`, `TaskCodeReads.cs`, `GenerationRun.cs` | on an exception: cancel, wait for reads to stop, rethrow |
| Tests | the fake adapters | take the token |

## Trade-offs

- ✅ Reads stop within moments; the error shows quickly.
- ✅ The groundwork a future **Cancel** button needs.
- ⚠️ Changes the port and both adapters for a path that today only a bug reaches.

## Flow (breakdown 8.3)

```mermaid
flowchart LR
  Err["exception in mapping"] --> Cancel["token cancelled"] --> Adapters["adapters stop early"] --> Throw["rethrow → app shows error"]
```
