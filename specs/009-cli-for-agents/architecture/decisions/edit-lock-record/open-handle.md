# Option: Open file handle

| Layer | File | Change |
|---|---|---|
| Core `Storage/` | `IEditLockStore.cs`, `JsonEditLockStore.cs` [NEW] | As the heartbeat option, plus `Hold` keeps the file open (shared read) while a desktop or command holds the lock |
| Core `Editing/` | `EditLock.cs` [NEW] | Stale when the file can be opened exclusively (no one holds it open), or, for a session, 10 minutes after `lastActivity` |

Trade-offs:
- ✅ No writes while holding; a crash releases the handle at once.
- ⚠️ Two staleness rules (handle for desktop and commands, time for sessions).
- ⚠️ Whether an open handle blocks others differs by OS and isn't reliable on network folders.
- ⚠️ Harder to test without real files.

```mermaid
flowchart LR
  A[Read lock] --> H{Holder is a session?}
  H -- yes --> T{10 min since lastActivity?}
  H -- no --> O{Can open file exclusively?}
  T -- yes --> S[Stale]
  O -- yes --> S
```
