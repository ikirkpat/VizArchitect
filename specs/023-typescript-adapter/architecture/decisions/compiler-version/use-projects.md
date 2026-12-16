# Option: Use the project's

## Changes

| Layer | File | Change |
|---|---|---|
| Adapter (Node) | `reader/` | [NEW] at start, `require`s `typescript` from the project's folder |
| Adapter (.NET) | `TypeScriptCodeAdapter` | [NEW] adds a problem text: "the project has no `typescript` package" |

## Trade-offs

- ✅ Reads with exactly the compiler the project builds with.
- ✅ The app stays smaller.
- ⚠️ Each project can bring a different compiler version, so the reader must cope with API changes across versions.
- ⚠️ Projects without a `typescript` package can't be read.
- ⚠️ Tests can't cover every version that might turn up.

## Read flow

```mermaid
flowchart LR
  N[NodeReader] --> R[reader.js] --> TSC[(project's node_modules/typescript)]
```
