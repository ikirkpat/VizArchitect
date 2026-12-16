# Option: JavaScript engine inside .NET

## Changes

| Layer | File | Change |
|---|---|---|
| Adapter (.NET) | `TypeScriptCodeAdapter` | [NEW] starts a V8 engine (ClearScript), loads the TypeScript compiler and the reader script into it |
| Adapter (.NET) | `FileHost` | [NEW] gives the engine file reads, since V8 has no file system of its own |
| Packages | `Directory.Packages.props` | [CHANGED] adds `Microsoft.ClearScript.V8` and its native packages per platform |

## Trade-offs

- ✅ Could later run without Node.js on the machine.
- ⚠️ The request needs Node.js anyway (OQ7), so this buys nothing today.
- ⚠️ Native V8 binaries per platform make the app larger and the single-file publish harder.
- ⚠️ The compiler expects Node's file system; we'd write and keep a stand-in.
- ⚠️ A crash in the engine is a crash in the app.

## Read flow

```mermaid
flowchart LR
  Run[GenerationRun] --> A[TypeScriptCodeAdapter]
  A --> V8[V8 engine in process] --> TSC[TypeScript compiler]
  TSC -->|file reads via FileHost| Disk[(project files)]
  A -->|CodeReadResult| Run
```
