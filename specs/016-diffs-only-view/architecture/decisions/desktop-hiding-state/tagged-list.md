# D2 option B: Tagged hidden list

## Changes

| Layer | File | Change |
|---|---|---|
| View models | `HiddenBoxViewModel` [CHANGED] | `+ IsByDiffsOnly`. |
| View models | `MapLevelViewModel` [CHANGED] | On each reload while on, adds tagged entries for newly outside boxes and removes tagged entries no longer outside; remembers boxes the user showed so they aren't re-added. Turning off removes tagged entries. |
| View models | `SystemMapViewModel` [CHANGED] | As in A. |

## API contract change

None beyond D1.

## Trade-offs

- ✅ Show Hidden… keeps reading one list.
- ⚠️ Every reload rewrites the hidden list to match Core: screen state patched from a change.
- ⚠️ Still needs a "shown by the user" set so a reload doesn't hide them again, so it's two lists
  anyway.
- ⚠️ Order and tag rules are easy to get wrong when a box is hidden for both reasons.

## Class diagram

```mermaid
classDiagram
  class MapLevelViewModel { -hidden CHANGED -shownByHand NEW +SyncDiffsOnly() NEW }
  class HiddenBoxViewModel { +IsByDiffsOnly NEW }
  MapLevelViewModel --> HiddenBoxViewModel
```

## Flow chart (reload while Diffs Only is on)

```mermaid
flowchart LR
  subgraph Level[MapLevelViewModel]
    Reload[reload] --> Sync[add/remove tagged entries in hidden] --> Boxes[Boxes, Lines]
  end
  subgraph Core
    Read[reads with marks]
  end
  Reload --> Read --> Reload
```
