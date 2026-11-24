# Option: MVVM with CommunityToolkit.Mvvm

## Changes

| Layer | Files | Change |
|---|---|---|
| App | `Views/*.axaml` | [NEW] windows and dialogs, layout only |
| App | `ViewModels/*ViewModel.cs` | [NEW] screen logic, `ObservableObject` and `RelayCommand` from the toolkit |
| App | `Map/MapCanvas.cs` | [NEW] our canvas control, bound to the map view model |
| App | `Dialogs/IDialogService.cs`, `AvaloniaDialogService.cs` | [NEW] |
| App | `App.axaml.cs` | [NEW] wires services together |

## API contract change

None.

## Trade-offs

- ✅ View models test with plain unit tests and a fake `IDialogService`.
- ✅ Small library, plain C#, widely used with Avalonia.
- ⚠️ Source generators write some code behind the scenes; developers need to know that.

## Example

```csharp
public partial class MainWindowViewModel : ObservableObject
{
  [RelayCommand(CanExecute = nameof(CanSave))]
  private async Task Save()
  {
    // asks for a folder on first save, then calls OpenSystem.Save
  }
}
```

Class diagrams and flows are the ones in the main artifacts.
