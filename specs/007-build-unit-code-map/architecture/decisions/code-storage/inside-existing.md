# Option: Inside today's files

## Changes

| Layer | Files | What changes |
|---|---|---|
| Storage | `BuildUnitFileDocument` | `+ Code: BuildUnitCodeFileDocument?` (last generated, problem, nodes, links). |
| Storage | `SystemFileDocument` | `+ ExternalPackages: ExternalPackageFileDocument[]`, `+ CodeGrouping`. |
| Storage | `JsonSystemFolderStore` | Reads and writes the new sections; `FormatVersion` 5. |
| Editing | `GenerateCodeChange` | Writes the generated build units' files and `system.json`. |

## API contract change

None.

## Trade-offs

- ✅ No new folders or file kinds; renames and removes already handle these files.
- ⚠️ A build unit's small hand-made file becomes mostly generated nodes, harder to read.
- ⚠️ Every refresh rewrites `system.json` (packages) and the build unit files, so refresh and hand
  edits collide in the same files and diffs.
- ⚠️ `system.json` grows with every package the system touches.

## Shape

```text
build-units/<component>.<id>.json
  { id, name, description, codePath, languageAdapter, integrations[],
    code: { lastGeneratedAt, codeProblem, nodes[], links[] } }
system.json
  { formatVersion: 5, …, codeGrouping, externalPackages: [ { name, version, isPlatform, nodes[] } ] }
```

```mermaid
erDiagram
  BUILD_UNIT_FILE ||--o{ CODE_NODE : "code.nodes"
  BUILD_UNIT_FILE ||--o{ CODE_LINK : "code.links"
  SYSTEM_FILE ||--o{ EXTERNAL_PACKAGE : externalPackages
  EXTERNAL_PACKAGE ||--|{ CODE_NODE : nodes
```
