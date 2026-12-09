# Option: manual check

## Changes

| Layer | File | Change |
|---|---|---|
| Build | `builders/linux-x64.sh` | The header comment lists the steps to run by hand before releasing: install the package, read a sample project, check there's no problem |

No API contract change.

## Trade-offs

- ✅ No code.
- ⚠️ Relies on someone remembering; bug 003 is what happens when nobody does.
- ⚠️ Doesn't meet `code-style.md`'s "write tests for new functionality".

## Shape

```text
# Before releasing:
#   1. sudo apt install ./bld/vizarchitect-<version>-linux-x64.deb
#   2. read a sample project with vizarchitect code generate …
#   3. check the build unit has no codeProblem
```
