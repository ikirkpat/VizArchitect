# Option: Code-behind

## Changes

| Layer | Files | Change |
|---|---|---|
| App | `Views/*.axaml` and `*.axaml.cs` | [NEW] each window handles its own clicks and calls Core |
| App | `Map/MapCanvas.cs` | [NEW] |

## API contract change

None.

## Trade-offs

- ✅ Fewest files; nothing extra to learn.
- ⚠️ Screen logic (title mark, Save greyed out, the save/discard/cancel guard) can only be tested
  through real windows.
- ⚠️ Windows grow large as features are added (`docs/conventions/code-style.md`: S.O.L.I.D.).

## Example

```csharp
private async void OnSaveClicked(object sender, RoutedEventArgs e)
{
  // asks for a folder on first save, then calls OpenSystem.Save
}
```

Flows match the main artifacts, with the view-model steps inside each window.
