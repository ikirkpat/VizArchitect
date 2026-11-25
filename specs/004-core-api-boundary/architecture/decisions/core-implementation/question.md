# D2: How does Core implement the Core.Api interfaces?

## Decision (2026-11-25)

**Adapters in Core.** A new `Api/` folder in Core holds `SystemSessionsApi`, `OpenSystemApi`, `SystemMapper` and `AddVizArchitectCore`; `SystemSessions`, `OpenSystem` and their tests don't change.

## What this decision is solving

Core must implement `ISystemSessions` and `IOpenSystem` (D1) and register them in
`AddVizArchitectCore`. Core's own `SystemSessions` and `OpenSystem` already do the work, but they
speak Core's types: `OpenSystem.System` is a `SoftwareSystem`, `Apply` takes Core's change classes,
and `Changed` raises Core's `SystemChangedEventArgs`. Core's unit tests (56+ in `Editing/`) test
those classes directly.

| Current state | Where |
|---|---|
| `SystemSessions` returns Core's `OpenSystem` | `src/Core/VizArchitect.Core/Editing/SystemSessions.cs:36` |
| `OpenSystem.Changed` is `EventHandler<SystemChangedEventArgs>` carrying Core's `ISystemChange` | `src/Core/VizArchitect.Core/Editing/OpenSystem.cs:50` |
| Core's tests build `OpenSystem` and `SystemSessions` with fakes | `tests/Core/VizArchitect.Core.Tests/Editing/OpenSystemTests.cs:310` |

## What's fixed

- The Api shape is D1's chosen option.
- Core's domain (`Systems/`), its change classes and `Apply` stay as they are; rules are still checked
  in `SoftwareSystem`.
- Core's types stay public (request, OQ5); the boundary is kept by convention.
- `AddVizArchitectCore` registers the JSON store and settings, built from the options, and the
  `ISystemSessions` implementation, all as singletons.

## The question

> "Do Core's `SystemSessions` and `OpenSystem` implement the Api interfaces themselves, or do small
> adapter classes in Core wrap them and map to DTOs?"

## Why it matters

The module doc says front ends work through `SystemSessions` and `OpenSystem`, and that the domain
is never handed out raw. Making those classes implement the Api changes their public shape (and
names clash: both would have a `Changed` event of different types). Wrapping them adds classes but
leaves Core's tested core untouched.

## Options

| Option | File | Summary |
|---|---|---|
| Adapters in Core | [adapters.md](adapters.md) | New `Api/` folder in Core: `SystemSessionsApi : ISystemSessions` wraps `SystemSessions`; `OpenSystemApi : IOpenSystem` wraps one `OpenSystem`, builds change classes per method, maps `SoftwareSystem` to `SystemDto`, and turns Core's `Changed` into the Api's. `ServiceCollectionExtensions.AddVizArchitectCore` lives here too. |
| Implement directly | [implement-directly.md](implement-directly.md) | `SystemSessions` implements `ISystemSessions` and `OpenSystem` implements `IOpenSystem`: they gain the per-action methods and `Current`; Core's own `Changed` is renamed (or made explicit) so both events can coexist. |

## Recommendation

**Adapters in Core.** Core's editing classes and their tests stay exactly as they are; all mapping
to DTOs sits in one folder that's easy to review against the "convention only" boundary. Implementing
directly would be the better choice if keeping two classes per concept felt like too much ceremony
for a codebase this size.
