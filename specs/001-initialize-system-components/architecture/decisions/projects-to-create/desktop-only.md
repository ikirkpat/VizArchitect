# Option: Desktop app only

## Changes

| Layer | Files | Change |
|---|---|---|
| Solution | `VizArchitect.sln` | [NEW] |
| App | `src/Apps/VizArchitect.App.Desktop/` | [NEW] screens plus the system, components, saving and loading, in a `Domain/` folder |

## API contract change

None.

## Trade-offs

- ✅ One project; fastest to start.
- ⚠️ Goes against design note D4 (logic in Core, shared by every front end).
- ⚠️ The logic must be moved out later, when Core or an IDE front end arrives.
- ⚠️ Tests for the logic have to reference the Avalonia app.

## Shape

```text
src/Apps/VizArchitect.App.Desktop/
  Domain/      (SoftwareSystem, Component, OpenSystem, storage)
  ViewModels/
  Views/
```

Class diagrams and flows match the main artifacts, with the Core classes inside the app project.
