# VizArchitect.Core.Api: contract changes

No HTTP endpoints. Changes to the in-process contract front ends call.

```text
CodeArtifactsStorage (Domain.Common) [NEW]       enum: Machine | SystemFiles
CodeArtifactsCarryOver (Domain.Common) [NEW]     enum: Move | Delete | Leave

SystemDto [CHANGED]
  CodeArtifacts: CodeArtifactsStorage            [NEW]
  CodeArtifactsFolder: string?                   [NEW]  this machine's folder (proposed default before the first save); null for SystemFiles
  HasNoCodeArtifacts: bool                       [NEW]  no build unit has generated code here
  (rest unchanged)

IOpenSystem.SetCodeArtifactsPlace [NEW]
  in:  storage: CodeArtifactsStorage, machineFolder: string?   required, full path, when Machine
  out: void   (unsaved work; always the actual state, even with a plan open)
  errors: DomainRuleException (Machine without a full folder path), EditLockedException

IOpenSystem.CodeArtifactsFolderHolds [NEW]
  in:  folder: string
  out: CodeArtifactsFolderCheckDto(HasData: bool, SavedForSystem: ItemId?)
  errors: none (a folder that isn't there holds nothing)

IOpenSystem.PendingCodeArtifactsMove [NEW]      read
  out: CodeArtifactsMoveDto(From: string, To: string, FromHasData: bool)?   null when the place isn't changing

IOpenSystem.Save [CHANGED]
  in:  folderPath: string?, carryOver: CodeArtifactsCarryOver = Leave        [NEW]
  out: Task
  errors: InvalidOperationException, EditLockedException (unchanged)

IOpenSystem.DeleteMachineCodeArtifacts [NEW]
  in:  —
  out: Task   (deletes this machine's folder and list entry for the open system, then reads it again)
  errors: InvalidOperationException (not This machine only, or never saved), EditLockedException

IMachineSettings.CodeArtifactsFolders [NEW]
  in:  —
  out: Task<IReadOnlyList<CodeArtifactsFolderDto(SystemFile: string, Folder: string, SizeBytes: long, SystemFileFound: bool)>>

IMachineSettings.DeleteCodeArtifacts [NEW]
  in:  systemFile: string
  out: Task   (deletes the folder and the list entry)
  errors: EditLockedException (another app holds that system's edit lock), IOException
```

## Files on disk

```text
<system folder>/<id>.vas [CHANGED]
  formatVersion: 11                              [CHANGED, D4]
  codeArtifacts: "machine" | "systemFiles"       [NEW]  missing → systemFiles
  lastRefreshedAt                                 left out when machine

<LocalApplicationData>/VizArchitect/code-artifacts/<id>[-n]/ [NEW, D2]
  code-artifacts.json  { formatVersion, systemId, lastRefreshedAt? }   [NEW, D3]
  code/  flows/  external-packages/  package-groups/                  (today's shapes)

<ApplicationData>/VizArchitect/code-artifacts-folders.json [NEW]
  { "folders": { "<full system file path>": "<full folder path>" } }
```
