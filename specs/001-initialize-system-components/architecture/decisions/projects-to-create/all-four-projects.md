# Option: All four planned projects

## Changes

| Layer | Files | Change |
|---|---|---|
| Solution | `VizArchitect.sln` | [NEW] |
| Core | `src/Core/VizArchitect.Core/` | [NEW] same as the recommended option |
| Ports | `src/Core/VizArchitect.CodePort/` | [NEW] empty class library |
| Adapter | `src/Adapters/VizArchitect.CodePort.Net/` | [NEW] empty class library, references CodePort |
| App | `src/Apps/VizArchitect.App.Desktop/` | [NEW] same as the recommended option |

## API contract change

None.

## Trade-offs

- ✅ The full source layout exists from the start.
- ⚠️ Two empty projects with nothing to test or review.
- ⚠️ Goes beyond what this request needs (`docs/conventions/code-style.md`, Code Hygiene).

## Shape

```mermaid
flowchart LR
  App["VizArchitect.App.Desktop [NEW]"] --> Core["VizArchitect.Core [NEW]"]
  Core --> Port["VizArchitect.CodePort [NEW, empty]"]
  Net["VizArchitect.CodePort.Net [NEW, empty]"] --> Port
```

Class diagrams and flows are the same as the recommended option; the extra projects aren't used.
