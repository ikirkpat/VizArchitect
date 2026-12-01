# Option: hand-written roff

| Layer | File | Change |
|---|---|---|
| Docs | `docs/cli/vizarchitect.1` [NEW] | The man page, in roff with the `man` macros (`.TH`, `.SH`, `.TP`, `.B`, `.I`) |
| Build | `src/Apps/VizArchitect.App.Cli/VizArchitect.App.Cli.csproj` [CHANGED] | Copies `docs/cli/**` to `docs/` beside the app |

**API contract:** none.

- ✅ No tools beyond `dotnet build`; the file in the repo is exactly the file `man` reads.
- ✅ An agent reading `vizarchitect man`'s answer sees the same text that's in the repo.
- ⚠️ Roff is less familiar to edit than Markdown; a typo in a macro shows up only when the page
  is opened with `man`.
- ⚠️ The one non-Markdown file in `docs/`.

```text
docs/cli/
  vizarchitect.1        <- edited by hand, copied as is
```
