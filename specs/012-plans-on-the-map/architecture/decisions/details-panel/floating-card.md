# Option B: Floating card

A card drawn on the map beside the selected planned item, holding its fields. It moves and zooms
with the item, and closes on Escape or a click elsewhere.

## Changes

| Layer | File | Change |
|---|---|---|
| Views | `Map/MapCanvas.cs`, `Map/MapCanvas.Details.cs` [NEW] | place the card next to the selected box, keep it on screen, route pointer input to it |
| Views | `PlanItemDetailsCard.axaml` [NEW] | the card's fields, hosted over the canvas |
| View models | `PlanItemDetailsViewModel.cs` [NEW] | as option A |
| Docs | `docs/architecture/components/vizarchitect-app-desktop/conventions.md` | exception: the planning details card takes input without a modal dialog |

## Trade-offs

- ✅ The map keeps its full width.
- ✅ The fields sit next to the item they describe.
- ⚠️ The map canvas (already the largest view) gains placement, clipping and input routing.
- ⚠️ Harder to test headless; the card's place depends on zoom and pan.
- ⚠️ Breaks the modal-dialog rule, and puts more logic into a view.

## Class diagram

```mermaid
classDiagram
  class MapCanvas {
    DetailsCard
    PlaceCard()
  }
  class PlanItemDetailsViewModel {
    Fields
    Apply()
  }
  MapCanvas --> PlanItemDetailsViewModel
```

## Flow: edit a planned type's details

```mermaid
flowchart LR
  A[select planned box] --> B[MapCanvas places card] --> C[PlanItemDetailsViewModel.Apply] --> D[IOpenSystem.EditCodeNode]
```
