# Option: inside the JSON answer

| Layer | File | Change |
|---|---|---|
| Commands | `Commands/ManCommand.cs` [NEW] | Builds `man` with `--install`; reads or installs through `ManPage` |
| Running | `Running/ManPage.cs` [NEW] | Reads the page file; copies it into the user's man folder |
| Output | `Output/ManPageOutput.cs`, `Output/ManPageInstallOutput.cs` [NEW] | `{ page }`, `{ installedTo, manPath }` |

**API contract:** see [../../cli/api-contract.md](../../cli/api-contract.md) (`man`).

- ✅ One answer shape for every command, so nothing special in the docs or `describe`.
- ✅ `--text` works as for any command.
- ⚠️ The page is one long JSON string with escaped newlines.

```mermaid
flowchart LR
  A([vizarchitect man]) --> C[ManCommand] --> R[SystemFolderRunner.Run] --> P[ManPage.Read]
  P --> F[(docs/vizarchitect.1 beside the app)]
  R --> W[AnswerWriter.Ok] --> O(["{ ok: true, result: { page } }"])
```
