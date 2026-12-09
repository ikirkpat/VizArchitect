# Option: target in each app

## Changes

| Layer | File | Change |
|---|---|---|
| Apps | `src/Apps/VizArchitect.App.Cli/VizArchitect.App.Cli.csproj` | Adds the `KeepBuildHostOnDisk` target (same body as the shared option) |
| Apps | `src/Apps/VizArchitect.App.Desktop/VizArchitect.App.Desktop.csproj` | Adds the same target |
| Build | `build.sh` | No change |

No API contract change.

## Trade-offs

- ✅ Visible where people look: each app's project says it keeps the build host on disk.
- ✅ No new build file.
- ⚠️ Two copies of the same target, against DRY in `docs/conventions/code-style.md`; they can drift.
- ⚠️ An app added later has to remember to copy it.

## Shape

```text
src/Apps/
  VizArchitect.App.Cli/VizArchitect.App.Cli.csproj          [CHANGED] + KeepBuildHostOnDisk
  VizArchitect.App.Desktop/VizArchitect.App.Desktop.csproj  [CHANGED] + KeepBuildHostOnDisk
```
