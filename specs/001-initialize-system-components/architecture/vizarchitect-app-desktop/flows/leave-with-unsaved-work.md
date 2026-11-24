# Flow: Leave with unsaved work (request breakdown 6.2, 6.2.1)

Runs before closing the app, File → Open system, and File → New system.

```mermaid
flowchart TB
  T[close window / Open / New] --> G

  subgraph App["App: view models"]
    G{UnsavedWorkGuard.ConfirmLeave}
    A[IDialogService.AskUnsaved<br/>Save / Discard / Cancel]
    SV[MainWindowViewModel.Save<br/>see save-system flow]
  end

  subgraph Core
    H[OpenSystem.HasUnsavedChanges]
  end

  G --> H
  H -->|no system, or nothing pending| GO[go ahead]
  H -->|pending| A
  A -->|Discard| GO
  A -->|Cancel| STAY[stay as is]
  A -->|Save| SV
  SV -->|saved| GO
  SV -->|failed or backed out| STAY
```

Going ahead drops the `OpenSystem`, which frees all its memory. On close, Avalonia's window-closing
event is cancelled first, then the window is closed again if the guard says go ahead.
