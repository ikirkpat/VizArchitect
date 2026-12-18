# VizArchitect.Core (+ Core.Api, Domain.Common): class diagram

```mermaid
classDiagram
  direction LR

  namespace DomainCommon {
    class CodeArtifactsStorage {
      <<enum>>
      [NEW]
      Machine
      SystemFiles
    }
    class CodeArtifactsCarryOver {
      <<enum>>
      [NEW]
      Move
      Delete
      Leave
    }
  }

  namespace CoreApi {
    class IOpenSystem {
      <<interface>>
      SetCodeArtifactsPlace(storage, machineFolder) [NEW]
      CodeArtifactsFolderHolds(folder) CodeArtifactsFolderCheckDto [NEW]
      PendingCodeArtifactsMove CodeArtifactsMoveDto? [NEW]
      Save(folderPath, carryOver) [CHANGED]
      DeleteMachineCodeArtifacts() [NEW]
    }
    class IMachineSettings {
      <<interface>>
      CodeArtifactsFolders() CodeArtifactsFolderDto[] [NEW]
      DeleteCodeArtifacts(systemFile) [NEW]
    }
    class SystemDto {
      CodeArtifacts [NEW]
      CodeArtifactsFolder [NEW]
      HasNoCodeArtifacts [NEW]
    }
    class CodeArtifactsFolderCheckDto {
      [NEW] HasData
      SavedForSystem
    }
    class CodeArtifactsMoveDto {
      [NEW] From
      To
      FromHasData
    }
    class CodeArtifactsFolderDto {
      [NEW] SystemFile
      Folder
      SizeBytes
      SystemFileFound
    }
  }

  class OpenSystemApi
  class MachineSettingsApi
  class SystemMapper {
    ToDto [CHANGED]
  }

  class OpenSystem {
    Places SystemPlaces [NEW]
    Save(folderPath, carryOver) [CHANGED]
    DeleteMachineCodeArtifacts() [NEW]
    UpdateWatches() [CHANGED: both folders]
  }
  class SystemSessions {
    Open(systemFile) [CHANGED]
    CreateNew() [CHANGED: This machine only]
  }
  class CodeArtifactsPlaces {
    [NEW]
    PlacesFor(folder, systemFile, storage, systemId) SystemPlaces
    ProposedFolderFor(systemId)
    Remember(systemFile, folder)
    FollowRename(oldFile, newFile)
  }
  class SoftwareSystem {
    CodeArtifactsStorage [NEW]
    SetCodeArtifactsStorage(storage) [NEW]
  }
  class SetCodeArtifactsPlaceChange {
    [NEW]
    Storage
    MachineFolder
  }
  class GenerateCodeChange {
    [CHANGED: writes TheLastRefresh]
  }
  class ISystemChange {
    <<interface>>
  }

  class ISystemFolderStore {
    <<interface>>
    Load(SystemPlaces) [CHANGED]
    Save(system, SystemPlaces, write, delete) [CHANGED]
    StampOf(SystemPlaces, planFiles) [CHANGED]
    CodeArtifactsStorageIn(folder) [NEW]
    HasCodeArtifacts(folder) [NEW]
    CodeArtifactsSize(folder) [NEW]
    MoveCodeArtifacts(from, to) [NEW]
    DeleteCodeArtifacts(folder) [NEW]
  }
  class SystemPlaces {
    <<record>>
    [NEW]
    SystemFolder
    ArtifactsFolder
    IsShared
  }
  class ItemRef {
    TheLastRefresh [NEW]
  }
  class SystemFileDocument {
    CodeArtifacts [NEW]
    FormatVersion 11 [CHANGED]
  }
  class CodeArtifactsFileDocument {
    [NEW] FormatVersion
    SystemId
    LastRefreshedAt
  }
  class ICodeArtifactsFolders {
    <<interface>>
    [NEW]
    Get(systemFile)
    All()
    Set(systemFile, folder)
    Rename(oldFile, newFile)
    Remove(systemFile)
  }
  class IEditLockStore {
    <<interface>>
  }
  class IFolderWatcher {
    <<interface>>
  }
  class VizArchitectCoreOptions {
    CodeArtifactsRoot [NEW]
    CodeArtifactsFoldersFilePathInUse() [NEW]
  }

  OpenSystemApi ..|> IOpenSystem
  MachineSettingsApi ..|> IMachineSettings
  OpenSystemApi --> OpenSystem
  OpenSystemApi --> SystemMapper
  SystemMapper ..> SystemDto
  MachineSettingsApi --> ICodeArtifactsFolders
  MachineSettingsApi --> ISystemFolderStore
  MachineSettingsApi --> IEditLockStore
  SystemSessions --> CodeArtifactsPlaces
  SystemSessions --> ISystemFolderStore
  OpenSystem --> CodeArtifactsPlaces
  OpenSystem --> ISystemFolderStore
  OpenSystem --> IFolderWatcher
  OpenSystem --> SoftwareSystem
  OpenSystem ..> SetCodeArtifactsPlaceChange
  SetCodeArtifactsPlaceChange ..|> ISystemChange
  GenerateCodeChange ..|> ISystemChange
  SetCodeArtifactsPlaceChange --> SoftwareSystem
  CodeArtifactsPlaces --> ICodeArtifactsFolders
  CodeArtifactsPlaces ..> SystemPlaces
  ISystemFolderStore ..> SystemPlaces
  ISystemFolderStore ..> ItemRef
  ISystemFolderStore ..> SystemFileDocument
  ISystemFolderStore ..> CodeArtifactsFileDocument
  SoftwareSystem --> CodeArtifactsStorage
  VizArchitectCoreOptions ..> ICodeArtifactsFolders
```

**Domain concepts on this diagram:** System and Actual State (`SoftwareSystem`), Code Artifacts
Storage (`CodeArtifactsStorage`), Code Artifacts Folder (`ICodeArtifactsFolders`,
`SystemPlaces.ArtifactsFolder`), System Folder (`ISystemFolderStore`, `SystemPlaces.SystemFolder`),
System File (`SystemFileDocument`), External Package and Package Group (their `ItemRef` kinds,
routed to the artifacts folder), Edit Lock (`IEditLockStore`).

**Routing (`JsonSystemFolderStore.FilePathOf`):** code (`code/`), flows (`flows/`), external
packages, package groups and `TheLastRefresh` go to `ArtifactsFolder`; everything else to
`SystemFolder`. For This system's files, `TheLastRefresh` is written into the system file.

No ER diagram: nothing here touches a database.
