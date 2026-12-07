# Flow: reload when another app changes the open plan's file (request 4.6)

```mermaid
flowchart TB
  Other([Other app writes the .vap]) --> Fs[(plan file outside the folder)]
  subgraph Storage
    Fs --> Watcher[FileSystemFolderWatcher.WatchFile: that file only, 300 ms quiet]
  end
  subgraph Editing
    Watcher --> Touched[OpenSystem.OnFolderTouched, on the owner thread]
    Touched --> Can{CanReload: no unsaved work, not generating}
    Can -->|no| Keep[keep as is]
    Can -->|yes| Stamp{StampOf folder + open plan file changed?}
    Stamp -->|yes| Reload[LoadSteady + attach recents, keep the open plan]
    Reload --> Events[raise Changed, then FolderChanged]
  end
  Events --> Desktop([Desktop: map reloads, "reloaded" toast])
```

- Only the open plan's file is watched, besides the system folder. Opening another plan moves the
  file watch. A deleted or moved file closes the plan on reload, as a deleted folder plan does
  today.
