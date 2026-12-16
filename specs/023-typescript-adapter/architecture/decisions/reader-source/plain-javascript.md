# Option: Plain JavaScript, no build

## Changes

| Layer | File | Change |
|---|---|---|
| Adapter (Node) | `reader/*.js` | [NEW] the reader in CommonJS, with JSDoc type comments |
| Adapter (Node) | `reader/vendor/typescript.js` | [NEW] the compiler package's file, committed |
| Adapter (.NET) | `VizArchitect.CodePort.TypeScript.csproj` | [NEW] copies `reader/` to the output as `typescript-reader/` |
| Apps | `src/Apps/Directory.Build.targets` | [CHANGED] keeps `typescript-reader/` as real files in a single-file publish |
| Conventions | `docs/conventions/javascript-code-style.md` | [NEW] JavaScript rules on top of Code Style |

## Trade-offs

- ✅ `dotnet build` needs no Node.js or npm.
- ⚠️ No type checking of the reader's own code; compiler API mistakes show only when tests run.
- ⚠️ A 9 MB generated file in git; updating the compiler is a manual copy.

## Shape

```text
src/Adapters/VizArchitect.CodePort.TypeScript/
  *.cs
  reader/
    main.js, ...
    vendor/typescript.js
```
