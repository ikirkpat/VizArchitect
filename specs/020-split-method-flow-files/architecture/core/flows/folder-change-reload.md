# Flow: Notice another app's save

Request action 3.5. Unchanged: the watcher already watches subfolders and waits for a quiet time,
and `StampOf` already lists every file below the folder, so flow files count like any other.

```mermaid
flowchart TB
  subgraph Disk[System folder]
    D[(flows/c.b/*.json written by the other app)]
  end
  subgraph Storage[Core Storage]
    W["FileSystemFolderWatcher (subfolders, quiet time)"]
    St["StampOf: every file, flows included"]
  end
  subgraph Editing[Core Editing]
    Re[OpenSystem: stamp moved and no unsaved work → LoadSteady]
  end
  subgraph Front[Desktop]
    V[Same place, reloaded system]
  end
  D --> W --> Re --> St --> Re --> V
```
