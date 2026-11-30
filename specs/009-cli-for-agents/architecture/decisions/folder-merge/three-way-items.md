# Option: Three-way item compare

| Layer | File | Change |
|---|---|---|
| Core `Editing/` | `OpenSystem.cs` [CHANGED] | Keeps `Base`: a copy of the system as last read from or saved to the folder |
| Core `Editing/Merging/` | `FolderMerge.cs` [NEW] | Compares base, mine and the folder's system item by item; builds the merged system for given picks through `SoftwareSystem.Restore` |
| | `MergeItem.cs`, `MergeItemKey.cs`, `MergePick.cs`, `MergeOutcome.cs` [NEW] | An item's key (kind + IDs), who changed it, the user's pick, the outcome |
| | `MergeChange.cs` [NEW] | An `ISystemChange` whose files are the items where the merged system differs from the folder's |
| Core `Systems/` | `SoftwareSystem.cs` [CHANGED] | `Copy()` (through `Restore`) for the base |
| Core.Api | `IOpenSystem.cs` [CHANGED] | `PreviewFolderMerge(picks)`, `ApplyFolderMerge(picks)` |
| | `FolderMergeDto`, `MergeItemDto`, `MergePickDto`, `MergeRuleProblemDto` [NEW] | |

**API contract change** (`IOpenSystem`):

| Member | Takes | Gives | Throws |
|---|---|---|---|
| `PreviewFolderMerge` [NEW] | `picks: IReadOnlyList<MergePickDto>` | `FolderMergeDto { Changes: MergeItemDto[], Conflicts: MergeItemDto[], RuleProblem: MergeRuleProblemDto? }` | `SystemFolderException`, `IOException` |
| `ApplyFolderMerge` [NEW] | `picks` | — (raises `Changed`) | `DomainRuleException` (a conflict without a pick, or a rule broken) |

Trade-offs:
- ✅ Conflicts exactly per item (OQ9); links are their own items even though they live in a build
  unit's file.
- ✅ The change list (OQ12) is the compare's own output.
- ✅ The merged system goes through `Restore`, so a broken rule is caught with its message (OQ11).
- ⚠️ Holds a second copy of the system in memory.
- ⚠️ An ID change shows as one item removed and one added.

```mermaid
classDiagram
  class OpenSystem { +Base +Apply() +Save() +PreviewMerge() +ApplyMerge() }
  class FolderMerge { +Compare(base, mine, folder) +Build(picks) MergeOutcome }
  class MergeItem { Key; WhoChanged; Change }
  class MergeOutcome { Merged; Conflicts; RuleProblem }
  class MergeChange
  class ISystemChange
  OpenSystem --> FolderMerge
  FolderMerge --> MergeItem
  FolderMerge --> MergeOutcome
  MergeChange ..|> ISystemChange
  OpenSystem --> MergeChange : Apply
```

```mermaid
flowchart LR
  subgraph Desktop
    A[Folder changed] --> B[PreviewFolderMerge]
  end
  subgraph Core
    B --> C[Load folder system]
    C --> D[Compare base/mine/folder per item]
    D --> E[Restore merged system]
  end
  subgraph Store
    C --> F[(System folder)]
  end
  E --> B
```
