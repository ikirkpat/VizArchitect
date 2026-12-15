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
    #BoxRefOf(box) NEW  a box's CodeBoxRef, or null; StartingRefOf uses it
    -ApplyBroughtBack(broughtBack) NEW  updates the hiding sets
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
    +BoxRefOf() NEW  own build unit by its ID
  }
  class CodeLevelViewModel {
    +OpensDiffs true NEW
    +ReloadAsync() CHANGED  MapRequest, BoxesOf, ApplyMap
    +LevelBoxMenuItems CHANGED  + Expand Diffs From Here, Hide Everything Else
    +SelectionMenuItems CHANGED  + both, for several
  }
  class DiffOpenings { <<NEW, static>> +KeptOf(boxes, opened, isHidden) IReadOnlyList~CodeBoxRef~ }
  class HiddenCallStack { <<NEW, static>> +BroughtBack(boxes, callStack, refOf, hiding) BroughtBackBoxes }
  class BroughtBackBoxes { <<NEW>> +UnhiddenKeys +DiffsOnlyKeys +RemovedKeys +NewlyHidden +IsEmpty }
  class LevelHiding { +IsHidden() +IsHiddenByDiffsOnly() +IsHiddenByShowRemoved() +IsHiddenByDiffsOnlyItself() NEW +With(BroughtBackBoxes) NEW }
  class EverythingElse { <<NEW, static>> +BoxesToHide(boxes, keptKeys) IReadOnlyList~MapBoxViewModel~ }
  class MapBoxViewModel { +IsSystemCode NEW  a build unit's box, or a node whose owner is a build unit }
  class MapSelection { +ShownBoxes() }
  class HiddenBoxViewModel
  class IOpenSystem { <<interface>> +CodeMapFor() }

  MapLevelViewModel <|-- ComponentLevelViewModel
  MapLevelViewModel <|-- CodeLevelViewModel
  MapLevelViewModel --> DiffOpenings
  MapLevelViewModel --> EverythingElse
  MapLevelViewModel --> HiddenCallStack
  MapLevelViewModel --> LevelHiding
  HiddenCallStack --> BroughtBackBoxes
  HiddenCallStack --> LevelHiding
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
- **Bringing back the call stack** [NEW after Q21–Q23]. In the same background call, before
  `KeptOf`, `ReadKeptDiffs` asks `HiddenCallStack.BroughtBack(boxes, map.CallStack, BoxRefOf,
  hiding)` and runs `KeptOf` with `hiding.With(broughtBack).IsHidden`, so the opened boxes that come
  back are kept. Back on the UI thread, `ApplyBroughtBack` applies it before the kept boxes are
  added: each `UnhiddenKeys` entry leaves `hidden`, `DiffsOnlyKeys` joins `shownByHand`,
  `RemovedKeys` joins `shownRemovedByHand`, and each `NewlyHidden` box goes into `hidden` through
  `AddToHidden`; then `NotifyHiddenBoxesChanged()` (no reload of its own: the map read or the
  reload that follows applies the sets). With nothing brought back, it's today's flow.
- **`HiddenCallStack.BroughtBack`** walks the boxes from the top, going only into boxes on the call
  stack (`refOf(box)` in `callStack`). For each box on it:
  - in Hide's list: its key goes in `UnhiddenKeys`, and every box directly inside it that isn't on
    the call stack goes in `NewlyHidden` (its siblings stay hidden, 5.1.5.1, 5.1.5.3); the same
    holds for every box on the call stack further inside it, since Hide had hidden them all;
  - hidden by Show Only Diffs (`IsHiddenByDiffsOnly`) and by it even with Primarily Nodes off
    (`IsHiddenByDiffsOnlyItself`): its key goes in `DiffsOnlyKeys`; a box only Primarily Nodes
    hides stays off (Q23);
  - hidden by Show Removed (`IsHiddenByShowRemoved`): its key goes in `RemovedKeys`.
  A box the View toggles leave off isn't on the map, so it's never met (Q23). Show Only Diffs and
  Show Removed hide box by box, so their siblings stay hidden without help. Pure, unit tested.
- **`LevelHiding.IsHiddenByDiffsOnlyItself(box)`** [NEW]: Show Only Diffs is on, the box isn't in
  `shownByHand`, and `DiffMarks.IsOutside(false, isShowingRemoved)`. **`LevelHiding.With(broughtBack)`**
  [NEW]: a new rule over the same settings with the sets changed as `ApplyBroughtBack` changes them.
- **`BoxRefOf(box)`** [NEW]: `box.Node`, or on the component level an own build unit's
  `CodeBoxRef` from its ID (what `StartingRefOf` built); null for a box with neither, such as a
  component's context box, which is matched by its node when it has one and is otherwise never on
  the call stack. `StartingRefOf` becomes `BoxRefOf(box)!.Value`.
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
