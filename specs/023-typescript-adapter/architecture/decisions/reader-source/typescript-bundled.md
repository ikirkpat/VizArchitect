# Option: TypeScript, bundled by MSBuild

## Changes

| Layer | File | Change |
|---|---|---|
| Adapter (Node) | `reader/src/*.ts`, `reader/package.json`, `reader/package-lock.json`, `reader/tsconfig.json` | [NEW] the reader's source, `typescript` and `esbuild` pinned |
| Adapter (.NET) | `VizArchitect.CodePort.TypeScript.csproj` | [NEW] a `BuildReader` target: `npm ci` when `node_modules` is stale, then `esbuild` to `reader/dist/reader.js`, copied to the output as `typescript-reader/reader.js` |
| Apps | `src/Apps/Directory.Build.targets` | [CHANGED] keeps `typescript-reader/` as real files in a single-file publish |
| Conventions | `docs/conventions/typescript-code-style.md` | [NEW] TypeScript rules on top of Code Style |
| Repo | `.gitignore` | [CHANGED] ignores `reader/node_modules/` and `reader/dist/` |

## Trade-offs

- ✅ Typed access to the compiler API; mistakes show at build time.
- ✅ One small `reader.js` ships, with the compiler bundled in.
- ⚠️ `dotnet build` of the solution needs Node.js and npm (and a network or npm cache the first time).
- ⚠️ A second build tool (esbuild) to keep up to date.

## Shape

```text
src/Adapters/VizArchitect.CodePort.TypeScript/
  *.cs
  reader/
    package.json, package-lock.json, tsconfig.json
    src/main.ts, ...
    dist/reader.js        (built, ignored by git)
bin/.../typescript-reader/reader.js   (copied on build and publish)
```
