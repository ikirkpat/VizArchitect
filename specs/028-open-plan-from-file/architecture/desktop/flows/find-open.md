# Flow 1: Find Open… (request 1, 1.1–1.4)

```mermaid
flowchart LR
  A([Architect]) -- File → Open… --> M
  A -- Ctrl+O / Cmd+O, any map window --> K
  subgraph Views
    M[MainWindow OpenMenuItem CHANGED]
    K[MainWindow.SetShortcut CHANGED]
  end
  subgraph ViewModels
    C[AppSessionViewModel.OpenFileCommand CHANGED<br/>CanExecute: IsNotGenerating]
  end
  M --> C
  K --> C
  C --> F[Flow 2: pick the file]
```

Plan → Open Plan… (1.4) doesn't change.
