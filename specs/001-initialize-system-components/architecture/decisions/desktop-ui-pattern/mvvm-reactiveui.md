# Option: MVVM with ReactiveUI

## Changes

| Layer | Files | Change |
|---|---|---|
| App | `Views/*.axaml` | [NEW] windows and dialogs |
| App | `ViewModels/*ViewModel.cs` | [NEW] `ReactiveObject`, `ReactiveCommand`, observable streams |
| App | `Map/MapCanvas.cs`, `Dialogs/*`, `App.axaml.cs` | [NEW] as in the recommended option |

## API contract change

None.

## Trade-offs

- ✅ Strong for event-heavy screens; an Avalonia template option.
- ⚠️ Reactive streams are a lot to learn, and terse (`docs/conventions/code-style.md`: don't get
  fancy).
- ⚠️ Tests need its scheduler set-up.

## Example

```csharp
public class MainWindowViewModel : ReactiveObject
{
  public ReactiveCommand<Unit, Unit> Save { get; }
  // Save = ReactiveCommand.CreateFromTask(SaveAsync, canSave);
}
```

Class diagrams and flows match the main artifacts, with ReactiveUI base types.
