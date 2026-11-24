# D1: Which projects should this request create?

## Decision (2026-11-24)

**Core and the desktop app.** Permission given to create `VizArchitect.Core`,
`VizArchitect.App.Desktop`, the solution file, and the test projects chosen in D6.

## What this decision is solving

This is the first request with code. Nothing in `src/` or `tests/` exists yet, so the request has to
create projects. The service architecture rules say a plan may only create projects with the user's
permission.

| Current state | Where |
|---|---|
| Creating projects needs the user's permission | `docs/conventions/service-architecture.md:6` |
| Four projects are planned, none exist | `docs/product/design-notes.md:12-27` |
| Product logic belongs in `VizArchitect.Core`, not the app | `docs/product/design-notes.md:165-202` |
| The desktop app is `VizArchitect.App.Desktop`, built with Avalonia | `docs/product/design-notes.md:123-133`, `:220-236` |
| Nothing in this request reads code, so no adapter is needed yet | `request.md` scope (build units are a separate request) |

## What's fixed

- Project names and folders follow the source layout in the design notes.
- A solution file at the repository root lists every project.
- Tests live under `tests/`, mirroring `src/`. The test projects themselves are decided in D6.

## The question

> "Which projects should this request create, and do we have permission to create them?"

## Why it matters

Projects are hard to undo once other code depends on them, which is why
`docs/conventions/service-architecture.md` needs permission. Creating empty projects early adds
code to keep up with no feature behind it (`docs/conventions/code-style.md`: keep a change scoped
to what was asked).

## Options

| Option | File | Summary |
|---|---|---|
| Core and the desktop app | [core-and-desktop.md](core-and-desktop.md) | Create `VizArchitect.Core` and `VizArchitect.App.Desktop`, plus the test projects from D6. |
| All four planned projects | [all-four-projects.md](all-four-projects.md) | Also create `VizArchitect.CodePort` and `VizArchitect.CodePort.Net` now, empty. |
| Desktop app only | [desktop-only.md](desktop-only.md) | One project. Product logic lives in the app for now. |

## Recommendation

**Core and the desktop app.** This request needs product logic (systems, components, saving) and
screens, and nothing else. Keeping the logic in Core from day one matches design note D4, and it
avoids moving code later when IDE front ends arrive. The adapter projects should come with the
build units request, which is the first one to read code.
