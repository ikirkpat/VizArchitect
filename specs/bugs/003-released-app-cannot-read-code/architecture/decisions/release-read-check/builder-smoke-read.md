# Option: builder reads a sample

## Changes

| Layer | File | Change |
|---|---|---|
| Build | `builders/linux-x64.sh` | New step `check_published_cli_reads_code`, run right after `build_binaries`: restores `TestProjects/Calls`, makes a throwaway system in a temporary folder with the published CLI (`system create`, `code-location set --machine`, `component add`, `build-unit add … --adapter csharp`), runs `code generate`, and stops the build with the CLI's answer if the exit code isn't 0 or the build unit has a `codeProblem`. The temporary folder is removed either way |
| Tests | none | No change |

No API contract change.

## Trade-offs

- ✅ Checks the exact files that get packaged, every time a package is built.
- ✅ No new project; reuses an existing sample and the CLI's own commands.
- ✅ Would also catch a later Roslyn change to the build host folder name (D1's risk).
- ⚠️ Only the CLI is checked; the desktop app is trusted to share the publish settings.
- ⚠️ Needs the sample restored, so the first build needs a network or package cache (as the
  adapter tests already do).
- ⚠️ A `code-location set --machine` writes to this machine's settings for the throwaway system;
  it's keyed by the temporary folder, so it's harmless but leaves an entry behind.

## Shape

```mermaid
flowchart LR
  build["build_binaries"] --> check["check_published_cli_reads_code [NEW]"]
  check -- "read OK" --> stage["reset_staging_dir … dpkg-deb"]
  check -- "exit ≠ 0 or codeProblem" --> stop["stop: print the CLI's answer"]
```
