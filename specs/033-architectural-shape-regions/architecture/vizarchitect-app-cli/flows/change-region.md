# Flow: add, edit, arrange, remove and revert a region (breakdown 16, 16.1, 16.2)

```mermaid
flowchart LR
  A([Agent]) --> C[region add, edit, arrange, share-equally, remove, revert]
  subgraph Running
    C --> R[SystemFolderRunner.Change]
  end
  subgraph Api[Core.Api]
    R --> K[RegionRemovalCheckFor, MoveToRegionCheckFor or SurroundCheckFor: what will be dropped]
    K --> W["AddRegion, EditRegion, ArrangeRegions, ResetRegions, RemoveRegion, RevertPlanItem; MoveToRegion for --parent; AddSubRegion or MakeSubRegion for --sub-region; SurroundRegion for --middle-of; MoveSubRegion for --after; ShareRegionEqually"]
    W --> S[Save]
  end
  S --> P[Print the region, and what was dropped or removed]
  W -- broken rule --> E[rule failure, nothing saved]
```

- It never asks. The check read is only for the report.
- With no `--color`, Core picks one unused by regions on `--level`. The position is left automatic.
- `region add --middle-of` is one write: `AddRegion` names the region to go in the middle of.
- A surrounding that ends because of the change (a hollow region made solid, or a surrounded one given a
  position) is worked out from the region before the write, and reported in `dropped`.
- Options that can't go together are refused as `usage`. Everything else is Core's rule.
- `region edit` with `--parent`, `--sub-region` or `--middle-of` makes more than one write in one run. If either fails, nothing is saved.
