# Option: CommandLineParser

| Layer | File | Change |
|---|---|---|
| Repo | `Directory.Packages.props` [CHANGED] | `CommandLineParser` version |
| CLI `Commands/` | one options class per verb [NEW] | `[Verb("component-add")]` classes with `[Option]` properties |
| CLI | `CommandCatalog.cs` [NEW] | Reflects over the verb classes for `describe` |

Trade-offs:
- ✅ Attribute style: short to write per command.
- ⚠️ Verbs are one level only, so `component add` becomes `component-add`.
- ⚠️ A community project with no release for a few years.
- ⚠️ `describe` has to reflect over attributes.

```mermaid
flowchart LR
  A[args] --> P[Parser.ParseArguments<verbs>] --> H[Handler per verb] --> O[Answer]
```
