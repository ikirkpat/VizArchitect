# Option: Markdown, converted on build

| Layer | File | Change |
|---|---|---|
| Docs | `docs/cli/vizarchitect.1.md` [NEW] | The man page in pandoc's Markdown, with a title block |
| Build | `VizArchitect.App.Cli.csproj` [CHANGED] | A build target runs `pandoc -s -t man` to write `vizarchitect.1` beside the app, and copies the rest of `docs/cli/**` |

**API contract:** none.

- ✅ Easy to edit and read in the repo, like every other doc.
- ⚠️ Every machine that builds the app needs pandoc; the build fails (or skips the page) without it.
- ⚠️ The page agents read (`vizarchitect man`) is the converted roff, not the file in the repo.
- ⚠️ A new outside build tool, which the service-architecture conventions ask about first.

```text
docs/cli/
  vizarchitect.1.md     <- edited by hand
bin/.../docs/
  vizarchitect.1        <- made by pandoc on build
```
