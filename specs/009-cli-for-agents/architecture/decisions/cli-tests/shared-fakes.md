# Option: CLI tests with shared fakes

| Layer | File | Change |
|---|---|---|
| Tests | `tests/Apps/VizArchitect.App.Fakes/` [NEW] | `FakeSystemSessions`, `FakeOpenSystem` moved out of the desktop's tests |
| Tests | `tests/Apps/VizArchitect.App.Cli.Tests/` [NEW] | Unit tests of the commands against the fakes |

Trade-offs:
- ✅ Fast unit tests, same style as the desktop's.
- ⚠️ Two new projects, and the fakes move.
- ⚠️ The fakes skip Core's rules, so they don't prove a command leaves a real folder right.

```text
tests/Apps/VizArchitect.App.Fakes/        (moved fakes)
tests/Apps/VizArchitect.App.Cli.Tests/    (unit tests)
```
