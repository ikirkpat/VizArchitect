# Option: publish as folders

## Changes

| Layer | File | Change |
|---|---|---|
| Build | `build.sh` | Drops `-p:PublishSingleFile=true` from both `dotnet publish` lines |
| Build | `builders/linux-x64.sh` | No change: it copies the whole publish folder and points the `/usr/bin` links at the same executables |
| Apps | both `.csproj` files | No change |

No API contract change.

## Trade-offs

- ✅ Simplest: no MSBuild code at all, and nothing can be bundled by surprise later.
- ✅ Proven while designing: a folder publish keeps the full build host on disk.
- ⚠️ The release folder grows from 16 top-level entries to about 246 files per app. Users of the
  `.deb` never look there, but a zip release would look busy.
- ⚠️ Gives up the single-file layout you chose for `build.sh`.

## Shape

```text
bld/linux-x64/cli/
  vizarchitect                 (small launcher)
  *.dll                        (~240 files, every managed assembly)
  BuildHost-netcore/           (full build host)
  BuildHost-net472/
  docs/
```
