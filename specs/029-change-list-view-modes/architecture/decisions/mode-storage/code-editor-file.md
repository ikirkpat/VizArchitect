# Option: Add to code-editor.json

## Changes

| Layer | File | Change |
|---|---|---|
| Core.Api | `IMachineSettings.cs`, `ChangeListViewMode.cs` [NEW] | Same as the other option. |
| Core (settings) | `Settings/ICodeEditorSettings.cs`, `Settings/JsonCodeEditorSettings.cs` | Document gets `ChangeListViewMode`; port gets get/set. |
| Core (adapter) | `ApiAdapters/MachineSettingsApi.cs` | Passes through. |

## Trade-offs

- ✅ No new file, port or wiring.
- ⚠️ A view choice sits in a file and port named for the code editor.
- ⚠️ Breaks from one port and file per kind of machine setting.

## Class diagram

```mermaid
classDiagram
  class IMachineSettings { [CHANGED] +ChangeListViewMode(); +SetChangeListViewMode() }
  class ICodeEditorSettings { [CHANGED] +ChangeListViewMode(); +SetChangeListViewMode() }
  MachineSettingsApi ..|> IMachineSettings
  MachineSettingsApi --> ICodeEditorSettings
```

## Flow: remember the mode

```mermaid
flowchart LR
  subgraph Desktop
    M[ChangeListModeMemory.Note]
  end
  subgraph Core
    A[IMachineSettings.SetChangeListViewMode] --> C[ICodeEditorSettings]
  end
  subgraph Disk
    F[(code-editor.json)]
  end
  M --> A
  C --> F
```
