# System architecture: released apps read code (bug 003)

```mermaid
flowchart LR
  subgraph Build["Build and release"]
    buildsh["build.sh (single-file publish)"]
    targets["src/Apps/Directory.Build.targets [NEW]<br/>KeepBuildHostOnDisk"]
    deb["builders/linux-x64.sh (.deb)"]
    release["VizArchitect.App.Cli.ReleaseTests [NEW]"]
  end
  subgraph Released["Released app folder"]
    cli["vizarchitect (CLI)"]
    desktop["VizArchitect.App.Desktop"]
    host["BuildHost-netcore/ [CHANGED: real files]"]
  end
  subgraph Shared["Shared libraries"]
    core["VizArchitect.Core"]
    adapter["VizArchitect.CodePort.Net<br/>ProjectLoader [CHANGED]"]
  end
  subgraph Machine["User's machine"]
    dotnet["dotnet + .NET SDK"]
  end

  buildsh --> targets
  targets -- "BuildHost-* left as files" --> host
  buildsh --> cli & desktop
  deb --> buildsh
  release -- "runs ./build.sh cli, then the published CLI" --> cli
  cli & desktop --> core --> adapter
  adapter -- "MSBuildWorkspace starts" --> host
  host -- "runs on" --> dotnet
```

Nuances:

- Nothing changes in how the apps, Core and the adapter talk to each other. The fix is what a
  publish puts on disk (D1), and how the adapter reports a failed load (D2).
- `src/Apps/Directory.Build.targets` is picked up by both app projects because MSBuild uses the
  nearest `Directory.Build.targets`. There's no root one today, so nothing else is shadowed.
- If `dotnet` can't be found, or loading fails for any other reason, `ProjectLoader` turns it into
  the build unit's problem (`CannotLoadFormat`), so both apps answer instead of crashing.
- The release test runs `./build.sh cli` itself, so it checks the same publish settings and output
  folder the `.deb` builder packages, not its own copy of the flags. It's Linux-only (`build.sh`
  publishes for `linux-x64`) and explicit, like the performance tests, because a publish takes
  about a minute.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How should released builds keep Roslyn's build host as real files on disk? | [keep-build-host-on-disk](decisions/keep-build-host-on-disk/question.md) | Decided: Shared apps publish target |
| D2 | Which load failures should become a build unit's problem instead of crashing? | [load-failure-net](decisions/load-failure-net/question.md) | Decided: Every load failure |
| D3 | How do we prove a released build can read code before it ships? | [release-read-check](decisions/release-read-check/question.md) | Decided: New release test project |
| D4 | How do we test that a machine with no .NET gets a build unit problem, not a crash? | [no-sdk-test](decisions/no-sdk-test/question.md) | Decided: Hide dotnet in its own collection |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:** C2: Build Unit, Language Adapter, Code Location, Component and System
weren't in a diagram; the adapter's class diagram now shows the read path down from the build unit
(Build Unit's code path inside the System's Code Location, read by its Language Adapter). C3: no
endpoints are added or changed (the apps have no HTTP API), so there's no API contract. C4: the
release test project and the integration suite's exception to its parallel rule were missing from
the doc changes; added. C5: D3's release test reads its own sample project instead of the adapter
tests' `TestProjects/Calls`, so one test project doesn't depend on another's files.
