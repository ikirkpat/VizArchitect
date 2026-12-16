# Option: Adapter, mirror folders as namespaces

## Changes

| Layer | File | Change |
|---|---|---|
| TS adapter | `reader/src/symbolReader.ts` | also writes a namespace-kind node labeled «folder» per folder and «file» per file, and points each module's namespace parent at the copy of its file |

## Trade-offs

- ✅ No Core or port change.
- ⚠️ Every folder and file is in the result twice, with a kind that isn't what it is.
- ⚠️ The plan palette and `code add` would offer «folder» and «file» under namespace kinds; plans
  made in one grouping wouldn't match the other.
- ⚠️ Breaks the CodePort rule that a node's kind decides its place in each grouping.

## Shape

```text
folder:src/components         (Folder, «folder»)
ns:src/components             (Namespace, «folder»)   duplicate
  file:src/components/List.tsx  /  ns:src/components/List.tsx
    module List                 namespace parent → ns:..., folder parent → file:...
```
