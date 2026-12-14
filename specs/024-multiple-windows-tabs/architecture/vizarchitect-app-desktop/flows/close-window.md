# Flow: close a window (action 7)

```mermaid
flowchart TB
  subgraph Views
    X["window's X button / Ctrl+Shift+W / last tab closed / File → Exit"]
    CLOSING["MainWindow.OnClosing"]
  end
  subgraph VM["View models"]
    P{"ViewModel.IsPrimary?"}
    SEC["Session.CloseWindow(window):\nmap.Close(), remove from Windows,\nunregister from TabDragCoordinator"]
    ASK["Session.ConfirmExit():\nUnsavedWorkGuard Save / Discard / Cancel"]
    ALL["close every secondary window;\nopen system Close() (lets go of the edit lock)"]
  end
  subgraph Api["Core.Api"]
    SAVE["IOpenSystem.Save (if Save picked)"]
    CLOSE["IOpenSystem.Close"]
  end

  X --> CLOSING --> P
  P -- no --> SEC --> ONLY["only this window closes;\nsystem and app stay"]
  P -- yes --> ASK
  ASK -- Cancel --> STAY["args.Cancel; every window stays"]
  ASK -- Save --> SAVE --> ALL
  ASK -- Discard --> ALL
  ALL --> CLOSE --> EXIT["primary closes → app exits\n(ShutdownMode.OnMainWindowClose)"]
```

A secondary window's close never goes near `UnsavedWorkGuard`, so its X can't end the app.
