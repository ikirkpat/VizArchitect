# Flow: save and load groups

```mermaid
flowchart LR
  subgraph Editing
    S[OpenSystem.Save] --> F[merge FilesToWrite / FilesToDelete: ItemRef.ForPackageGroup]
  end
  subgraph Storage
    F --> J[JsonSystemFolderStore: PackageGroupFileDocument via SafeFileWriter, format 7]
    L[Load: read package-groups/*.json, name must match id] --> R[SoftwareSystem.Restore with groups: same rules]
  end
  J --> D[(package-groups/&lt;id&gt;.json: id, name, description, packages, home)]
  D --> L
```

Folders written with format 6 or older have no `package-groups/` and still open. A bad group file
becomes a `SystemFolderException` naming it.
