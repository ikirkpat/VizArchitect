# System architecture: Keep code artifacts on this machine only

```mermaid
flowchart LR
  Architect([Architect]) --> Desktop
  Agent([Agent]) --> Cli
  subgraph Desktop[VizArchitect.App.Desktop CHANGED]
    EditSys["Edit System dialog CHANGED: Save code artifacts to... + folder"]
    SaveAsk["File → Save CHANGED: asks move / delete / leave"]
    Hint["Map hint NEW: no code artifacts on this machine"]
    Cleanup["Edit → Code Artifacts on This Machine… NEW"]
  end
  subgraph Cli[VizArchitect.App.Cli CHANGED]
    Show["system show CHANGED: codeArtifacts, codeArtifactsFolder"]
  end
  subgraph Api[VizArchitect.Core.Api CHANGED]
    IOS["IOpenSystem: SetCodeArtifactsPlace, CodeArtifactsFolderHolds, PendingCodeArtifactsMove, Save(carryOver), DeleteMachineCodeArtifacts"]
    IMS["IMachineSettings: CodeArtifactsFolders, DeleteCodeArtifacts"]
  end
  subgraph Core[VizArchitect.Core CHANGED]
    Places["CodeArtifactsPlaces NEW"]
    Store["ISystemFolderStore CHANGED: SystemPlaces, D1"]
    List["ICodeArtifactsFolders NEW"]
  end
  subgraph Disk[Data stores]
    SF[("System folder: .vas (+ codeArtifacts, v11 D4); artifacts only for This system's files")]
    AF[("Code artifacts folders NEW: LocalApplicationData/VizArchitect/code-artifacts/#lt;id#gt; D2; code-artifacts.json D3")]
    LF[("code-artifacts-folders.json NEW: system file path → folder")]
  end
  Desktop --> Api
  Cli --> Api
  Api -. implemented by .-> Core
  Places --> List --> LF
  Store --> SF
  Store --> AF
```

No new services, projects or modules. Two new local data stores: this machine's list of code
artifacts folders, and the folders themselves.

**Nuances**

- **Where code artifacts go is worked out once per load, save and stamp.** `CodeArtifactsPlaces`
  reads the system file's choice and this machine's list, and gives a `SystemPlaces` (system
  folder + code artifacts folder). For This system's files both are the system folder, so the store
  behaves exactly as today. A This machine only system with no entry gets a default folder,
  recorded in the list right away (bookkeeping, not unsaved work).
- **The choice is unsaved work; it always changes the actual state.** `SetCodeArtifactsPlace` is a
  normal `ISystemChange` (`SetCodeArtifactsPlaceChange`) that writes the system file. It never goes
  into an open plan, like the code location and generating. The new folder rides on the change and
  reaches this machine's list only at File → Save.
- **Move, delete or leave happens at save, on disk, before the pending files are written.**
  `Move` clears the new place's code artifacts and moves the old ones there; `Delete` clears the old
  place; `Leave` touches nothing. Then pending code artifacts are written to the new place, and the
  system is read again from disk so what's shown is what's in the new place (a folder of existing
  data, confirmed by the user, shows that data). The desktop asks only when the old place holds
  code artifacts; otherwise it passes `Leave`.
- **The list follows a renamed system file.** A save that renames the `.vas` file (new system ID)
  re-keys this machine's entry. Other machines find no entry and get a new default folder, which
  they can re-point in Edit System.
- **Both apps watch both folders.** Stamps and the folder watcher cover the code artifacts folder
  too, so the other app's saves still trigger a reload. The edit lock stays in the system folder
  and covers both.
- **The cleanup dialog** lists the whole machine list with each folder's size and whether its
  system file is still there. Deleting one takes that system's edit lock when its system file is
  there; the open system's goes through `IOpenSystem.DeleteMachineCodeArtifacts`, which reads the
  system again (and so picks a fresh default folder).
- **The command-line app only reads the choice.** `code generate` and `refresh-all` save wherever
  Core resolves; `system create` makes a This machine only system with a default folder.
- **Leftover code artifacts in the system folder** (from a "leave") are never read while the
  system is set to This machine only.

## Decisions

| ID | Question | Write-up | Status |
|---|---|---|---|
| D1 | How should the store read and write code artifacts kept outside the system folder? | [artifacts-store-split](decisions/artifacts-store-split/question.md) | Decided: A. Second folder on the store |
| D2 | Which per-user folder holds the default code artifacts folders? | [default-folder-root](decisions/default-folder-root/question.md) | Decided: A. `LocalApplicationData` |
| D3 | Where is the "last refreshed" time kept for a system set to This machine only? | [refresh-time-home](decisions/refresh-time-home/question.md) | Decided: A. File in the artifacts folder |
| D4 | Should every system saved by this version be closed to older versions of the app? | [format-version](decisions/format-version/question.md) | Decided: A. Always version 11 |

## Completion checks

- [x] C1 every action in the `mich-request` outcome has a flow chart, except the actions a
  deferred decision affects.
- [x] C2 every domain concept those actions touch is in a class diagram or ER diagram.
- [x] C3 every endpoint in a flow chart is in its service's API contract, and every endpoint in an
  API contract is in a flow chart.
- [x] C4 every `docs/architecture/` change the design implies is in the architecture doc changes.
- [x] C5 the design follows `docs/conventions/` and `docs/architecture/`, except where a decided
  decision chose otherwise.
- [x] C6 no decision is deferred.

**Fixed while checking:**

- C1: breakdown 2.5 (renamed system file) and 2.6 (moved system folder) had no flow; both are now
  in [vizarchitect-core/flows/resolve-places.md](vizarchitect-core/flows/resolve-places.md) and
  [vizarchitect-core/flows/save.md](vizarchitect-core/flows/save.md).
- C3: `IOpenSystem.DeleteMachineCodeArtifacts` was in the cleanup flow but not the contract; added.
- C4: the CLI's command reference and man page were missing from the doc changes; added.
- C5: the choice was first designed to go into an open plan through `ApplyEdit`; changed to always
  change the actual state, as the Core conventions require for the code location and generating.
