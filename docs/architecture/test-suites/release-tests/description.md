# Description

What the release tests exist to prove, how much of the system one test
covers, and when to add new ones.

## Purpose

A release test exists to prove that an app, built the way it ships, still has everything it
needs on disk to do its main job:

1. **The publish keeps every file the app loads at run time.**
   `builders/assets/build-linux-x64-binaries.sh` publishes each app self-contained as a single file,
   which packs managed assemblies into the executable. Anything the app starts or loads from disk,
   such as Roslyn's build host in `BuildHost-netcore/`, has to stay a real file beside it
   (`src/Apps/Directory.Build.targets`). Running from source can't catch a publish that leaves such
   a file out, because `dotnet run` never bundles anything.
2. **The published command-line app reads a C# project.** `PublishedCli_ReadsASampleProject`
   creates a system with the published CLI, adds a build unit for its sample project, and checks
   `code generate` reads it with no `codeProblem`.

The suite comes from bug 003 (`specs/bugs/003-released-app-cannot-read-code/`): published builds
could never read code, and nothing ran a published build to notice.

These tests are not for checking what the adapter reads from code, which belongs in
[Integration Tests](../integration-tests/README.md), or how a command answers, which belongs in
[Unit Tests](../unit-tests/README.md).

## Granularity

One test covers one published app, end to end: `builders/assets/build-linux-x64-binaries.sh`
publishes it, and the test drives the published executable as a separate process, the way a user
would. Everything is real: the publish, the app, Core, the C# adapter, Roslyn's build host and the
installed .NET SDK. Nothing is faked. One test per app is normal; today only the command-line app
has one.

## When to use

Add a release test only when there's a change to dependencies that aren't packaged normally with
`dotnet build`.
