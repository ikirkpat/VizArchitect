# Flow: save and open regions (breakdown 14, 14.1)

```mermaid
flowchart LR
  Save([Save]) --> St
  Open([Open or reload]) --> Ld
  subgraph Storage
    St[JsonSystemFolderStore.Save] --> RF[RegionFiles: Region to RegionFileDocument]
    RF --> SW[SafeFileWriter]
    Ld[JsonSystemFolderStore.Load] --> RR[RegionFiles: read regions/]
    RR --> Chk{names something that must exist?}
  end
  SW --> SF[("System folder: regions/#lt;id#gt;.json")]
  SF --> Ld
  Chk -- "missing component, build unit, external system or region" --> X[SystemFolderException naming the file]
  Chk -- "missing code item, package or package group" --> Keep[Keep the placement, not shown here]
  Chk -- fine --> Ok[Region]
```

**`regions/<id>.json`** (indented, `null`s for missing optional values, as the other reviewed files):

```text
id, name, description?, shape, color, parent?, home
nodes:        [ { kind, componentId?, id?, package?, owner?, codeKey? } ]
arrangements: [ { level, x?, y?, rotation?, width?, height? } ]
integrations: [ { sourcePoint, targetRegion, targetPoint, pattern } ]
```

- Regions always go to `SystemPlaces.SystemFolder`, never the code artifacts folder, whatever the
  system's code artifacts setting is.
- Format version 12. Version 11 and older folders open with no regions. An older app refuses a
  version 12 folder rather than losing its regions.
- Nesting that goes in a circle, or a node placed twice (after a bad Git merge), is also a
  `SystemFolderException` naming the file.
