# Flow: add, edit, arrange, remove and revert a region (breakdown 16, 16.1, 16.2)

```mermaid
flowchart LR
  A([Agent]) --> C[region add, edit, arrange, remove, revert]
  subgraph Running
    C --> R[SystemFolderRunner.Change]
  end
  subgraph Api[Core.Api]
    R --> K[RegionRemovalCheckFor or MoveToRegionCheckFor: what will be dropped]
    K --> W["AddRegion, EditRegion, ArrangeRegions, ResetRegions, RemoveRegion, RevertPlanItem; MoveToRegion for --parent"]
    W --> S[Save]
  end
  S --> P[Print the region, and what was dropped or removed]
  W -- broken rule --> E[rule failure, nothing saved]
```

- It never asks. The check read is only for the report.
- With no `--color`, Core picks one unused by regions on `--level`. The position is left automatic.
- `region edit` with `--parent` makes two writes in one run. If either fails, nothing is saved.
