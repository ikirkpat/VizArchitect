# Flow: Save and share notes (Core)

Request action **Save and share notes** (2). Four paths touch the plan file's threads.

## A plan save keeps the threads on disk (D2)

```mermaid
flowchart TB
  A["OpenSystem.Save (holds the edit lock)"] --> B["JsonSystemFolderStore.WritePlan"]
  B --> C["PlanFileRetry.Update(file)"]
  C --> D["read file + stamp; keep its threads"]
  D --> E["document = plan from memory + threads from disk"]
  E --> F{"stamp unchanged?"}
  F -->|yes| G["SafeFileWriter.Write"] --> H[(plan .vap)]
  F -->|no, < 5 tries| D
  F -->|no, 5 tries| X["IOException: being written by another app"]
  A --> I{"plan's first save?"}
  I -->|yes| J["PlanNotes.Flush(file): write held threads"]
  A --> K{"plan's file moved? (Save As, ID rename)"}
  K -->|yes| L["PlanNotes.CarryOver(old, new)"]
```

## The other app's notes arrive (desktop)

```mermaid
flowchart TB
  A["IFolderWatcher: plan file touched"] --> B["OpenSystem.OnFolderTouched"]
  B --> C["PlanNotes.Reread: IPlanNoteStore.ThreadsIn"]
  C -->|threads differ| D["new snapshot threads; NotesChanged"]
  B --> E{"stamp moved only for the open plan file, and its plan part (details, entries) is the same?"}
  E -->|yes| F["LoadedStamp = new stamp; no reload"]
  E -->|no| G["existing path: reload if no unsaved work, FolderChanged"]
```

## Own note write keeps the stamp current

```mermaid
flowchart LR
  A["PlanNotes write done"] --> B{"LoadedStamp was current before?"}
  B -->|yes| C["LoadedStamp = new stamp"]
  B -->|no| D[leave it; the watcher path decides]
```
