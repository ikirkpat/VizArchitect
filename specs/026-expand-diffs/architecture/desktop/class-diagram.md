# Class diagram: VizArchitect.App.Desktop

```mermaid
classDiagram
  class MainWindow { +ExpandDiffsMenuItem NEW  in DiffsMenuItem, bound to Map.Level.ExpandDiffsCommand }
  class MapLevelViewModel {
    <<abstract>>
    +ExpandDiffsCommand NEW  View → Diffs; CanExecute OpensDiffs, plan open, not busy
    +ExpandDiffsFromHereCommand NEW  shown selected IsSystemCode boxes
    +HideEverythingElseCommand NEW
    #OpensDiffs NEW  false; true on component and code levels
    #MapRequest() NEW  the level's CodeMapRequest
    #BoxesOf(map, idChanges) NEW  a map's boxes, before hiding
    #ApplyMap(map, boxes) NEW  replaces boxes and lines, as a reload does
    #StartingRefOf(box) NEW  a starting box's CodeBoxRef
    #DiffMenuItems() NEW  Expand Diffs From Here, plan only
    #HideEverythingElseMenuItem() NEW
    -OpenDiffs(starting) NEW  read, keep, reload if needed, fit
    -HidingNow() NEW  a copy of the hiding state, for the background
    -IsHiddenNow(box) NEW  Hide's list, Show Only Diffs, Show Removed, minus brought back
    -DiffsOnlyHiddenKeysOf() CHANGED  uses IsHiddenNow's parts
    -RemovedHiddenKeysOf() CHANGED  uses IsHiddenNow's parts
    -expanded, collapsed, hidden, shownByHand, shownRemovedByHand
  }
  class ComponentLevelViewModel {
    +OpensDiffs true NEW
    +ReloadAsync() CHANGED  MapRequest, BoxesOf, ApplyMap
    +LevelBoxMenuItems CHANGED  + Expand Diffs From Here, Hide Everything Else
    +SelectionMenuItems CHANGED  + both, for several
    +StartingRefOf() NEW  own build unit by its ID
  }
  class CodeLevelViewModel {
    +OpensDiffs true NEW
    +ReloadAsync() CHANGED  MapRequest, BoxesOf, ApplyMap
    +LevelBoxMenuItems CHANGED  + Expand Diffs From Here, Hide Everything Else
    +SelectionMenuItems CHANGED  + both, for several
  }
  class DiffOpenings { <<NEW, static>> +KeptOf(boxes, opened, isHidden) IReadOnlyList~CodeBoxRef~ }
  class EverythingElse { <<NEW, static>> +BoxesToHide(boxes, keptKeys) IReadOnlyList~MapBoxViewModel~ }
  class MapBoxViewModel { +IsSystemCode NEW  a build unit's box, or a node whose owner is a build unit }
  class MapSelection { +ShownBoxes() }
  class HiddenBoxViewModel
  class IOpenSystem { <<interface>> +CodeMapFor() }

  MapLevelViewModel <|-- ComponentLevelViewModel
  MapLevelViewModel <|-- CodeLevelViewModel
  MapLevelViewModel --> DiffOpenings
  MapLevelViewModel --> EverythingElse
  MapLevelViewModel --> MapSelection
  MapLevelViewModel --> MapBoxViewModel
  MapLevelViewModel --> HiddenBoxViewModel
  MapLevelViewModel --> IOpenSystem
  MainWindow ..> MapLevelViewModel
```

- **`OpenDiffs(starting)`**, inside one `Activity.Run` busy stretch: takes `MapRequest()` with
  `OpenDiffs = new DiffOpeningRequest(starting)`; reads `CodeMapFor` through
  `Activity.RunInBackground`, and in that same background call turns it into boxes with `BoxesOf`
  and asks `DiffOpenings.KeptOf(boxes, map.OpenedDiffs, hiding.IsHidden)`, where `hiding` is
  `HidingNow()`, copied on the UI thread before the read (the walk grows with the map, so it stays
  off the UI thread). Back on the UI thread it adds the kept boxes to `expanded` and takes them out
  of `collapsed`. When every opened box was kept it calls `ApplyMap(map, boxes)`;
  otherwise it runs the normal `ReloadAsync`. Then it raises `ViewRequested` with `FitToView`. A
  reload that started meanwhile wins, as today (`IsLatestReload`).
- **`DiffOpenings.KeptOf`** walks the boxes from the top. It skips a hidden box and everything
  inside it. An opened box is kept when at least one box directly inside it isn't hidden; a dropped
  one isn't walked into, since its contents won't show. Boxes that were already open are walked
  into. Pure, unit tested.
- **`IsHiddenNow(box)`** (and `HidingNow()`, the same rule over copies of the sets) is the one per-box rule `ReplaceBoxes` already applies: in Hide's list, or
  hidden by Show Only Diffs (`DiffMarks.IsOutside` while `IsDiffsOnly`, not in `shownByHand`), or by
  Show Removed (`IsRemoved` while `!IsShowingRemoved`, not in `shownRemovedByHand`). The two key-set
  functions use it, so the rule is written once.
- **`HideEverythingElse`** keeps the shown selected `IsSystemCode` boxes, every box holding one and
  every box inside one. `EverythingElse.BoxesToHide` walks from the top and returns each box that
  isn't kept, without walking into it. Each goes into `hidden` (dropped from `shownByHand` and
  `shownRemovedByHand`, as Hide does), then `OnHiddenChanged()`. Pure part unit tested.
- **Menus.** One box: Expand Diffs From Here right after Expand / Collapse, while a plan is open;
  Hide Everything Else right after Hide (Show Connected Nodes, when shown, goes between them as
  today). Several: `SelectionMenuItems` adds both (From Here only with a plan) when at least one
  shown selected box `IsSystemCode`, before Remove Selected. Neither is on a box that isn't
  `IsSystemCode`.
- **Starting refs.** A code box's `Node`. On the component level an own build unit's box may have
  no code box yet, so `StartingRefOf` builds `CodeBoxRef.ForOwner(CodeOwnerRef.ForBuildUnit(...))`
  from its ID.
- **Text:** `WindowText.ExpandDiffs` ("_Expand Diffs"), `MapText.ExpandDiffsFromHere` ("Expand
  Diffs From Here"), `MapText.HideEverythingElse` ("Hide Everything Else").
- **Views:** in `MainWindow.axaml`, `DiffsMenuItem` gains `ExpandDiffsMenuItem` after Show Removed,
  a plain item (not a check item), `Command="{Binding Map.Level.ExpandDiffsCommand}"`, so it's
  greyed out on the world view, the System level and a method flow.
- **Domain concepts:** plan (open or not), diff node (`DiffMarks`, `PlanStatus`), build unit,
  namespace, code folder, code file, type, member (`MapBoxViewModel`), map window and map tab
  (the level object and its open and hidden lists), folded box (unchanged; folds are worked out
  again on layout).
