# Option: No new project

| Layer | File | Change |
|---|---|---|
| Tests | `tests/Core/VizArchitect.Core.IntegrationTests/Cli/` [NEW] | CLI tests; the project references the CLI app |
| Docs | `integration-tests/description.md` [CHANGED] | When to use widened to the CLI |

Trade-offs:
- ✅ No new project.
- ⚠️ Core's test project depends on a front end, against the direction of the layers.
- ⚠️ Blurs what the integration suite is for.

```text
tests/Core/VizArchitect.Core.IntegrationTests/Cli/ComponentCommandsTests.cs
```
