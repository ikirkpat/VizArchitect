# D5: How does Core know which items have unsaved changes?

## Decision (2026-12-14)

Neither option, amended: the user dropped per-tab unsaved marks. Tabs show only their name, and
unsaved work is shown only by the system-wide `*` in every window's title. Core needs no new read.
The request was updated to match (breakdown 1.8, the "Name tabs" behavior, open question 20).

## What this decision is solving

A tab shows the unsaved mark when its node, or anything inside it, has unsaved changes. The World
tab shows it when the system has any (request 1.8). Core only knows *whether* there's unsaved
work, not *where*.

| Today | Where |
|---|---|
| `HasUnsavedChanges` is "any pending change" | `src/Core/VizArchitect.Core/Editing/OpenSystem.cs:151`, `Core.Api/IOpenSystem.cs:44` |
| A change says which item files the save writes and deletes, and a summary for its toast, but not which items it touched | `Editing/ISystemChange.cs` |
| Under a plan, every change writes the one plan file | `Editing/ISystemChange.cs` (`FilesToWrite`) |
| 32 change classes | `Editing/Changes/` |

## What's fixed whatever is picked

- Core.Api gets one read: `HasUnsavedChangesIn(PlanItemRef? scope)`. It's true when an unsaved
  change touched the scope's item or anything under it. A null scope is the world, the same as
  `HasUnsavedChanges`.
- Each tab asks it on `Changed`, and after a save or discard, for its place's item.
- "Under" uses Core's own containment (`PlanItemRef.IsUnder`), so it's the same for every grouping.

## The question

> "Should each change record the items it touched as it's applied, or should Core compare the
> system with how it was last saved when asked?"

## Why it matters

The desktop conventions want anything that grows with the system kept off the UI thread
(`conventions.md`, "Prefer the background for anything that grows with the system"). Every tab
asks this after every change. Both options follow the conventions, but their costs differ.

## Options

| Option | File | Summary |
|---|---|---|
| A. Changes record what they touch | [changes-record.md](changes-record.md) | `ISystemChange.Touched` filled by `ApplyTo`; Core keeps the set until save or discard |
| B. Compare with the saved state | [compare-saved.md](compare-saved.md) | Core keeps a copy of the system as saved and diffs it when asked |

## Recommendation

**A.** It's exact and cheap to ask: a set lookup, with no copy or diff of the whole system.
B would be better if undoing a change by hand should clear the mark. The product has no undo,
and the window title already keeps its `*` until a save in that case.
