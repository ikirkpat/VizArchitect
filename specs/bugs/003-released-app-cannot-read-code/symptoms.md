- **Bug**: 003
- **Created**: 2026-12-09
- **Source**: reported directly

# Summary

A developer using the released command-line app on Linux (the one the vizarchitect package installs,
or the same release build run from its build folder) can't read a build unit's C# code: the read
stops with an error, even though a .NET SDK is installed. Running the app from source reads the
same code without trouble. Only one small C# project has been tried, and only with the
command-line app; other kinds of projects and the desktop app haven't been tried yet.

# Reproduction Steps

1. On a Linux x64 machine with the .NET 10 SDK installed, build the release package with
   `./builders/linux-x64.sh 1.0.0-alpha1` and install it
   (`sudo apt install ./bld/vizarchitect-1.0.0-alpha1-linux-x64.deb`). Running the release build
   straight from `bld/linux-x64/cli/vizarchitect` shows the same thing.
2. Make a small C# project in a code folder: a `Hello` project targeting .NET 8 holding one
   class, `Greeter`, and restore it (`dotnet restore`).
3. In an empty system folder, create a system, point it at the code folder, and add a build unit
   for the project:
   ```console
   vizarchitect system create . --id demo --name Demo
   vizarchitect code-location set <code folder> --machine
   vizarchitect component add app --name App
   vizarchitect build-unit add app hello --name Hello --code-path Hello/Hello.csproj --adapter csharp
   ```
4. Read the build unit's code: `vizarchitect code generate build-unit:app/hello --text`.

# Expected Behavior

The build unit's code is read: the answer lists the `hello` build unit with the time its code was
last read, and `vizarchitect find Greeter --text` then finds the `Greeter` class.

# Actual Behavior

The read stops, the app ends with exit code 1, and nothing is read. Instead of an answer, the app
prints this, followed by a long technical stack trace:

```text
Unhandled exception: System.Exception: The build host could not be found at '/usr/lib/vizarchitect/cli/BuildHost-netcore/Microsoft.CodeAnalysis.Workspaces.MSBuild.BuildHost.dll'
```

When the release build is run straight from its build folder, the message is the same except the
path, which points into that folder
(`.../bld/linux-x64/cli/BuildHost-netcore/Microsoft.CodeAnalysis.Workspaces.MSBuild.BuildHost.dll`).

Seen both in a clean Ubuntu 24.04 container with the .NET 10 SDK installed from apt, and on the
reporter's own machine with several .NET SDKs installed. The same steps, with the app run from
source (`dotnet run`), read the project and find `Greeter`.

# Reporter Notes

Unverified leads from the report:

- "the BuildHost-netcore DLLs get packed into the executable" by the single-file publish, so the
  build host isn't on disk where it's looked for.
- The reporter observed that the published `BuildHost-netcore` folder holds only two `.json` files,
  and that copying the package's `BuildHost-netcore` files next to a copy of the release build made
  the same steps succeed (the code was read and `Greeter` was found).
- A separate symptom (the app crashing with a stack trace, rather than reporting a problem with the
  build unit, when no .NET SDK is installed at all) is to be recorded as its own bug.

# Symptoms Checklist

- [x] Describes only what was observed — no root cause, code paths, or fix
- [x] Uses business and domain language — no classes, files, tables, endpoints, services, or other technical terms outside Reporter Notes
- [x] Reproduction steps are concrete and numbered, or unknowns are marked `[NEEDS CLARIFICATION: …]`
- [x] Expected and actual behavior are both stated, and clearly differ
- [x] Actual behavior quotes any error messages exactly as reported
