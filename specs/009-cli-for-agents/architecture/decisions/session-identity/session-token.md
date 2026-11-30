# Option: Session token

| Layer | File | Change |
|---|---|---|
| CLI `Commands/` | `LockCommands.cs` [NEW] | `lock` (prints `{ session }`), `unlock` |
| CLI `Running/` | `SessionToken.cs` [NEW] | Reads `--session` or `VIZARCHITECT_SESSION` |
| Core.Api | `ISystemSessions.Open(folder, editorId?)` [CHANGED] | Opens as that editor: the session's ID, or none for a single command |
| Core.Api | `ISystemSessions.StartEditSession(folder)` / `EndEditSession(folder, id)` [NEW] | Take and let go of a `cli-session` lock |

Trade-offs:
- ✅ Two agents can't write under each other's session.
- ✅ The token is the lock record's `holderId`; nothing else to keep.
- ⚠️ The agent must keep the token (or set the environment variable).

```mermaid
flowchart LR
  L([lock]) --> S[StartEditSession] --> P([prints session token])
  C([component add --session t]) --> O[Open as editor t] --> M{Lock holder = t?}
  M -- yes --> W[Change, save, refresh lastActivity]
  M -- no --> X([locked error])
```
