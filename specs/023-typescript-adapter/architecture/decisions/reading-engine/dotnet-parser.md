# Option: A .NET TypeScript parser

## Changes

| Layer | File | Change |
|---|---|---|
| Adapter (.NET) | `TypeScriptCodeAdapter` | [NEW] parses each file with a .NET TypeScript parser library |
| Adapter (.NET) | `NameResolver` | [NEW] our own guess at what each name points to, from imports |

## Trade-offs

- ✅ One language, no helper process.
- ⚠️ No type checker: `store.save()` can't be tied to the class `store` is, so many "calls"
  links and flow member uses would be missing or wrong.
- ⚠️ Can't tell which installed package version a type comes from.
- ⚠️ .NET TypeScript parsers lag behind the language (JSX, newer syntax).
- ⚠️ Doesn't meet request items 5.1, 5.4 and 6.6.

## Read flow

```mermaid
flowchart LR
  Run[GenerationRun] --> A[TypeScriptCodeAdapter] --> P[.NET parser] --> Disk[(files)]
  A --> NR[NameResolver]
  A -->|CodeReadResult| Run
```
