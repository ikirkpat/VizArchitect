# Option: check by hand

## Changes

| Layer | File | Change |
|---|---|---|
| Tests | none | No automated test for the no-.NET case |
| Spec | `tasks.md` | A verification task: in a clean `ubuntu:24.04` container with no .NET, install the package, read a sample project, and check the build unit gets the "check the .NET SDK" problem |

No API contract change.

## Trade-offs

- ✅ Every integration test stays parallel; no exception to record.
- ⚠️ No guard against the crash coming back.
- ⚠️ Breaks `code-style.md`'s "write tests for new functionality".

## Shape

```text
docker run --rm -v "$PWD/bld:/bld:ro" ubuntu:24.04 bash
  apt install /bld/vizarchitect-…deb      # no SDK
  vizarchitect code generate build-unit:…  → codeProblem, exit 0
```
