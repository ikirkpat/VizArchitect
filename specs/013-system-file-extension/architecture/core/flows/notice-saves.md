# Core flow: notice another app's saves (request 8, unchanged)

```mermaid
flowchart LR
  subgraph Storage
    W[FileSystemFolderWatcher: every file in the folder]
    T[store.StampOf folder: every file but the lock and *.saving]
  end
  subgraph Editing
    R[OpenSystem.ReloadIfFolderChanged]
    L[LoadSteady folder]
  end
  subgraph Disk[System folder]
    V[(old.vas deleted, new.vas written)]
  end
  V --> W --> R --> T
  R -- stamp moved --> L
```

- No change: the watcher and stamps already see every file, so a renamed `.vas` file moves the
  stamp like any other save.
