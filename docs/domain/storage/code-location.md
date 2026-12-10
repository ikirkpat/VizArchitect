# Code Location

A code location is where a system's code lives: the folder of the repository the system describes.
It's what VizArchitect reads when it reads the code, and the system folder only points to it,
never holds it. The user sets it on the open system whenever they like, by picking the folder, and
chooses each time where it's kept: **on this machine only**, as a full path, or **shared with the
system**, as a path relative to the system folder so everyone who opens the folder gets it. A
system can have one of each, and the user picks which one is used.

**Also known as:** "the repository" in the request, which is the user's word for the code the code
location points to.

**Rules:**
- A code location is optional. A system can be created, opened and viewed without one; when
  someone opens a system on another machine, this machine's own code location is unset until they
  set it.
- A system uses only one code location at a time in v1: its code is in one place.
- A code location kept on this machine only is a full path, is never saved in the system folder,
  and is remembered right away, for both apps on this machine. It never counts as unsaved work.
- A shared code location is kept in the system folder only as a path relative to it, so it holds
  nothing specific to one machine. It's part of the system, so it's unsaved work until the next
  File → Save. It works for others as long as the code sits in the same place relative to the
  system folder.
- A system that has never been saved has no folder yet, so its code location can't be shared until
  the first save. A code location kept on this machine for a never-saved system stays with the
  open system and is remembered on the machine at the first save; if the new system is
  discarded, so is its code location.
- Setting a code location makes it the one used. When a system has both kinds, the user can switch
  which is used, and that pick is remembered on this machine, for both apps.
- In the command-line app, setting the shared code location saves it straight away.
- With nothing picked, whichever one exists is used; if both exist, this machine's own is used.
- A build unit's code path must be inside the code location, and is kept relative to it, so it
  works on every machine whose code location points at the same code. A code path can't be set
  until the system has a code location.

**Watch out:** the product discovery notes say the code location is a setting on each machine only
and that nothing machine-specific is saved in the system folder (Q24). The later request 001 adds
the shared code location, kept in the folder as a relative path; that's allowed because a relative
path isn't specific to one machine. A code location (the code) is also different from the
[System Folder](system-folder.md) (the system's own files), even when the system folder sits
inside the repository.

**In code:**

- **Domain** — no class of its own. The shared one is `SoftwareSystem.SharedCodeLocation`
  (`src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`), changed by
  `SetSharedCodeLocationChange`
  (`src/Core/VizArchitect.Core/Editing/Changes/SetSharedCodeLocationChange.cs`). `OpenSystem`
  (`src/Core/VizArchitect.Core/Editing/OpenSystem.cs`) sets either kind and works out which one is
  used (`OpenSystem.CodeLocation`). This machine's own is `MachineCodeLocation`
  (`src/Core/VizArchitect.Core/Settings/MachineCodeLocation.cs`), and the two kinds are named by
  `CodeLocationSource` (`src/Core/VizArchitect.Core/Settings/CodeLocationSource.cs`).
- **Data** — the shared one is the `codeLocation` field of the system folder's system file, `<system-id>.vas`
  (`SystemFileDocument`, `src/Core/VizArchitect.Core/Storage/SystemFileDocument.cs`). This
  machine's own, and the pick, are kept in `code-locations.json` in the user's app-data folder,
  keyed by each system folder's full path, by `JsonCodeLocationSettings`
  (`src/Core/VizArchitect.Core/Settings/JsonCodeLocationSettings.cs`, behind
  `ICodeLocationSettings`).
- **UI** — the "System Code Location" dialog (opened from Edit → Edit System Code Location, or
  Ctrl/Cmd+L), with "Keep on this machine only" and "Share with the system" choices and a switch
  between the two
  (`CodeLocationDialogViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/CodeLocationDialogViewModel.cs`); the status
  bar's "Code: …" / "No code location set" text (`SystemMapViewModel`,
  `src/Apps/VizArchitect.App.Desktop/ViewModels/SystemMapViewModel.cs`). The settings file's place
  is set in `App` (`src/Apps/VizArchitect.App.Desktop/App.axaml.cs`).

**Related:**

- **belongs to** [System](../map/system.md) — at most one of each kind per system, and one used at
  a time
- **is pointed to by** [System Folder](system-folder.md) — a shared code location is kept in the
  folder as a path relative to it
- **contains the code of** [Build Unit](../map/build-unit.md) — each build unit's code path is
  inside it
- **names the author of** [Note](../planning/feedback/note.md) — its repository's git email is the
  first choice for who wrote a note

**Sources:** [Request 001](../../../specs/001-initialize-system-components/request.md),
[Request 003](../../../specs/003-component-build-units/request.md),
[Product discovery](../../product/discovery/general.md), `src/Core/VizArchitect.Core/Settings/`,
`src/Core/VizArchitect.Core/Editing/OpenSystem.cs`,
`src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs`, `src/Core/VizArchitect.Core/Storage/`,
`src/Apps/VizArchitect.App.Desktop/ViewModels/`, `src/Apps/VizArchitect.App.Desktop/Views/`,
`src/Apps/VizArchitect.App.Desktop/App.axaml.cs`
