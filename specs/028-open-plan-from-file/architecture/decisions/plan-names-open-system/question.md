# D1: Where is "does this plan file name the open system?" decided?

## Decision (2026-12-16)

**A. Ask Core.** No amendment.

## What this decision is solving

With a system open, File → Open… and double-clicking a plan file must open the plan without
asking **only if** the plan file names the open system (request 4.2, 4.6). Something has to compare
the system file the plan names with the open system's folder.

| Today | Where |
|---|---|
| The plan file's system file path, and whether it's there | `PlanFileDto.SystemFilePath`, `src/Core/VizArchitect.Core.Api/PlanFileDto.cs:13` |
| The open system's folder (null until first saved) | `IOpenSystem.FolderPath`, `src/Core/VizArchitect.Core.Api/IOpenSystem.cs:39` |
| Core's own path comparison (full paths, ordinal) | `OpenSystem.PathsAreSame`, `src/Core/VizArchitect.Core/Editing/OpenSystem.cs:923` |
| Plan file opened over the open system with no check | `AppSessionViewModel.OpenHandedOverFile`, `src/Apps/VizArchitect.App.Desktop/ViewModels/AppSessionViewModel.cs:360` |

## Fixed either way

- The plan file is read with `ISystemSessions.PlanFileOf`, as today.
- A system that's never been saved has no folder, so no plan file names it: the app asks.
- The same rule serves File → Open… and double-clicking (handover).

## The question

> "Should Core answer whether a plan file names the open system, or should the desktop view model
> compare the paths itself?"

## Why it matters

The desktop conventions put every product rule and every file question in Core, behind Core.Api
(`docs/architecture/components/vizarchitect-app-desktop/conventions.md`, *Thematic Rules*): "A view
model checks only what a screen needs to decide". Comparing file paths (full paths, case rules per
OS) is file knowledge Core already has. But the view model already routes by file extension, so a
small path check there is also defensible.

## Options

| Option | File | Summary |
|---|---|---|
| A. Ask Core | [ask-core.md](ask-core.md) | New `IOpenSystem.IsSystemOf(PlanFileDto)`; Core compares with `PathsAreSame`. |
| B. Compare in the view model | [compare-in-view-model.md](compare-in-view-model.md) | `AppSessionViewModel` compares `FolderPath` with the plan's system file's folder. |

## Recommendation

**A. Ask Core.** It keeps path rules in the one place that already owns them, so the desktop and
Core can't disagree about what "the same system" means (for example, on case or `..` in a path).
B would be fine if we wanted zero change to Core.Api, but it copies a rule Core already has.
