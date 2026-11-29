# Entity relationship diagram: the system folder's files

No database. The system folder's JSON files are the data store (D3). Fields are the file shape's
camelCase names.

```mermaid
erDiagram
  SYSTEM_JSON {
    int formatVersion "5 [CHANGED]"
    string id
    string codeGrouping "namespace | folder [NEW]"
    datetime lastRefreshedAt "set by Refresh all [CHANGED use]"
  }
  BUILD_UNIT_FILE {
    string id
    string componentId
    string codePath
    string languageAdapter "e.g. csharp [NEW]"
  }
  INTEGRATION_ENTRY {
    string sourcePoint
    string targetComponent "may be another component when fromCode [CHANGED]"
    string targetBuildUnit
    string targetPoint
    string pattern
    bool fromCode "[NEW]"
  }
  CODE_FILE {
    string componentId "[NEW] code/<component>.<id>.json"
    string buildUnitId
    datetime lastGeneratedAt
    string codeProblem "null when read fine"
  }
  CODE_NODE {
    string key "CodeKey"
    string kind "namespace | folder | file | type | member"
    string kindLabel "from the adapter"
    string name
    string namespaceParent
    string folderParent
  }
  CODE_LINK {
    string sourceKey
    string sourcePoint "reference | derived | type"
    string targetOwnerKind "buildUnit | package"
    string targetComponent
    string targetBuildUnit
    string targetPackage "name@version"
    string targetKey
    string targetPoint "target | base | interface"
    string pattern "calls | inherits | implements"
  }
  EXTERNAL_PACKAGE_FILE {
    string key "[NEW] external-packages/<name>@<version>.json"
    string name
    string version
    bool isPlatform
  }

  SYSTEM_JSON ||--o{ BUILD_UNIT_FILE : "via components"
  BUILD_UNIT_FILE ||--o{ INTEGRATION_ENTRY : integrations
  BUILD_UNIT_FILE ||--o| CODE_FILE : "generated contents [NEW]"
  CODE_FILE ||--|{ CODE_NODE : nodes
  CODE_FILE ||--o{ CODE_LINK : links
  EXTERNAL_PACKAGE_FILE ||--|{ CODE_NODE : "touched nodes"
  CODE_LINK }o--o| CODE_NODE : "target (may be missing: mismatch)"
```
