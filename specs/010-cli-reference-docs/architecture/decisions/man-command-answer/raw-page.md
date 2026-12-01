# Option: the page on its own

| Layer | File | Change |
|---|---|---|
| Commands | `Commands/ManCommand.cs` [NEW] | Builds `man`; without `--install`, writes the page straight to the output |
| Running | `Running/ManPage.cs` [NEW] | Reads the page file; copies it into the user's man folder |
| Output | `Output/ManPageInstallOutput.cs` [NEW] | `{ installedTo, manPath }` for `--install` only |
| Docs | `conventions.md` (CLI) [CHANGED] | An exception: `man` prints the page as is |

**API contract:** `man` → the roff text, not JSON; exit 0. Failures are still JSON.

- ✅ Easiest to read; can be piped straight to `man -l -`.
- ⚠️ One command an agent can't parse as JSON; a success and a failure have different forms.
- ⚠️ `describe`, the docs and the conventions all need a special case.

```mermaid
flowchart LR
  A([vizarchitect man]) --> C[ManCommand] --> P[ManPage.Read]
  P --> F[(docs/vizarchitect.1 beside the app)]
  C --> O([roff text, exit 0])
```
