- **Verdict**: valid
- **Severity**: critical — every published (single-file) build of both apps fails at the app's main job, reading a build unit's code, for every user, whatever SDK they have. Not a regression: published builds have never been able to read code. The single-file publish has been in the build script since it was added (2026-12-04), and it went unnoticed because day-to-day use runs the app from source (`dotnet run`), which keeps the build host files; the reporter confirmed the published build had never been tested. Every release built with the script, the `.deb` included, is affected. No data is at risk: the read stops before anything is saved.

# Root Cause

## Found

Yes

## Summary

`build.sh` publishes both apps with `PublishSingleFile=true`. Single-file publishing packs every
managed `.dll` it publishes into the executable, and that includes the files of Roslyn's MSBuild
build host, which the `Microsoft.CodeAnalysis.Workspaces.MSBuild` package ships as content in a
`BuildHost-netcore/` folder. Only the build host's two `.json` files stay on disk. When a build
unit's code is read, `MSBuildWorkspace` looks for `BuildHost-netcore/Microsoft.CodeAnalysis.Workspaces.MSBuild.BuildHost.dll`
next to the app so it can start it as a separate `dotnet` process; the file isn't there, so it
throws a plain `System.Exception` ("The build host could not be found at …"). That exception type
isn't one `ProjectLoader` turns into a code problem, and the CLI's answer handling doesn't catch it
either, so it escapes as an unhandled exception: System.CommandLine prints it with its stack trace
and the command exits with code 1, instead of the build unit getting a `codeProblem`.

## Detailed Explanation

**Why the build host file is missing (proven):**

- The build host comes from the `Microsoft.CodeAnalysis.Workspaces.MSBuild` 5.0.0 package as NuGet
  content files (`contentFiles/any/any/BuildHost-netcore/…`, `buildAction="Content"`,
  `copyToOutput="true"` in its `.nuspec`). They flow into both apps through their project reference
  to `VizArchitect.CodePort.Net`.
- Publishing the CLI the same way as `build.sh`, but with `-p:PublishSingleFile=false`, puts the
  full build host on disk:
  `BuildHost-netcore/` holds `Microsoft.CodeAnalysis.Workspaces.MSBuild.BuildHost.dll`,
  `Microsoft.Build.Locator.dll`, `Newtonsoft.Json.dll`, `System.Collections.Immutable.dll`,
  `System.CommandLine.dll`, the `.deps.json`, the `.runtimeconfig.json`, and the resource folders.
- The single-file publish from `build.sh` (`bld/linux-x64/cli/` and `bld/linux-x64/desktop/`) leaves
  only `Microsoft.CodeAnalysis.Workspaces.MSBuild.BuildHost.deps.json` and `.runtimeconfig.json` in
  `BuildHost-netcore/`.
- The missing DLLs are inside the single-file executable: `strings bld/linux-x64/cli/vizarchitect`
  lists `BuildHost-netcore/Microsoft.CodeAnalysis.Workspaces.MSBuild.BuildHost.dll`,
  `BuildHost-netcore/Microsoft.Build.Locator.dll`, `BuildHost-netcore/Newtonsoft.Json.dll`,
  `BuildHost-netcore/System.Collections.Immutable.dll` and `BuildHost-netcore/System.CommandLine.dll`
  as bundle entries.
- The build host runs as its own `dotnet` process (its `.runtimeconfig.json` targets
  `Microsoft.NETCore.App` 8.0.0 with `rollForward: Major`), so it needs its DLL as a real file on
  disk. Being inside the app's bundle doesn't help it.

**That the missing file is the whole cause (proven):** copying the package's
`contentFiles/any/any/BuildHost-netcore/` files next to a copy of the single-file CLI made the
symptoms' steps succeed: `code generate` read the `Hello` project and `find Greeter` found the
class.

**Why it shows as a crash rather than a code problem (proven from code and output):**

- The stack trace runs `MSBuildWorkspace.OpenProjectAsync` → `ProjectLoader.Load` →
  `CSharpCodeAdapter.Read` → `GenerationRun.Read` → … → `SystemFolderRunner.Answer` →
  System.CommandLine's `InvocationPipeline.InvokeAsync`.
- `ProjectLoader.Load` only turns `InvalidOperationException`, `IOException` and
  `InvalidDataException` into a `LoadedProject.WithProblem`. Roslyn throws a plain
  `System.Exception`, so it escapes.
- `SystemFolderRunner.Answer` catches `FormatException`, `EditLockedException`,
  `DomainRuleException`, `SystemFolderException`, `IOException` and `UnauthorizedAccessException`
  only, so System.CommandLine gets it, prints "Unhandled exception: …" with the stack trace, and the
  command exits with code 1.

**Why running from source works:** `dotnet run` and normal builds don't bundle, so
`bin/Release/net10.0/linux-x64/BuildHost-netcore/` keeps all its files and the build host starts.

**The path in the message:** the build host is looked for next to the app's own files, which is why
the message names `/usr/lib/vizarchitect/cli/BuildHost-netcore/…` for the installed package and
`…/bld/linux-x64/cli/BuildHost-netcore/…` for the build folder, matching the symptoms.

**The desktop app:** its single-file publish has the same gap (`bld/linux-x64/desktop/BuildHost-netcore/`
holds only the two `.json` files), so it can't read code either. How it shows the failure wasn't
observed; it isn't in the symptoms, which only cover the command-line app.

## Suspected Code Paths

- `build.sh:32` and `build.sh:34` — publish the desktop app and the CLI with `-p:PublishSingleFile=true`, which bundles the build host's DLLs into the executable.
- `src/Adapters/VizArchitect.CodePort.Net/VizArchitect.CodePort.Net.csproj:4` — the `Microsoft.CodeAnalysis.Workspaces.MSBuild` package reference that brings in the `BuildHost-netcore/` content files both apps publish.
- `src/Adapters/VizArchitect.CodePort.Net/ProjectLoader.cs:31` — `MSBuildWorkspace.Create`; `OpenProjectAsync` on the next line is where Roslyn looks for the build host and throws.
- `src/Adapters/VizArchitect.CodePort.Net/ProjectLoader.cs:49` — the `catch` filter only covers `InvalidOperationException`, `IOException` and `InvalidDataException`, so Roslyn's plain `System.Exception` isn't turned into a code problem.
- `src/Adapters/VizArchitect.CodePort.Net/CSharpCodeAdapter.cs:39` — `Read` passes the load's problem on as a `CodeReadResult` problem; the exception skips it.
- `src/Core/VizArchitect.Core/Generating/GenerationRun.cs:65` — `Read(WorkItem)` turns a read problem into a failed outcome (a `codeProblem`), but never sees one here.
- `src/Apps/VizArchitect.App.Cli/Running/SystemFolderRunner.cs:215` — `Answer` catches only specific exception types, so the exception reaches System.CommandLine, which prints it as unhandled and exits with code 1.

## Root Cause Checklist

- [x] It's a cause, not a symptom: it explains *why* the bug happens, not just *what* happens
- [x] It's backed by evidence: a code path, log line, stack trace, screenshot, or failing test
- [x] It explains every symptom in `symptoms.md` (the Actual Behavior, and why it differs from the Expected Behavior)
- [x] It fits the Reproduction Steps in `symptoms.md`

## Investigation

### Attempt 1 — 2026-12-09

Started from the reporter's lead (DLLs packed into the executable) and checked it rather than
assuming it.

- Reproduced the symptoms twice, as `symptoms.md` describes: in a clean `ubuntu:24.04` container
  with the `.deb` and `dotnet-sdk-10.0` installed from apt, and on the reporter's machine running
  `bld/linux-x64/cli/vizarchitect` with SDKs 6.0, 8.0 and 10.0 installed. Both gave "The build host
  could not be found at …" with exit code 1.
- Compared the build host folder from `build.sh`'s single-file publish with a publish of the CLI
  using `-p:PublishSingleFile=false`: only the latter has the build host's DLLs.
- Found the missing DLLs listed as bundle entries inside the single-file executable.
- Confirmed the fix direction: with the package's build host files copied next to a copy of the
  single-file CLI, the symptoms' steps succeed.
- Traced why the failure is a crash: the exception type passes through `ProjectLoader`'s `catch`
  filter and the CLI's `Answer` handling.
- Ruled out the SDK: the failure happens with SDKs installed from apt and by hand, and before any
  SDK is used, since the build host is looked for first. A missing SDK gives a different error
  (`An error occurred trying to start process 'dotnet'`, seen in the container once the build host
  files were in place), which belongs to a separate bug.

No repro scripts or tests were added to the repo. The throwaway container script, test project and
publish output are in the session scratchpad only.
