# Option: Hand-written parser

| Layer | File | Change |
|---|---|---|
| CLI | `ArgumentReader.cs` [NEW] | Splits `args` into command words, options and values |
| CLI | `CommandCatalog.cs` [NEW] | Our own list of commands, arguments and help text, for `describe` |

Trade-offs:
- ✅ No new package.
- ⚠️ We write and test parsing, errors and help ourselves.
- ⚠️ More code to keep in step as commands are added.

```mermaid
flowchart LR
  A[args] --> R[ArgumentReader] --> C[CommandCatalog lookup] --> H[Handler]
```
