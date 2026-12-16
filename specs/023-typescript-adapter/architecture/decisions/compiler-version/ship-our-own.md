# Option: Ship our own

## Changes

| Layer | File | Change |
|---|---|---|
| Adapter (Node) | `reader/package.json` | [NEW] pins `typescript` to the latest 6.x (exact version, no range) |
| Adapter (Node) | `reader/src/` | [NEW] loads the project with `ignoreDeprecations` set and diagnostics ignored |
| Adapter (Node) | `reader/dist/reader.js` | [NEW] the reader with the compiler bundled in, shipped beside the app |

## Trade-offs

- ✅ Same compiler on every machine; tests cover exactly what ships.
- ✅ Works on projects with no `typescript` package of their own.
- ⚠️ The app grows by the compiler's size (about 9 MB).
- ⚠️ A project on newer syntax than our copy may read with gaps until we update it.

## Read flow

```mermaid
flowchart LR
  N[NodeReader] --> R[reader.js with bundled compiler] --> P[(project + node_modules)]
```
