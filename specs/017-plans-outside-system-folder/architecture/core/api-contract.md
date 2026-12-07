# API contract: VizArchitect.Core.Api

Plans are named by `PlanRef` (D1). Every member that took a plan's `ItemId` now takes a
`PlanRef`. New members default their new parameters, where they can, so most callers change
only the plan key.

## Shapes

```text
PlanRef            [NEW] readonly record struct (string? PlansFolderFileName, string? FilePath)
                         ForPlansFolder(string fileName) | ForFile(string fullPath)
PlanDto            [CHANGED] + Ref PlanRef
                             + FilePath string?   (full path; null for a plans-folder plan of a never-saved system)
                             + IsRecent bool      (from this machine's recent plans, D2)
PlanFileDto        [CHANGED] (string SystemFilePath, ItemId PlanId, string Title, bool IsSystemFileFound)
PlanFileFormat     [CHANGED] + static string FileFor(string place, ItemId id)
                             (ends in .vap → that path; else Path.Combine(place, id + ".vap"))
                             + static bool IsPlanFile(string path)
```

## `IOpenSystem` [CHANGED]

```text
IReadOnlyList<PlanDto> Plans          [CHANGED] plans folder (by created date), then recent (newest first)
ItemId? OpenPlanId                    (unchanged: the open plan's ID, for titles and answers)
PlanRef? OpenPlanRef                  [NEW]
void OpenPlan(PlanRef plan)           [CHANGED from ItemId]  throws DomainRuleException (no such plan)
void OpenPlanFile(string planFilePath) [NEW] load the file against this system and open it; joins recent
                                       throws SystemFolderException (not a .vap / unreadable), IOException
void StartPlan(ItemId id, string title, string? description, IReadOnlyList<string> links,
               string? filePath = null) [CHANGED + filePath; null = plans folder, <id>.vap]
                                       throws DomainRuleException (same ID in plans folder; blank title)
void EditPlan(PlanRef plan, ItemId id, string title, string? description, IReadOnlyList<string> links)
                                       [CHANGED key] renames the file only if named <old id>.vap
void DeletePlan(PlanRef plan)          [CHANGED key] deletes its file wherever it is; leaves recent
Task SavePlanAs(string planFilePath, string? folderPath)
                                       [NEW] writes all unsaved work; the open plan goes to planFilePath;
                                       the old file stays as last saved; folderPath as Save (first save)
                                       throws DomainRuleException (same ID in plans folder),
                                       SystemFolderException, IOException, EditLockedException
event FolderChanged                    (unchanged; now also raised after a reload caused by the open plan's file)
```

## `ISystemSessions` [CHANGED]

```text
Task<PlanFileDto> PlanFileOf(string planFilePath)
                                       [CHANGED] no longer throws when the system file is missing:
                                       IsSystemFileFound = false (request 3.1.1)
Task CopyPlan(string sourcePlanFile, string target, bool overwrite)
                                       [NEW] no edit lock; target per PlanFileFormat.FileFor;
                                       copy's pointer rewritten to the same system; joins recent if
                                       outside a plans folder
                                       throws DomainRuleException (file exists and !overwrite;
                                       same ID in that system's plans folder), SystemFolderException, IOException
```

## Used unchanged

```text
Save(string? folderPath)   still writes every unsaved edit; a plan file goes wherever its place says
Changed, HasUnsavedChanges, DiscardUnsavedChanges, RevertPlanItem (acts on the open plan)
IMachineSettings           unchanged (D2: recent plans are kept by Core)
```
