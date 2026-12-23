# Desktop: class diagram

One diagram for every desktop action. Core is reached only through `IOpenSystem` (the port).

```mermaid
classDiagram
  direction LR

  class MainWindowViewModel {
    <<CHANGED>>
    ToggleRegionsCommand NEW
    ResetLayout CHANGED
  }
  class SystemMapViewModel {
    <<CHANGED>>
    IsShowingRegions NEW
    RegionLevelFor() NEW
    JumpTo CHANGED
  }
  class MapTabViewModel {
    shows a MapPlace
  }
  class CommentMenu {
    <<CHANGED>>
    region targets NEW
  }
  class MapViewState {
    <<CHANGED>>
    IsShowingRegions NEW
  }
  class CodeShowOptions {
    <<CHANGED>>
    ShowsRegions NEW
  }
  class MapPlace {
    <<CHANGED>>
    ForRegion NEW
    Above() CHANGED
  }

  class MapLevelViewModel {
    <<abstract, CHANGED>>
    ScopeRef* NEW
    ArrangeRegions() NEW
    ResetRegions() NEW
    StartRegionDrag() NEW
    DropInRegion() NEW
    DropInMiddle() NEW
    MoveSubRegion() NEW
  }
  class WorldLevelViewModel {
    <<CHANGED>>
    reads the code map while regions show
  }
  class SystemLevelViewModel {
    <<CHANGED>>
    reads the code map while regions show
  }
  class ComponentLevelViewModel {
    <<CHANGED>>
  }
  class CodeLevelViewModel {
    <<CHANGED>>
  }
  class RegionLevelViewModel {
    <<NEW>>
    RegionId
  }
  class RegionMenu {
    <<NEW>>
    MapItems()
    NodeItems(selection)
    RegionItems(region)
    Add sub-region, Make Sub-region
    Share Equally
  }
  class RegionMoves {
    <<NEW>>
    Move(items, regionId, places)
    Surround(inner, outer, places)
    ConfirmDrops(check)
  }
  class NodeMenus {
    <<NEW>>
    ComponentItems()
    BuildUnitItems()
    ExternalSystemItems()
  }
  class MapBoxViewModel {
    <<CHANGED>>
    IsRegion, RegionId NEW
    RegionLook NEW
  }
  class PaletteViewModel {
    <<CHANGED>>
    Region entry NEW
  }
  class PlanItemDetailsViewModel {
    <<CHANGED>>
    region draft NEW
  }

  class RegionDialogViewModel {
    <<NEW>>
    ForAdd, ForAddSubRegion
    ForEdit
  }
  class RenameRegionDialogViewModel {
    <<NEW>>
  }
  class RegionColorDialogViewModel {
    <<NEW>>
  }
  class RegionColorFieldViewModel {
    <<NEW>>
    Pastels
    Color
  }
  class MoveToRegionDialogViewModel {
    <<NEW>>
  }
  class ItemDetailsDialogViewModel {
    <<abstract>>
  }
  class RenameDialogViewModel {
    <<abstract>>
  }
  class RuleCheckedDialogViewModel {
    <<abstract>>
  }
  class IDialogService {
    <<interface>>
    Confirm()
    ShowDialog()
  }

  class MapCanvas {
    <<CHANGED>>
    MapCanvas.Regions.cs NEW
    PointerDrag: Resizing, Rotating NEW
  }
  class BoxPlacements {
    <<CHANGED>>
    places regions NEW
  }
  class RegionLayout {
    <<NEW>>
    PlaceContents()
    FittedSize()
  }
  class OnionLayout {
    <<NEW>>
    SizeLayers(inner to outer)
    ShownSizes(collapsed, hidden)
  }
  class RegionSlicer {
    <<NEW>>
    SlicesOf(outline, order, shares, needs)
    ShareAt(border, pointer)
  }
  class RegionGeometry {
    <<NEW>>
    PlaceOnMap(region, parents)
    OffsetFrom(mapSpot, parent)
    Turn(spot, center, degrees)
  }
  class RegionOutline {
    <<NEW>>
    six shapes, solid or hollow, or a slice
    Contains(spot): not the middle
    SmallestAround(contents)
    EdgeToward(spot)
    NameSpot
  }
  class RegionHandles {
    <<NEW>>
    HandleAt(spot): outer edge, inner edge, slice border, anchor
    ResizedBy(handle, delta)
    TurnedTo(pointer)
  }
  class RegionDrop {
    <<NEW>>
    TargetOf(dragged, spot, placements): region, middle or new order
  }
  class LinkGeometry {
    <<CHANGED>>
    a region end meets its outline NEW
  }
  class RegionTones {
    <<NEW>>
    Fill(color)
    Border(color)
  }

  class IOpenSystem {
    <<interface>>
  }

  MainWindowViewModel --> SystemMapViewModel
  SystemMapViewModel ..> MapViewState
  SystemMapViewModel ..> MapPlace
  SystemMapViewModel o-- MapTabViewModel
  MapTabViewModel ..> MapPlace
  MapLevelViewModel --> CommentMenu
  SystemMapViewModel ..> CodeShowOptions
  SystemMapViewModel o-- MapLevelViewModel
  MapLevelViewModel <|-- WorldLevelViewModel
  MapLevelViewModel <|-- SystemLevelViewModel
  MapLevelViewModel <|-- ComponentLevelViewModel
  MapLevelViewModel <|-- CodeLevelViewModel
  MapLevelViewModel <|-- RegionLevelViewModel
  MapLevelViewModel o-- MapBoxViewModel
  MapLevelViewModel --> RegionMenu
  MapLevelViewModel --> RegionMoves
  MapLevelViewModel ..> IOpenSystem
  SystemLevelViewModel ..> NodeMenus
  ComponentLevelViewModel ..> NodeMenus
  WorldLevelViewModel ..> NodeMenus
  RegionLevelViewModel ..> NodeMenus
  RegionMenu ..> RegionDialogViewModel
  RegionMenu ..> RenameRegionDialogViewModel
  RegionMenu ..> RegionColorDialogViewModel
  RegionMenu ..> MoveToRegionDialogViewModel
  RegionMenu ..> RegionMoves
  RegionMoves ..> IOpenSystem
  RegionMoves ..> IDialogService
  ItemDetailsDialogViewModel <|-- RegionDialogViewModel
  RenameDialogViewModel <|-- RenameRegionDialogViewModel
  RuleCheckedDialogViewModel <|-- RegionColorDialogViewModel
  RuleCheckedDialogViewModel <|-- MoveToRegionDialogViewModel
  RegionDialogViewModel *-- RegionColorFieldViewModel
  RegionColorDialogViewModel *-- RegionColorFieldViewModel
  RegionDialogViewModel ..> IOpenSystem
  PaletteViewModel ..> PlanItemDetailsViewModel
  PlanItemDetailsViewModel *-- RegionColorFieldViewModel
  MapCanvas ..> MapLevelViewModel
  MapCanvas --> BoxPlacements
  MapCanvas ..> RegionHandles
  MapCanvas ..> RegionDrop
  MapCanvas ..> RegionTones
  BoxPlacements --> RegionLayout
  RegionLayout --> OnionLayout
  RegionLayout --> RegionSlicer
  RegionSlicer ..> RegionOutline
  OnionLayout ..> RegionOutline
  RegionHandles ..> RegionSlicer
  LinkGeometry ..> RegionOutline
  RegionLayout ..> RegionGeometry
  RegionLayout ..> RegionOutline
  RegionDrop ..> RegionOutline
  RegionHandles ..> RegionGeometry
```

**Notes**

- **Map math is plain classes in `Map/`**, unit tested with no window: `RegionGeometry` (offsets and
  turns), `RegionOutline` (the six shapes, bands and slices), `RegionLayout`, `OnionLayout`, `RegionSlicer`,
  `RegionHandles`, `RegionDrop` and `RegionTones`.
- **Regions don't use `NestedBoxLayout`.** That class keeps children below and right of a corner. A
  region's contents sit around its center, so `RegionLayout` places them. Boxes inside a node in a
  region still use `NestedBoxLayout`.
- **A saved region keeps its spot**, and the automatic layout puts everything else around it.
- **`RegionTones`** lightens the fill and darkens the border until the border and name stand out enough
  against the fill (a contrast of 4.5 to 1), so even near-white or near-black picks stay readable.
- **A circle** is as wide as the larger of its saved width and height. An oval uses both.
- **Onions (`OnionLayout`).** Layers are sized from the inside out. An inner layer's outer edge is the next
  one's inner edge, in the inner one's shape and angle. If a band gets too thin for what's in it, its outer
  edge moves out, and so do the layers around it.
  - A collapsed inner layer pulls the inner edge of the one around it in; the outer edges stay put.
  - A hidden layer leaves a gap. The level still passes it to the canvas, which keeps its room but doesn't
    draw it.
  - A collapsed hollow region is a thin band with its name.
- **Sub-regions (`RegionSlicer`).** The region is cut from its center, in order, starting at the top and
  going clockwise.
  - A share is a part of the region's **area**, so equal shares look equal in a long rectangle too.
  - Each gets the larger of its share and what it needs. If they don't fit, sub-regions with room to spare
    give it up first. If that's not enough, the region grows.
  - Needs are measured with a circle around each box, which doesn't change as the region turns. So
    turning never makes a slice jump in size, though boxes stay upright.
  - Along a band, boxes sit in rows that follow the curve. In a slice, they start at the wide end.
  - Free nested regions and placed nodes go in the free space. The region grows if they need more.
- **Outlines, not rectangles.** `BoxPlacements.BoxAt`, `BoxesInside` and the ends of lines use a region's
  outline, so a click in a middle or on a neighboring slice finds the right region. A line between two
  layers that touch runs between their names.
- **`NodeMenus`** takes today's component, build unit and external system menu items out of their three
  levels, since an opened region shows all of these at once. No behavior changes on those levels.
- **Views**: `RegionDialog`, `RegionColorDialog`, `RegionColorField`, `MoveToRegionDialog`. The color
  field uses `ColorSpectrum` (ring) and `ColorSlider` from `Avalonia.Controls.ColorPicker` (D4), and
  turns Avalonia's color into `RegionColor` in the view.
- **Text**: new constants in `MapText`, `DialogText`, `WindowText` and `ToastText`.
