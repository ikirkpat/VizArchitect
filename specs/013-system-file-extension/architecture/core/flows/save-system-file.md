# Core flow: save the system file (request 1.1, 1.2, 2, 3, 4)

```mermaid
flowchart LR
  subgraph Api
    A[IOpenSystem.Save folder?]
    E[IOpenSystem.EditSystemDetails id, name, description]
  end
  subgraph Editing
    C[EditSystemDetailsChange: writes TheSystem + owner files]
    N[CreateSystemChange: writes TheSystem]
    S[OpenSystem.Save: takes edit lock, gathers writes/deletes]
  end
  subgraph Storage
    W["JsonSystemFolderStore.Save: write item files (names unchanged)"]
    V["write TheSystem as system.Id + .vas  CHANGED"]
    X["ClearOtherSystemFiles: delete other *.vas at top  NEW"]
  end
  subgraph Disk[System folder]
    F[(id.vas: same SystemFileDocument, format 5)]
    O[(old .vas deleted)]
    I[(components/, build-units/, code/, ... unchanged)]
  end
  E --> C
  N --> S
  C --> S
  A --> S --> W
  W --> I
  W --> V --> F
  V --> X --> O
```

- First save (1.1, 1.2): the folder is empty, so `ClearOtherSystemFiles` finds nothing.
- ID change (3): `EditSystemDetailsChange` already writes `TheSystem`; the new name and the delete
  of the old file come from the store. In the desktop it happens at File → Save; in the command-line
  app straight away, since each change saves.
- Contents (2) and other files' names (4) don't change.
