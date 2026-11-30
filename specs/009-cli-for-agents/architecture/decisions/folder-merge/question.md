# D1: How does the desktop merge the folder's changes into its unsaved work?

## Decision (2026-11-30)

**Retired.** The request replaced the merge with an edit lock (OQ13–OQ17), so there is nothing to merge. It was first decided as Three-way item compare ([three-way-items.md](three-way-items.md)); kept for the record.

## What this decision is solving

The desktop must merge outside changes item by item (request OQ3, OQ9–OQ12): keep a change only one
app made, ask when both changed the same item, keep the newest code read, re-ask when the result
breaks a rule, and list every item that changed. Today it can't tell who changed what.

| Today | Where |
|---|---|
| The open system keeps only the current system and a list of pending changes | `src/Core/VizArchitect.Core/Editing/OpenSystem.cs:26`, `:64` |
| A change knows the *files* it touches, not the items | `src/Core/VizArchitect.Core/Editing/Changes/*` (`FilesToWrite`) |
| A build unit's file also holds its outgoing links | `docs/architecture/modules/VizArchitect.Core.md` ("The system folder") |
| A loaded system goes through every domain rule | `src/Core/VizArchitect.Core/Systems/SoftwareSystem.cs:35` (`Restore`) |
| Save writes the pending changes' files, with no look at the folder | `src/Core/VizArchitect.Core/Editing/OpenSystem.cs:234` |

## Fixed whatever is picked

- The merge logic lives in Core (`Editing/`); the desktop only asks the user and shows results.
- Items are the system's details, a component, a build unit, an external system and a link (OQ9).
  A build unit's code: newest read wins (OQ10).
- Core.Api gets a read that previews a merge for given picks, and a write that applies it.

## The question

> "How does Core work out which items each app changed, so it can merge them?"

## Why it matters

The answer decides whether conflicts are found per item, as OQ9 asks, or per file, and how much of
the existing change model is reused. `VizArchitect.Core.md` says every change goes through
`OpenSystem.Apply`; both options keep that.

## Options

| Option | File | Summary |
|---|---|---|
| Three-way item compare | [three-way-items.md](three-way-items.md) | Keep the system as last read from the folder (the base); compare base → mine and base → folder per item |
| Replay pending changes | [replay-changes.md](replay-changes.md) | Load the folder's system and re-apply the pending changes to it; a change whose files the folder also changed is a conflict |

## Recommendation

**Three-way item compare.** It finds conflicts per item, exactly as OQ9 defines them, and gives the
full "what changed" list (OQ12) for free. Replaying is smaller but works per *file*, so a link
added by the command line and a rename made in the desktop on the same build unit would wrongly
clash. Replay would be the better choice only if items and files were one-to-one.
