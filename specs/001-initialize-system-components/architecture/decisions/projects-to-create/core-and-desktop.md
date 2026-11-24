# Option: Core and the desktop app

## Changes

| Layer | Files | Change |
|---|---|---|
| Solution | `VizArchitect.sln` | [NEW] lists every project below |
| Core | `src/Core/VizArchitect.Core/` | [NEW] class library: system, components, the open system, saving and loading |
| App | `src/Apps/VizArchitect.App.Desktop/` | [NEW] Avalonia app: menus, dialogs, map, status bar. References Core |
| Tests | `tests/...` | [NEW] per D6 |

## API contract change

None. No endpoints.

## Trade-offs

- ✅ Only what this request needs.
- ✅ Logic is shared-ready for IDE front ends later (Q44).
- ✅ Core can be tested without starting the app.
- ⚠️ Two projects to set up instead of one.

## Shape

```mermaid
flowchart LR
  App["VizArchitect.App.Desktop [NEW]"] --> Core["VizArchitect.Core [NEW]"]
```

Every action's class diagram and flow chart is the one in the main artifacts: this option is the
basis they're drawn on.
