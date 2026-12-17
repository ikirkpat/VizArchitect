# Option: New view settings file

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `IMachineSettings.cs` | + `ChangeListViewMode()`, `SetChangeListViewMode(mode)`. |
| Core.Api | `ChangeListViewMode.cs` [NEW] | Enum: Structured, Compact, Minimal. |
| Core (settings) | `Settings/IViewSettings.cs` [NEW], `Settings/JsonViewSettings.cs` [NEW] | Port and JSON file (`view-settings.json`), written through `SafeFileWriter`. |
| Core (adapter) | `ApiAdapters/MachineSettingsApi.cs` | Takes `IViewSettings` too. |
| Core (wiring) | `ApiAdapters/VizArchitectCoreOptions.cs`, `ServiceCollectionExtensions.cs` | `ViewSettingsFilePathInUse()`; register `IViewSettings`. |

## Trade-offs

- ✅ Follows the one-port-one-file pattern of every other machine setting.
- ✅ Clear name; room for later screen choices kept on the machine.
- ⚠️ One more file and port to wire and test.

## Class diagram

```mermaid
classDiagram
  class IMachineSettings { [CHANGED] +ChangeListViewMode(); +SetChangeListViewMode() }
  class MachineSettingsApi { [CHANGED] }
  class IViewSettings { [NEW] +ChangeListViewMode(); +SetChangeListViewMode() }
  MachineSettingsApi ..|> IMachineSettings
  MachineSettingsApi --> IViewSettings
  MachineSettingsApi --> ICodeEditorSettings
```

## Flow: remember the mode

```mermaid
flowchart LR
  subgraph Desktop
    M[ChangeListModeMemory.Note]
  end
  subgraph Core
    A[IMachineSettings.SetChangeListViewMode] --> V[IViewSettings]
  end
  subgraph Disk
    F[(view-settings.json)]
  end
  M --> A
  V --> F
```
