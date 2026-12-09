# D1: How should released builds keep Roslyn's build host as real files on disk?

## Decision (2026-12-09)

Shared apps publish target ([shared-apps-target.md](shared-apps-target.md)).

## What this decision is solving

`build.sh` publishes both apps as single files, which packs the build host's DLLs into the
executable. `MSBuildWorkspace` has to start the build host from disk as its own `dotnet` process, so
released builds can't read any code (bug 003, `root-cause.md`).

| Where | What it does today |
|---|---|
| `build.sh:32`, `build.sh:34` | `dotnet publish … -p:PublishSingleFile=true` for the desktop app and the CLI |
| `src/Adapters/VizArchitect.CodePort.Net/VizArchitect.CodePort.Net.csproj:4` | References `Microsoft.CodeAnalysis.Workspaces.MSBuild`, whose NuGet content files are the `BuildHost-netcore/` and `BuildHost-net472/` folders |
| `src/Apps/VizArchitect.App.Cli/VizArchitect.App.Cli.csproj`, `src/Apps/VizArchitect.App.Desktop/VizArchitect.App.Desktop.csproj` | No publish settings of their own; both get the build host through their project reference to the adapter |

Tried while designing (each change undone afterwards):

- Marking the content files `ExcludeFromSingleFile` **in the adapter project** doesn't work: a
  static `Content Update` can't test `NuGetPackageId` (MSB4191), and the same update inside a target
  in the adapter doesn't carry through the project reference to the app's publish.
- A target **in the app project**, run after `ComputeResolvedFilesToPublishList`, that marks every
  publish item whose path starts with `BuildHost-` as `ExcludeFromSingleFile` works: the build host
  stays on disk with all its DLLs, everything else is still bundled (16 top-level entries, as
  today), and the published CLI reads the bug's sample project.
- Publishing **without** `PublishSingleFile` also keeps the build host on disk (246 top-level
  entries).

## Fixed no matter which option

- Both apps get the fix; `build.sh` stays the one place that publishes them.
- Running from source (`dotnet run`) is unchanged.
- The adapter's code isn't involved; this is only about what a publish puts on disk.

## The question

> "Should the apps stay single files with the build host kept out of the bundle by a shared publish
> target, keep that target in each app's project, or stop publishing as single files?"

## Why it matters

Whatever is picked decides whether a future publish can quietly bundle the build host again. The
conventions don't cover publishing or MSBuild files; `docs/conventions/service-architecture.md`
only forbids adding projects without asking, and none of these options adds one. The
`docs/conventions/code-style.md` rule on DRY favors one copy of the target over two.

## Options

| Option | File | Summary |
|---|---|---|
| Shared apps publish target | [shared-apps-target.md](shared-apps-target.md) | One `src/Apps/Directory.Build.targets` holding the target; both apps pick it up |
| Target in each app | [target-per-app.md](target-per-app.md) | The same target written into both app projects |
| Publish as folders | [publish-as-folders.md](publish-as-folders.md) | Drop `PublishSingleFile` from `build.sh`; every DLL is a file |

## Recommendation

**Shared apps publish target.** It keeps the single-file layout you chose, is proven to work, and
keeps the rule in one place that both apps and any future app get automatically. Pick **publish as
folders** if the single-file layout doesn't matter to you: the release ships as a folder anyway
(`/usr/lib/vizarchitect/…`), and it removes this whole class of surprise with no MSBuild code.
