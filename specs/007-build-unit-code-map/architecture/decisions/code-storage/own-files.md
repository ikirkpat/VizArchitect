# Option: Own files

## Changes

| Layer | Files | What changes |
|---|---|---|
| Storage | `JsonSystemFolderStore` | New folders `code/` and `external-packages/` (constants `CodeFolderName`, `ExternalPackagesFolderName`); load and save them; `FormatVersion` 5. |
| Storage | `BuildUnitCodeFileDocument` [NEW], `CodeNodeFileDocument` [NEW], `CodeLinkFileDocument` [NEW], `ExternalPackageFileDocument` [NEW] | File shapes. |
| Storage | `ItemRef` | `+ ForBuildUnitCode(componentId, buildUnitId)`, `+ ForExternalPackage(key)`. |
| Editing | `GenerateCodeChange` | Writes the code files of the build units it generated, the package files it touched, and deletes package files no longer used. |
| Editing | `RemoveBuildUnitChange`, `EditBuildUnitChange`, `RemoveComponentChange`, `EditComponentChange` | Also delete or rename the code file, as they do the build unit file. |
| Editing | `OpenSystem.ExistsNow` | Knows the two new kinds of item file. |

## API contract change

None.

## Trade-offs

- ✅ A refresh and a hand edit never write the same file.
- ✅ Hand-made files stay short; generated files can be big without hurting them.
- ✅ Git diffs of a refresh are confined to `code/` and `external-packages/`.
- ⚠️ Two more folders and more file rules in the store (renames follow the build unit's).

## Shape

```text
<system folder>/
  system.json                      (+ codeGrouping)
  components/<component>.json
  build-units/<component>.<id>.json  (+ languageAdapter)
  code/<component>.<id>.json         NEW: lastGeneratedAt, codeProblem, nodes[], links[]
  external-packages/<key>.json       NEW: name, version, isPlatform, nodes[]
  external-systems/<id>.json
```

```mermaid
erDiagram
  BUILD_UNIT_FILE ||--o| CODE_FILE : "generated contents"
  CODE_FILE ||--|{ CODE_NODE : nodes
  CODE_FILE ||--o{ CODE_LINK : "links starting here"
  EXTERNAL_PACKAGE_FILE ||--|{ CODE_NODE : "touched nodes"
  CODE_LINK }o--|| CODE_NODE : "target (any build unit or package)"
```
