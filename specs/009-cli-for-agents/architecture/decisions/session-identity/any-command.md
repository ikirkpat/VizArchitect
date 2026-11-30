# Option: Any command on this machine

| Layer | File | Change |
|---|---|---|
| CLI `Commands/` | `LockCommands.cs` [NEW] | `lock`, `unlock` |
| Core | `EditLock.cs` [CHANGED] | A `cli-session` lock on this `machine` lets any command-line change through |

Trade-offs:
- ✅ Nothing for the agent to pass.
- ⚠️ A second agent, or a person at the terminal, writes inside the first agent's session.

```mermaid
flowchart LR
  C([component add]) --> M{Lock is a cli-session on this machine?}
  M -- yes --> W[Change, save]
  M -- no --> X([locked error])
```
