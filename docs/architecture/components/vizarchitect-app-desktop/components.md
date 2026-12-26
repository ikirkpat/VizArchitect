# Components

Detail behind each box in the [Component Diagram](component-diagram.md).

## Startup (`Program.cs`, `App.axaml.cs`)

### Composition root

`Program.Main` (`src/Apps/VizArchitect.App.Desktop/Program.cs`) starts Avalonia with the classic
desktop lifetime. Before that, a `.vap` first argument is handed to an app already running for this
user (`PipeRunningApp.HandOver`); if that app takes it, this one exits without starting Avalonia. `Program.BuildAvaloniaApp` is also used by Avalonia's design-time previewer.

`App.CreateMainWindow` (`src/Apps/VizArchitect.App.Desktop/App.axaml.cs`) is the only place the
real pieces are chosen:

- It makes a `ServiceCollection`, calls `services.AddCSharpCodeAdapter()` (from
  [`VizArchitect.CodePort.Net`](../../modules/VizArchitect.CodePort.Net.md)) and
  `services.AddTypeScriptCodeAdapter()` (from
  [`VizArchitect.CodePort.TypeScript`](../../modules/VizArchitect.CodePort.TypeScript.md)) and then
  `AddVizArchitectCore` (from `VizArchitect.Core`'s `ApiAdapters/`) with the settings file path and
  `NoteAuthorFinder` (a `GitNoteAuthorFinder` over a `ProcessGitConfig`), builds the provider, and takes `ISystemSessions`
  from it. The settings file is `VizArchitectCoreOptions.DefaultCodeLocationSettingsFilePath()`
  (`<ApplicationData>/VizArchitect/code-locations.json`), the one the command-line app uses too. Core registers its own store and settings.
- It also takes `IMachineSettings` from the provider (this machine's code editor pick).
- It builds, with `new`, the primary window's `AvaloniaDialogService` (given a function that
  returns the primary window as the owner of its dialogs) and `AvaloniaToastService` (given a
  function that returns its `Toasts` area), `ProcessCodeEditorLauncher` and
  `PipeRunningApp.ForThisUser` (disposed when the app exits), then `AppSessionViewModel`, passing
  it factories that make each later window's own `AvaloniaDialogService` and
  `AvaloniaToastService`, then the primary `MainWindow` around `session.Primary`, and then starts
  the running app's listener (`Listen`).
- The primary `MainWindow` shows a new `MainWindow` for each `AppSessionViewModel.WindowOpened`
  (copying box positions from the window it came from with `MapCanvas.CopyLayoutFrom`), closes one
  on `WindowClosed`, and makes the one `TabDragCoordinator`, registering itself and each window it
  opens (`Register`) and forgetting closed ones (`Unregister`). The app exits when the primary
  closes (`ShutdownMode.OnMainWindowClose`).

`App.axaml` loads the Fluent theme. There's no dependency injection container and no
configuration file.

## Views (`Views/`, `Map/`)

### Windows and dialogs

Avalonia XAML files with a small code-behind each, in `src/Apps/VizArchitect.App.Desktop/Views/`:

| File | Purpose |
|---|---|
| `MainWindow.axaml(.cs)` | Every window, the primary and the others: the File menu (New system, Open… (`OpenMenuItem`, a `.vas` or `.vap` file), Save, Save As… (`SavePlanAsMenuItem`, Ctrl/Cmd+Alt+S, while a plan is open), the Plan submenu, Exit) and the Edit menu (Edit System, Edit System Code Location, Refresh All Code, Code Editor… (`CodeEditorMenuItemName`), Code Artifacts on This Machine… (`CodeArtifactsMenuItemName`)), both shown only on the primary (`IsPrimary`), the View menu (Fit to View, Reset Layout, the checkable Group Code by Folder and Show Platform Libraries, the Diffs submenu (`DiffsMenuItem`, visible while a plan is open: Show Only Diffs (`ShowOnlyDiffsMenuItem`) Primarily Nodes (`PrimarilyNodesMenuItem`), Show Removed (`ShowRemovedMenuItem`) and Expand Diffs (`ExpandDiffsMenuItem`, bound straight to the level shown's `ExpandDiffsCommand`)), Show Hidden… and Show All Hidden, bound straight to the level shown's commands, and Add New Window), the tab bar (`MapTabBar`, `TabBar`), the read-only banner above the map (`LockBanner`, its text and its Take Over button, shown while another app holds the edit lock) and the map panel, shown once a system is open. The code-behind cancels the primary's first close so the unsaved-work question can be asked (a secondary window just closes), and sets each menu item's shortcut from the platform's command key (a window key binding bound to the item's command, plus the item's `InputGesture`), on every window, so File and Edit shortcuts work where those menus are hidden; it also binds Ctrl+T, Ctrl+W, Ctrl+F4, Ctrl+Shift+N and Ctrl+Shift+W. `Activated` calls `MainWindowViewModel.NoteActivated`. Each window has its own toast area (`ToastArea`). Calls `OpenStartupSystemFile` on `Opened`. Over everything, an opening overlay (`OpeningOverlay`) shows `OpeningText` while `IsOpening`, and the rest of the window is disabled. |
| `SystemMapView.axaml(.cs)` | The open system: Back and Forward, the breadcrumbs, the mismatch bar with Refresh (shown while a mismatched line is selected), the no code artifacts bar with Refresh All Code (`NoCodeArtifactsBarName`), the busy overlay while code is generating (the rest of the view is disabled), the thin loading bar across the top of the map while a map action runs (`LoadingBar`, a `LoadingStrip` bound to `Activity.IsBarShown`), the Ctrl+E (Cmd+E) key binding for expand / collapse, Ctrl+H (Cmd+H) for hide and Ctrl+G (Cmd+G) for Open in Editor, the `MapCanvas` with the current level's three right-click menus (map, box and line, built from the level's menu items), the `CommentLayer` over it (the open comment threads), the empty hint over it, the Delete and Backspace key bindings (bound to the level's remove command), and the status bar (last refreshed, code location in use). |
| `MapTabBar.cs` | The window's tab bar, custom-drawn like a web browser's: each tab with its name and a close button, the shown tab lit, and a + after the last. A click shows a tab, + opens one, the close button or a middle-click closes one, a right-click opens its menu (Close Tab, Close Other Tabs, Split to New Window). Dragging a tab along the bar moves it, the others sliding aside (`TabSlide`, stepped by a 16 ms `DispatcherTimer`); dragging it off the bar hands it to the `TabDragCoordinator`. Places its parts with `TabStripLayout` and `TabDropSpot`. |
| `TabDragCoordinator.cs` | One for the app, made by the primary `MainWindow`: carries a tab dragged off its bar, as a web browser does. Past `TabDetachRule` the tab comes off as a new window that follows the pointer (`AppSessionViewModel.SplitToNewWindow`; a secondary window's only tab takes its window along instead). Over another window's bar it opens a gap there, and let go there the tab joins that window (`AppSessionViewModel.JoinTab`). |
| `OpenWayClicks.cs` | Attached property that lets a button in a list (breadcrumbs, Find results, change list entries, comment rows) open its place the way a browser link does: middle-click in a tab behind, the command key with the click in a tab in front, the command key with Shift in a new window. |
| `LoadingStrip.cs` | The loading bar's control: a blue strip sliding along a solid light-blue track, so the bar shows at once. The compositor slides the strip on the render thread (a `Vector3KeyFrameAnimation` on its `Offset`), so it keeps moving while the UI thread is busy; it slides only while the bar is shown (`IsSliding`), and starts again when its width changes. |
| `RenameDialog.axaml(.cs)` | Renames a component, build unit or external system: ID and name. Binds to `RenameDialogViewModel`. Inherits `RuleCheckedDialog`. |
| `BuildUnitDialog.axaml(.cs)` | Adds or edits a build unit: ID, name, description, code path, and the language adapter picker. Inherits `RuleCheckedDialog`. |
| `CodePathDialog.axaml(.cs)` | Edit Code: a build unit's code path. Inherits `RuleCheckedDialog`. |
| `FindDialog.axaml(.cs)` | View → Find (Ctrl+F): a search box with Search Entire System beside it, a hint, the list of items found (name, kind label, and the items holding it), and Close. The code-behind moves the list's selection with the arrow keys wherever the focus is, and picks the selected item on Enter or a double-click, closing with true; Close or Escape closes with false. |
| `MoveToComponentDialog.axaml(.cs)` | Move to Component…: a `RuleCheckedDialog` laid out like Find (search box, hint, the list of components found), with the refusal under the list, and Move and Cancel. The code-behind moves the list's selection with the arrow keys wherever the focus is, and Enter or a double-click runs Move. |
| `ShowHiddenDialog.axaml(.cs)` | View → Show Hidden: a search box over a multi-select list of the boxes hidden on the level shown, and Close. Picking boxes shows them right away (the code-behind hands the picked items to the view model once the list has handled the click). Not a `RuleCheckedDialog`: there's nothing to confirm. |
| `CodePathField.axaml(.cs)` | User control: the code path box with Browse file… and Browse folder…, used by the two dialogs above. |
| `ItemDetailsDialog.axaml(.cs)` | One dialog for ID, name and description, used for New system, Add component, Edit component, Add external system and Edit external system. |
| `SystemDetailsDialog.axaml(.cs)` | Edit System: ID, name and description, plus **Save code artifacts to...** (This machine only / This system's files (may highly increase Git repository size)) and, for This machine only, the folder with Browse…. Inherits `RuleCheckedDialog`. |
| `CodeArtifactsDialog.axaml(.cs)` | Edit → Code Artifacts on This Machine…: each system file, its folder, its size, whether it's open now and whether its system file is missing, with Delete…, and Close. Not a `RuleCheckedDialog`: there's nothing to confirm. |
| `CodeArtifactsCarryOverDialog.axaml(.cs)` | Asks Move / Delete / Leave / Cancel when a save moves code artifacts, naming both places; closes with a `CodeArtifactsCarryOver`, or null when cancelled. |
| `RegionDialog.axaml(.cs)` | Adds or edits a region or sub-region: ID, name, description, shape, solid or hollow, and color. Inherits `RuleCheckedDialog`. |
| `RegionColorDialog.axaml(.cs)` | Color…: a region's color. Inherits `RuleCheckedDialog`. |
| `MoveToRegionDialog.axaml(.cs)` | Move to Region…: a search box over the regions the selected items can go in, with the refusal under the list. |
| `RegionColorField.axaml(.cs)` | User control: the pastels to pick from, and the ring and brightness slider of `Avalonia.Controls.ColorPicker`. |
| `CodeEditorDialog.axaml(.cs)` | Edit → Code Editor…: picks this machine's code editor (Visual Studio Code, JetBrains Rider, Visual Studio or Other…) and, for Other…, the command with `{file}` and `{line}`. Inherits `RuleCheckedDialog`. |
| `ShortcutKeyConverter.cs` | The app's first value converter: turns a menu item's `ShortcutKey` into a key gesture with the platform's command key, used through its static `Instance` by the box menu's `InputGesture`. |
| `CodeLocationDialog.axaml(.cs)` | Sets the code location: path, keep on this machine or share, and which to use when there are both. |
| `RuleCheckedDialog.cs` | Base window for the rule-checked dialogs above: OK closes only if the view model's `Confirm()` works. |
| `MessageDialog.axaml(.cs)` | Shows an error message. |
| `ConfirmDialog.axaml(.cs)` | Asks the user to confirm something (for example, removing a component); Cancel is the default button. Closes with true when confirmed. |
| `UnsavedChangesDialog.axaml(.cs)` | Asks Save / Discard / Cancel (or Save / Cancel, with no Discard); closes with an `UnsavedChoice`. |
| `PlanDialog.axaml(.cs)` | Plan → New Plan… and Edit Plan…: ID, title, description and links; on New Plan…, Save to… (the plans folder, or a picked `.vap`). Inherits `RuleCheckedDialog`. |
| `OpenPlanDialog.axaml(.cs)` | Plan → Open Plan…: picks one of the folder's plans, then this machine's recent plans (with their paths), or the actual state; Browse… picks any `.vap`. |
| `PlanSystemDialog.axaml(.cs)` | Opening a `.vap` with no system open, or one that names another system: which system to open it with: the open one (if any), its own (with the path shown) or one picked. Closes once `Chosen` or `IsOpenSystemChosen` is set. |
| `PlanChangesPanel.axaml(.cs)` | Docked left while a plan is open: the plan's title, a hide button (`HideButton`) that hides the whole panel to a thin strip at the map's edge (`ShowStrip`, a button that brings it back), a collapse button (its text, `CollapseButtonText`, is Collapse or Expand), a three-way view mode choice beside it (Structured, Compact, Minimal: `StructuredModeButton`, `CompactModeButton`, `MinimalModeButton`), and the change tree (each line shows its path, when it has one); clicking an entry jumps to it, and its right-click menu has Revert Change. Under the tree it hosts `PlanCommentsList` (`CommentsListName`), which collapses on its own; while the tree is collapsed, the list docks right under the title and may grow (the `treeCollapsed` style class). |
| `PlanCommentsList.axaml(.cs)` | The comments list: a heading with the count (`HeadingName`) and its own collapse toggle (`CollapseButtonName`, reading Collapse or Expand), "No comments yet." with none, and a button per thread (`RowButtonName`) showing where, author, reply count and last replier; it scrolls on its own. |
| `PalettePanel.axaml(.cs)` | Docked above the map while a plan is open: the kinds of item the level shown can hold, to drag onto the map. |
| `PlanItemDetailsPanel.axaml(.cs)` | Docked right while a plan is open: the fields of a palette draft or a selected planned code item, package or flow step (a step's text, and a search box to pick the member a member use uses), with Apply and Core's refusal under them. |
| `CommentThreadView.axaml(.cs)` | User control: one open comment thread beside its marker, each note's author, when it was written, whether it was edited, and its text as Markdown (`MarkdownScrollViewer`, from Markdown.Avalonia.Tight), with Edit / Save / Cancel and Delete on the user's own notes, then a reply box and Reply. Binds to `CommentThreadViewModel`; built by `CommentLayer`. |
| `CommentDialog.axaml(.cs)` | Comment: asks for a comment's Markdown text. OK is off while the text is blank and isn't the default button, so Enter starts a new line. Binds to `CommentDialogViewModel`. |

Windows and dialogs take their view model in the constructor, so the project turns off Avalonia
warning `AVLN3001` (see the comment in `VizArchitect.App.Desktop.csproj`). Compiled bindings are on
by default (`AvaloniaUseCompiledBindingsByDefault`).

### UI text

`WindowText.cs`, `MapText.cs`, `DialogText.cs` and `ToastText.cs` hold every piece of text the
user sees as `const` strings. `ToastText` holds one format per kind of change for the toasts that
confirm it (`AddedFormat`, `RemovedFormat`, `GroupedFormat`, `JoinedGroupFormat`, …). XAML reads them with `{x:Static}`, and view models use them for titles and
messages. Open in Editor's text is in `MapText` (`OpenInEditor`, `OpenInEditorShortcutKey`,
`CodeEditorCannotStartFormat`, and the hint's `EditorHintTitle`, `EditorHintQuestion`,
`EditorHintConfirm`), the menu item in `WindowText.CodeEditor`, and the dialog's in `DialogText`
(`CodeEditorTitle`, `CodeEditorIntro`, the labels and hint, `CodeEditorCommandNeedsFile`, and each
known editor's name). The Diffs submenu's text is `WindowText.Diffs`, `WindowText.ShowOnlyDiffs`, `WindowText.PrimarilyNodes`, `WindowText.ShowRemoved`, `WindowText.ExpandDiffs`, `MapText.ShowConnectedNodes` and
`MapText.DiffsOnlyEmptyHint`. The box menu's `MapText.ExpandDiffsFromHere` and
`MapText.HideEverythingElse`. Comments' text is in `MapText` (`Comment`, `AgentAuthorFormat`,
`EditedFormat`, `NoteTimeFormat`, `Reply`, `ReplyHint`, `EditNote`, `SaveNote`, `CancelEditNote`,
`DeleteNote`) and `DialogText` (`CommentTitle`, `CommentHint`, and `DeleteThreadTitle`,
`DeleteThreadQuestion`, `DeleteThreadConfirm` for deleting a thread's first note). Cut and Paste's
text is `MapText.Cut` and `MapText.Paste`, and the unused package reference question's is in
`DialogText` (`RemoveUnusedReferenceTitle`, `RemoveUnusedReferenceQuestionFormat`,
`RemoveUnusedReferenceConfirm`).

### Map drawing (`Map/`)

- `MapCanvas.cs` is a single Avalonia `Control` that draws the current level's boxes (`Level`, a
  `MapLevelViewModel`) through one zoom-and-pan transform. A box that `IsCut` is drawn faded
  (`CutBoxOpacity`), with a dashed outline; the map's Ctrl+X, Ctrl+V and Esc key bindings are on
  the canvas. It selects a box when it's clicked or
  right-clicked (writing the level's `Selection`), runs `BoxOpenCommand` on a double-click (the
  press's `ClickCount`) with the `OpenWay` `OpenGesture` gives for it (Ctrl for a tab in front,
  Ctrl+Shift for a new window), opens a box in a tab behind on a middle-click, pans on a drag over empty space, moves a box on a drag that starts on it,
  zooms on the mouse wheel, and opens `MapMenu` or `BoxMenu` on a right-click, only when the level's
  `HasMenuItems` says the menu has items. Its selection part is the partial file
  `MapCanvas.Selection.cs`: CTRL+click adds or takes out the item under the pointer, CTRL+drag from
  empty space draws a selection rectangle (`SelectionArea`) that selects every shown box fully
  inside it (`BoxPlacements.BoxesInside`), and CTRL+SHIFT+drag adds them. Its dragging part is the
  partial file `MapCanvas.Dragging.cs`: dragging one of several selected boxes moves every shown
  selected box (`BoxPlacements.MoveAll`), a package inside a group's box moves freely so it can be
  dragged out (`DragFree`, with `ForgetFreeSpots` after), and on release it asks `PackageDrop` where
  the packages go and calls the level to move them into or out of a group; when it isn't a package
  drop, it asks `CodeMoveDrop` whether code items were dropped on another code box and calls the
  level's `DropCodeItems`. While a code item is dragged on a level whose `MovesCodeOnDrop` is true,
  the box it would move into gets the drop target look (`BoxLook.DropTarget`, a blue border),
  cleared on release. On a component's level, build units inside a component's box move freely too;
  past the drag threshold it calls `ComponentLevelViewModel.StartBuildUnitDrag`, and while dragging
  it asks `BuildUnitMoveDrop` which component they'd move into: that component's box gets the drop
  target look, or `BoxLook.NotAllowed` when `MoveVerdictFor` says Core would refuse, and the viewed
  component gets a frame inside the map's edge in the same look (`DrawViewedComponentDropFrame`).
  On release there it calls `DropBuildUnits`. It fills a box by its
  `Ownership`: `OwnedBoxFill` (a slightly darker blue, `#9DBCE6`, for the scope looked at),
  `OtherOwnedBoxFill` (light blue, `#B8D0EE`, for other build units and, on a code level, nodes
  at the edge from elsewhere in the same build unit) or `ExternalBoxFill` (gray,
  `#E2E2E2`), and, while a box is expanded, keeps that fill only in its header
  (`HeaderSpotOf`, with a thin line in the border color along its bottom) and uses `ExpandedBoxFill` (transparent) below it (`ContentFillOf`), so the map
  shows through behind its children; the looks only change the border. All four are public static
  fields. It draws boxes
  inside expanded ones, a «kind» label above a code box's name, types square-cornered and members as
  pills, the +/− toggle (a click on it expands or collapses), and, in the partial file
  `MapCanvas.Status.cs`, a build unit's status line and its "code not found" and "new" badges. In
  the partial file `MapCanvas.Folds.cs` it draws a folded box's label lines after every box
  (`DrawLabelLines`): each level's plan fill, kind label and name, status marks, +/− toggle and
  look, indented one step per level; it shows no hover icons on them. Dragging a label line drags
  the whole folded box. While a palette entry is dragged over a folded box, it highlights the label
  line of the level the drop would land in (`ShowDropTargetAt` and `DropTargetKey`, from
  `OnDragOver`; `ClearDropTarget`, from `OnDragLeave` and `OnDrop`). A
  type box shows its base types ("inherits …; implements …") on one line under its name, open or
  closed, also shown in the box's tooltip, and `NestedBoxLayout.HeaderHeightOf` gives an open type
  box with base types a taller header. A box is the usual size (`BoxPlacements.BoxSize`) or
  bigger, so each line of its text (kind label, name, base types, status) fits whole: the canvas
  measures them (`ClosedSizeOf`) and hands that to `BoxPlacements` and `NestedBoxLayout` through
  `LevelScreenState`; an expanded box is at least as wide as its own text
  (`StatusTextOf`, `BaseTypesTextOf`, `BaseTypesSpotOf`, `BadgesOf`, `KindLabelOf`, `NameWidthOf`, `ShapeOf` and `ToggleSpotOf` are there for the UI
  tests). Any box can be dragged: a top box anywhere, a box inside an expanded box within that
  box. While the level is busy (`IsBusy`), it ignores everything but pan and zoom: a left press
  anywhere pans, and palette drops are refused.
  It keeps a
  `LevelScreenState` per level in a weak table: switching to a deeper level resets that level's
  view, switching to a shallower one restores it. `CopyLayoutFrom(source, sameLevelIn)` takes each
  level's box positions from another window's canvas, for a window just opened from it; the two are
  separate from then on. `LaidOutBoxes` and `Viewport` are the current
  level's; the UI tests use both. Its link part is the partial file `MapCanvas.Links.cs`: it shows
  a hovered box's source point icons (with a tooltip naming each), draws lines (the lines to
  and from the selected box, or a box inside it, in the selection color, on top) and the
  linking arrow, shows the target and not-allowed looks, selects a line on a click near it, opens
  `LineMenu` on a right-click near it, and cancels linking on Escape, a right-click, losing focus
  or the window being deactivated. `DrawnLines`, `ShownIcons`, `IsLinking`, `ArrowEnd`, `LookOf`, `LineLookOf`,
  `FillOf(boxKey)` and `ShownReason` are there for the UI tests. On a method flow (the partial file
  `MapCanvas.Flows.cs`) it draws decisions as diamonds, loops as hexagons, exits as circles, try
  blocks with a doubled border, and class boxes as light frames labeled in their header; branch
  lines carry their branch's label, and an arrow back is a dashed line. Every copy of the selected
  node gets the highlight look (`BoxLook.Highlighted`, a purple border). Dragging a step moves its
  box on screen only; on release over another node it asks the level to move the step
  (`MethodFlowLevelViewModel.MoveStep`).
- `MapCanvas.Regions.cs` (partial file) draws regions and their names, and `MapCanvas.RegionHandles.cs`
  resizes, turns and moves the borders of the selected one.
- `RegionGeometry.cs` turns points and measures shapes, `RegionOutline.cs` is a region's edge on the map
  (with its middle, or cut as a slice), `ConvexPolygon.cs` and `PolygonSides.cs` measure spots
  against it (several sides at a time, since a drag lays regions out again every frame), `RegionLayout.cs` fits a region's name, nodes, nested regions and
  sub-regions in it, `OnionLayout.cs` sizes the layers of an onion so they share edges,
  `RegionSlicer.cs` cuts a region into sub-regions, `RegionSpots.cs` keeps every region's outline on the
  level for `BoxPlacements`, `RegionHandles.cs` finds and drags edges and the anchor, `RegionDrop.cs`
  says what a dragged box or region would go in, `RegionPlaces.cs` turns where one is dropped into what's
  saved, and `RegionTones.cs` works out the fill, border and text colors. All plain classes, unit tested.
- `MapCanvas.Comments.cs` (partial file) draws the comment markers while a plan is open: a circle
  with a comment mark and a count, at a fixed size whatever the zoom, on each item with threads,
  and one in the top-right corner for the level's inside threads. A click on one opens or closes
  its threads (`CommentThreadsViewModel.Toggle`, given the marker's thread IDs); a marker is drawn
  open, and its shown threads highlight their other drawn boxes, while
  `CommentThreadsViewModel.ShownThreadIdsOf` gives any (the whole marker, or threads opened alone
  from the comments list). `CommentLayer` shows the same threads. Centering on the selection
  (`CenterOnSelectedBox`) counts selected lines by their label's spot. It raises `CommentsMoved` (posted after drawing) when markers may have moved, and
  gives `CommentMarkers` and `ScreenSpotOf(marker)` for the layer and the UI tests.
- `CommentMarkerLayout.cs` places a level's markers: `Place(matches, insideThreadIds, boxSpots,
  drawnLines, shownArea)` puts one per thread on its top-left drawn item (a box's top-right corner,
  or a line's label spot, named by `AnchorKeyOf(line)`), threads on the same item sharing one, and
  one for every inside thread at `InsideAnchorKey`. A plain class with no screen state. Unit tested.
- `CommentMarker.cs` is one marker: its anchor key, its center in map units and its thread IDs
  (`Count`).
- `CommentLayer.cs` is a `Canvas` over the map (in `SystemMapView`) that holds the open threads, a
  `CommentThreadView` per thread, one under another just right of its marker (left of it for the
  corner marker). It follows `MapCanvas.CommentsMoved`, so it keeps up with pans, zooms and markers
  opening, closing and moving.
- `FlowTreeLayout.cs` lays out a method flow as a tree by its nodes' paths: a node's steps side by
  side past it in code order, the node centered on them (in a row below it top to bottom, in a
  column right of it left to right), and a class frame's bounds around its members
  (`FrameAround`). `BoxPlacements.SyncFlow` places a flow's boxes with it.
- `LinkGeometry.cs` works out icon spots, line ends and label spots for several links between the
  same boxes (a line to a region ends on its outline), side by side whichever way each runs (`SideBySide`, giving a `SideBySideLine`: a
  line from the pair's second box to its first has its side offset flipped and its label share
  measured from the first box, so lines each way don't land on each other), self-loops (`SelfLoop`, for a line from a box back to itself), arrowheads, label
  spots and whether a point is near a line. Lines are labeled "pattern (n)" when they stand for
  several links; a plain rolled-up line (no pattern can join its boxes, so an empty label) has no
  label or count and the open arrowhead. A line with `MapLineViewModel.HasWarning` (mismatched, or
  missing a reference) gets a warning marker either way. A line's arrowhead is two strokes,
  or a hollow (closed, white-filled) triangle, as UML draws inheritance, when its `MapLineViewModel.ArrowHead` (from its pattern, through
  `CodeLineDto.ArrowHead`) is `ArrowHeadStyle.Hollow`. `LineEnds`, `ArrowHead`,
  `DrawnLine`, `ShownIcon`, `BoxLook` and `LineLook` are its small value types.
- `LinkGesture.cs` tells a drag from a click when linking, and a pan from an activation
  (`LinkGestureResult`, `LinkGestureStep`).
- `PackageDrop.cs` works out what a released drag means for package groups:
  `TargetOf(dragged, releasePoint, placements, boxes)` gives a `PackageDropTarget` (the group box
  the packages join, or a null `GroupKey` to take them out of their group), or null when the drag
  isn't only packages or changes no group. It takes the level's shown boxes to find the group each
  package is shown in. Unit tested.
- `CodeMoveDrop.cs` works out what a released drag means for a code move:
  `TargetOf(dragged, releasePoint, placements, boxes)` gives the key of the smallest code box under
  the pointer that the dragged code items move into, or null when a dragged box isn't a code
  item's, or for empty space, a folded box's label line, or the box every item is already in.
  Unit tested.
- `BuildUnitMoveDrop.cs` works out what a drag of build units means where the pointer is:
  `TargetOf(dragged, buildUnits, point, placements, boxes, viewedComponentId)` gives the ID of the
  component they move into (the smallest component box under the pointer, or the viewed component
  on empty space), or null when a dragged box isn't a build unit, the pointer is on another box or a
  label line, or every build unit is already in that component. Unit tested.
- `BoxFolding.cs` works out which expanded boxes fold into their only shown child:
  `FoldedKeys(boxes, lineEndKeys)` gives the keys of every box that's expanded with exactly one
  shown child, where that child is expanded with something shown inside, neither is a package
  group, and neither is a drawn line's end. Unit tested.
- `IntegrationIcons.cs` draws each `IntegrationIcon`: package, arrow, call, inherits and implements.
- `LevelScreenState.cs` holds one level's `BoxPlacements` and `MapViewport`.
- `MapViewport.cs` holds zoom (0.005 to 4) and pan (`CenterOn` pans a map point to the middle of the view, for View → Find), and turns screen points into map points and
  back. `FitTo` zooms (never past the starting zoom) and pans so a rectangle of the map is centred
  in view with a margin, for View → Fit to View.
- `BoxPlacements.cs` keeps each box's position while the system is open. It keeps saved regions where
  they are and lays the rest out around them, and keeps the room of hidden onion layers
  (`MapLevelViewModel.HiddenLayers`). On a box list change
  (with the folded keys, `Sync(boxes, foldedKeys)`) it keeps known keys' spots, gives a box with a `PreviousKey` that key's spot, puts the first new box
  after a right-click at that spot, and uses `GroupLayout` for boxes with no spot (every box, when
  a system opens), not by their links but by where they are: the boxes in the scope looked at
  (`MapBoxViewModel.Distance` is `InScope`) are one group, laid out first; then each build unit
  (or package) outside the scope is a group of its own (`MapBoxViewModel.LayoutGroupKey`), nearest
  the scope first by `ScopeDistance` (elsewhere in the same build unit, another build unit of the
  component, another component, outside the system) and then by key. `ScopeGap` (three times
  `GroupGap`) follows the scope's group, and `GroupGap` each group after. Top to bottom
  (`Orientation` `TopToBottom`, the default) the groups go down the map; left to right
  (`LeftToRight`) they go across it. Changing `Orientation` forgets every spot, so the level is laid out again; the
  canvas sets it from its `LayoutOrientation` (bound to `SystemMapViewModel.LayoutOrientation`)
  before each sync, so each level is laid out again the next time it's shown. `Clear` forgets every spot,
  for View → Reset Layout. A top box that leaves the list (such as one the user hid) keeps its spot
  for if it comes back, so showing it again doesn't move anything. It keeps spots for top boxes and places the boxes inside expanded
  ones from them, keyed by their own full keys, with `NestedBoxLayout.cs`, which keeps each child's
  spot as an offset inside its box's content area (kept when siblings change, when the box is
  collapsed and expanded again, and when it moves), lays out only children with no spot yet, as
  one group with `GroupLayout` in the same orientation, below the placed ones, and sizes the box around them, with `Padding` between the box's header and its contents as at
  its sides and bottom. With `UseFolds(foldedKeys)`, it lays out each run of folded boxes
  (`FoldedChain`, top to last) as one box: the last level's spot is the whole box and holds its
  children; each level above it gets its label line (`LabelLineHeight` high, indented
  `LabelIndent` per level) as its spot; `HeaderHeightOf` gives the folded header, one label line
  per level. `Move` moves a top box
  anywhere, or a child within its box: never above or left of the content area, and the box (and
  the boxes holding it) grow to fit. `Clear` forgets children's spots too. The canvas syncs it once, the next time positions are read, because the map view
  model rebuilds the box list by clearing and refilling it. `BoxesInside(area)` gives the top and
  nested boxes fully inside a rectangle, for the selection rectangle; `MoveAll(keys, delta)` moves
  several boxes at once; `Move` (and so `MoveAll`) moves a folded level's whole box, by its
  chain's top; `IsLabelLine(key)` and `FoldedChainOf(key)` tell a label line spot from a box spot; `DragFree(keys, delta)` moves boxes without keeping them inside their
  box, so a package can be dragged out of its group's box, and `ForgetFreeSpots` drops those free
  spots after the drop.
- `GroupLayout.cs` places boxes group by group (`LayoutGroup`: its `LayoutBox`es in order and the
  gap before it) so none overlap. Top to bottom a group spreads its boxes in rows and the groups go
  down the map; left to right a group stacks them in columns and the groups go across it. A
  group's rows (or columns) hold about the square root of its box count, so a big group stays
  roughly square, with `BoxSpacing` between boxes and between rows or columns.

- `OpenGesture.cs` says which way a click opens a place, as a browser opens a link
  (`WayOf(button, modifiers, clickCount, opensOnSingleClick)`): a middle-click in a tab behind, the
  command key with the opening click in a tab in front, the command key with Shift in a new window.
  Unit tested.
- `TabStripLayout.cs` places a tab bar's tabs, close buttons and + as a browser does: side by side
  from the left, as wide as they can be up to a most, narrowing as more open, down to a least. Unit tested.
- `TabDropSpot.cs` says where a tab dragged along a bar goes: before the tab under the pointer over
  its first half, after it over its second half. Unit tested.
- `TabDetachRule.cs` says when a tab dragged off its bar comes away as a window of its own: once
  the pointer is about 5 mm from the bar (`DetachMillimetres`). Unit tested.
- `TabSlide.cs` (`TabSlide<TTab>`) eases each tab a step at a time toward its new spot while tabs
  slide aside for one being dragged, instead of jumping there; `MapTabBar` steps it every 16 ms. Unit tested.

Boxes are laid out automatically the first time a level is shown. After that they stay where they
are or where the user drags them, while the system stays open. Only regions' positions are saved, through Core.
- Under a plan, `MapCanvas` fills boxes and colors lines by their `PlanLook` (green new, red
  removed, yellow changed; darker in scope, lighter outside it; on the border for external systems
  and packages), adds a "⚠ Plan" badge with the problem as its tooltip on a flagged box, and takes a
  palette item dropped on the map (`DropPaletteItem`).

## View Models (`ViewModels/`)

All built on CommunityToolkit.Mvvm (`ObservableObject`, `[ObservableProperty]`,
`[RelayCommand]`), an external package.

### Main window and map

| Class | Purpose |
|---|---|
| `AppSessionViewModel` | What every window shares, one for the app: the open system, the window title (with `* ` while there's unsaved work, the same on every window), the File menu commands, Edit → Refresh All Code and Edit System Code Location (`EditSystemCodeLocationCommand`, disabled with no system open), and the windows themselves (`Primary`, the first, and `Windows`). New, Open, Save and the editing commands wait while code is generating. Edit → Code Editor… (`PickCodeEditorCommand`) runs its `CodeEditorPicker`, with or without a system open. Takes `ISystemSessions`, `IDialogService`, `IMachineSettings`, `ICodeEditorLauncher` and `IToastService` for the primary window, plus factories that make each later window's own `IDialogService` and `IToastService`, and builds the `CodeEditorPicker` and the `CodeEditorOpener` whose `Open` it hands to each window's `SystemMapViewModel`. Holds `SaveOpenSystem()`, which asks for a usable folder on the first save, asks move / delete / leave when `IOpenSystem.PendingCodeArtifactsMove` says the old place holds code artifacts, and shows save errors. Edit → Code Artifacts on This Machine… (`ShowCodeArtifactsCommand`) shows a `CodeArtifactsDialogViewModel`, with or without a system open. When a system is created or opened (`Show`), it first closes every secondary window, makes one `SharedCodeCut` for the system, and hands the system to every window (`MainWindowViewModel.ShowSystem`), whose map starts with one tab; then it closes the old open system (`IOpenSystem.Close`, which lets go of its edit lock); `CloseOpenSystem()` does the same when the primary window closes. Windows: `OpenWindow(from, place, arrival)` opens a window on a place, copying `from`'s view (`ViewStateCopy` / `ApplyViewState`) and its shown tab's history, and raises `WindowOpened`; `SplitToNewWindow(tab, from)` moves a tab to a new window of its own; `JoinTab(tab, from, to, index)` moves a tab to another window's bar (`SystemMapViewModel.TakeIn`); `CloseWindow` closes a secondary window, never asking, and raises `WindowClosed`; a secondary window left with no tabs closes. `IsReadOnly` (the map's), `LockBannerText` ("Read only: … is editing this system (since …).") and `IsTakeOverShown` drive the read-only banner; `TakeOverCommand` confirms, then calls `TakeOverEditLock`. The editing commands are off while read only. Takes an optional start-up file (the first argument the app was started with, from `App.CreateMainWindow`) and opens it with `OpenStartupFile`, which `MainWindow` calls when it opens: a system file as File → Open… would (sharing its open and error handling), or a `.vap` plan file through `OpenPlanFile`. File → Open… (`OpenFileCommand`) picks a `.vas` or `.vap` (`PickSystemOrPlanFileToOpen`) and opens a system file as before (asking about unsaved work after the pick), a plan file through `OpenPlanFile`, and refuses anything else (`DialogText.NotSystemOrPlanFileFormat`). `OpenPlanFile` serves File → Open…, the start-up file and a handed-over file: it reads the plan file (`ISystemSessions.PlanFileOf`); if the open system is the one the plan names (`IOpenSystem.IsSystemOf`) it opens the plan over it after `ConfirmSwitchPlan`; otherwise it asks with `PlanSystemDialogViewModel`: the open system means `ConfirmSwitchPlan` then the plan; another system means `ConfirmLeave`, open that system, then the plan (`IOpenSystem.OpenPlanFile`). File → Save As… (`SavePlanAsCommand`) picks a `.vap` (`PickPlanFileToSave`) and calls `IOpenSystem.SavePlanAs`. Takes an optional `IRunningApp`: a plan file another launch hands over raises `BringToFrontRequested` (which `MainWindow` answers by activating the window) and opens through `OpenPlanFile`, as File → Open… does; one handed over while a system is opening or code is generating waits until that's done. While a system opens (File → Open… or the start-up file), `IsOpening` is true and `OpeningText` reads "Opening {system name}…", with the name from `ISystemSessions.SystemNameIn`. Confirms every change with a toast: on each `Changed` with a summary it shows `ToastWording.TextOf(summary)` in the window that last started a write (`NoteWriteStarted`, from `MapActivity.WriteStarted`), and on `FolderChanged` one reload toast (`ToastWording.ReloadedText`) in the active window (`NoteActivated`), through that window's `IToastService`. |
| `MainWindowViewModel` | One window: `Session` (the `AppSessionViewModel`), `IsPrimary` (true only for the first window, the only one showing File and Edit), and `Map`, its own `SystemMapViewModel`, made by `ShowSystem(openSystem, openInEditor, backgroundRunner, codeCut)`. Its View menu: Group Code by Folder (`GroupByFolderCommand`, checked by `IsGroupedByFolder`, the window's `Map.Grouping`), Show External Packages (`ShowExternalPackagesCommand`, checked by `IsShowingExternalPackages`) Show Platform Libraries (`ShowPlatformLibrariesCommand`, checked by `IsShowingPlatformLibraries`) and Show Other Build Units (`ShowOtherBuildUnitsCommand`, checked by `IsShowingOtherBuildUnits`), Show Only Diffs (`ToggleDiffsOnlyCommand`, checked by `IsDiffsOnly`, raised when the map's `IsDiffsOnly` changes) Primarily Nodes (`TogglePrimarilyNodesCommand`, checked by `IsPrimarilyNodes`) and Show Removed (`ToggleShowRemovedCommand`, checked by `IsShowingRemoved`) in the Diffs submenu (visible by `Session.IsPlanOpen`), the Line Labels submenu, built from the map's `LineLabelsMenu`, View → Layout (`LayOutTopToBottomCommand` and `LayOutLeftToRightCommand`, checked by `IsLayingOutTopToBottom` and `IsLayingOutLeftToRight`, which set `Map.LayoutOrientation` after confirming, like Reset Layout, since every level is laid out again; picking the orientation already used asks nothing), View → Find (`FindCommand`, Ctrl+F, which opens `FindDialogViewModel` from the level shown and calls `Map.JumpTo` with the item picked and the way it was opened), View → Fit to View and Reset Layout (`FitToViewCommand`, `ResetLayoutCommand`, which ask the level shown, disabled with no system open; Reset Layout confirms first), and Add New Window (`AddNewWindowCommand`). Its tab commands: `ShowTabCommand`, `NewTabCommand` (Ctrl+T: the one selected box, or the place shown), `AddTabCommand` (the + button), `CloseTabCommand` (Ctrl+W, Ctrl+F4), `CloseOtherTabsCommand`, `NewWindowCommand` (Ctrl+Shift+N), `SplitTabCommand` (`Session.SplitToNewWindow`) and `CloseWindowCommand` (Ctrl+Shift+W: the primary's asks about unsaved work and exits, as its X does). The primary's tabs keep their last tab (`MapTabsViewModel.KeepsLastTab`). `NoteActivated` tells the session it's the active window, and its map's `MapActivity.WriteStarted` tells it which window last wrote. Each window's view state is its own and never saved. |
| `RegionLevelViewModel` | An opened region's level: what's placed in it, as a `CodeLevelViewModel` over the region's box. |
| `RegionMenu`, `NodeMenus` | A region's own menu (rename, edit, color, nest, divide, surround, remove…), and the entries every node's menu shares, such as Move to Region… |
| `RegionMoves` | Moves nodes and regions into, out of and around regions: asks Core what would be dropped, confirms, then writes. |
| `ToastWording` | Words the toast that confirms a change from its `ChangeSummaryDto`: one sentence saying what it did (from `ToastText`), ending with the plan's title when it went into a plan. Unit tested. |
| `SystemMapViewModel` | One window's map of the open system. What's on every level: status bar text, the Edit system and set code location commands (both run from the Edit menu), `ShowsNoCodeArtifactsHint` (the hint above the map while a This machine only system with build units has no code artifacts here) and `IsNoCodeArtifactsRefreshShown` (its Refresh All Code button, not while read only), `Breadcrumbs` (World, the system, then the component shown), the window's tabs (`Tabs`, a `MapTabsViewModel`), its `Navigator` (a `MapNavigator`), and the current `Level` (the active tab's), which starts at the System level. `ShowTab(tab)` shows a tab, leaving the place shown with its selection and view; `OpenTab(place, isInFront, arrival)` opens a place in a new tab after the shown one, starting from a copy of its history; `StartFrom(source, place, arrival)` starts a new window's map on a place from another window's; `TakeIn(source, tab, index)` puts a tab dragged from another window on this bar, copying its history onto this window's own level objects. `LevelFor(place)` finds or makes this window's level object for a `MapPlace`, and `PlaceOf(level)` names a level's place. `ViewStateCopy()` and `ApplyViewState(state)` copy the window's View choices, each kept level's `LevelViewState`, and the plan changes panel's width, collapsed and hidden state (a `MapViewState`) to a new window. `Grouping` is the window's own grouping (View → Group Code by Folder), starting at `SystemDto.StartingGrouping` and passed in each code request; never saved. `GoToWorldCommand` shows the world level; `OpenComponent` shows a component's level (cached per component, re-keyed on an ID change, dropped on remove); `GoToSystemLevelCommand` goes back. `OpenCode` shows a code level (one `CodeLevelViewModel` per scope visited; a component's context box opens that component's level), and the breadcrumbs grow with its path. `OpenFlowLevel` shows a member's method flow (one `MethodFlowLevelViewModel` per member visited), its breadcrumbs ending with the member. `JumpTo(item)` shows the level an item View → Find turned up is a box on (the system level, a component's, or a code level) and has it select and center that box. It takes an `openInEditor` delegate (`Func<CodeSpotDto, Task>`) and passes it to the code and component levels, as it does `generateCode` and `openCode`. `GenerateCode` and `RefreshAllCode` run generation with `IsGenerating` set, passing `GenerationProgress` (a `GenerationProgressViewModel`, cleared before and after each run) as the run's progress, and show any problems in one message. `ShowsPlatformLibraries`, `ShowsExternalPackages` and `ShowsOtherBuildUnits` are screen state every code-showing level reads (as a `CodeShowOptions`); the component level doesn't pass `ShowsOtherBuildUnits`, since it always shows its build units. `LabelToggles` (one `LabelToggleViewModel` per pattern from `IOpenSystem.IntegrationPatterns`) set `HiddenLabelPatterns`; `HideAllLabelsCommand` and `ShowAllLabelsCommand` switch them all, and `LineLabelsMenu` lists those two (`LineLabelsActionViewModel`) before the toggles, every entry an `ILineLabelsEntry`; which the map view binds to `MapCanvas.HiddenLabels`. A grouping change closes levels below a build unit. `IsReadOnly` is `!IOpenSystem.CanEdit`, re-read on every `Changed`; Edit system and set code location are off while read only. A reload after another app saved arrives as `Changed`, so levels reload, keeping positions by box key, and a level whose item is gone is closed for the nearest one above. `Activity` is the `MapActivity`; setting `Level` hides the old level and shows the new one; dropping a level calls its `Close()`, and `Close()` closes every kept level when the system closes. `IsDiffsOnly` is screen state set on every kept level, and on each new one with its `TurnOffDiffsOnly` callback; `ToggleDiffsOnly` flips it and `TurnOffDiffsOnly` clears it (also when `OpenPlanId` becomes null on `Changed`, and when a level's Show All Hidden asks). `IsPrimarilyNodes` (starts off, flipped by `TogglePrimarilyNodes`) and `IsShowingRemoved` (starts on, flipped by `ToggleShowRemoved`, turned on by `TurnOnShowRemoved`, which each level's Show All Hidden calls) are screen state set on every kept level and on each new one, copied in `MapViewState`, and left alone when the plan closes. `Cut` (a `CodeCut`, or null) is the code item cut in any window, read from the `SharedCodeCut` the session hands every window's map, in the partial file `SystemMapViewModel.CodeMoves.cs`: `CutCode` sets it, and it's cleared by `ClearCutCommand` (Esc in any window, enabled only while something is cut, so Esc still stops linking), a paste, or the plan closing; each level's `CutNode` marks that box, and the boxes inside it, `IsCut`. `CutSelectedCommand` (Ctrl+X) and `PasteCutCommand` (Ctrl+V, enabled only while something is cut) run the code level's `CutCommand` and `PasteCommand`, since the map's key bindings can't reach a code level's commands. |
| `SharedCodeCut` | The one code item cut for a move (`Cut`, a `CodeCut`), shared by every window of the open system: made by `AppSessionViewModel` once per system shown and passed through `MainWindowViewModel.ShowSystem` into every window's `SystemMapViewModel`. `Start` cuts an item and works out where it may go (`Targets`, from `IOpenSystem.CodeMoveTargetsFor`) in the background; `Clear` ends the cut. It follows the open system's `Changed` itself: the plan closing clears the cut, and any other change works out the targets again. Screen state, never saved. |
| `MapTabsViewModel` | A window's tabs, in bar order (`Tabs`), and the one shown (`Active`). `OpenTab` opens one right after the shown one, in front or behind; `FindOpen` finds the tab showing a level; `Close` shows the right neighbour (or the left one at the end); `CloseOthers`; `Move` reorders; `TakeOut` and `Insert` move a tab, with its history, to another window. `KeepsLastTab` (true for the primary) keeps the last tab; `CanTakeOut` is false for that tab. `Emptied` is raised when the last tab closes, so the window closes. |
| `MapTabViewModel` | One tab: its own `History` (a `NavigationHistory`), its `Current` place, and an arrival to run the first time it shows (such as select and center a box). `CopyHistory()` gives a new tab opened from it its Back. The map's Back and Forward move through the shown tab's history. `NavigationHistory` holds the places visited (`HistoryPlace`: the window's level object, its name, the selected box's key and its view); `CopyFor` copies them onto another window's level objects when a tab moves. |
| `MapNavigator` | One per window's map: opens a `MapPlace` the `OpenWay` asked for (`Open`), in the tab shown, a new tab in front or behind, or a new window (through `OpenNewWindow`, set by the window). A new tab on a place a tab of the window already shows switches to that tab. `OpenSelectedOrCurrent` (Ctrl+T, Ctrl+Shift+N) opens the one selected box's place, or the place shown; `OpenCurrent` (the + button, Add New Window) opens the place shown. |
| `MapPlace` / `MapPlaceKind` | A level named without pointing at the level object that shows it: the world, the system, a component, a code scope or a member's flow. How a tab, or a level's view state, moves from one window to another, since each window has its own level objects. |
| `OpenWay` / `BoxOpenRequest` | Where a place opens: in place, a new tab behind, a new tab in front, or a new window; `BoxOpenRequest` is a box with its way, for a level's open command. |
| `MapViewState` / `LevelViewState` | What a new window copies from the one it came from (screen state, never saved): `MapViewState` holds the View choices, the grouping, line labels hidden, each kept level's `LevelViewState` by place, and the plan changes panel's width, collapsed and hidden state and the change list view mode; `LevelViewState` holds a level's hidden and shown-by-hand boxes, expanded and collapsed boxes, hidden and brought-back connections, and a flow's collapsed paths. |
| `GenerationProgressViewModel` | The busy overlay's progress while code generates: `OverallText` (how many of the run's build units are done out of its total) and `Lines`, a `BuildUnitProgressLineViewModel` per build unit being read (added on its first report, removed on `Finished`, in the order reads started), each with `BuildUnitText`, `StageText` ("Reading method flows · member 120 of 996", or the stage alone at its start, or "Loading project…"), `MemberText` and `HasMember`. It's the run's `IProgress<GenerationProgressDto>`: `Report` is safe from any thread, gathers reports, and posts at most one update to the UI thread's `SynchronizationContext` at a time, applying every report since the last (or updates right away with none); `Clear()` empties it. |
| `MapLevelViewModel` | Base for a map level: `Boxes`, `Lines`, `FoldsBoxes` (false; true on `CodeLevelViewModel` and `ComponentLevelViewModel`: the map folds boxes on this level), `Selection` (the level's one `MapSelection` of boxes and lines), `IsConnectedToSelection(line)`, `MapMenuItems`, `BoxMenuItems`, `LineMenuItems`, `SelectionMenuItems` (the box menu with several items selected: only the actions that apply to all of them), `HasMenuItems(menu)` (an empty menu isn't opened), `EmptyHint`, `IsEmpty`, `Depth`, `OpenBoxCommand`, `RemoveSelectedCommand` (Delete, Backspace and the menu's Remove: one item runs the level's `RemoveOneCommand`, which asks first as before; several go through `IOpenSystem.RemoveItems` without asking, each named by the level's `RemoveRefOf(box)`; offered only when every selected item can be removed), and linking: `Linking`, `SourcePointsOf`, `StartLinking`, `FinishLinkingOn`, `FinishLinkingInEmptySpace`, `CancelLinking`, and `RemoveIntegrationCommand` (Remove link, no question). The linking and link-removing commands are shared here: each linking level overrides `LinkEndOf(box)` and `AddItemForLink()`, which adds an item on empty space and returns its `LinkEndRef`. Hiding: `IsDiffsOnly`; `ReplaceBoxes` also hides boxes whose `DiffMarks` answer for the current Primarily Nodes and Show Removed settings is outside, while it's on, apart from `shownByHand`; while `IsShowingRemoved` is off it hides removed boxes (`MapBoxViewModel.IsRemoved`), apart from `shownRemovedByHand`, and `ReplaceLines` wholly removed lines (`MapLineViewModel.IsWhollyRemoved`) unless an end was brought back; `HiddenBoxes` lists Hide's boxes, then the ones Diffs Only and Show Removed hid; `Show` and Show Connected Nodes add a box to the set of each one that hid it; Show All Hidden also turns Diffs Only off and Show Removed on through `TurnOffDiffsOnly`; `ShowConnectedNodesCommand` (in the box menu right after Hide, added by `BoxMenuItems` only while the box has a hidden neighbor) brings back the hidden far ends of the box's lines (`allLines`, kept by `ReplaceLines`) and, while connections are hidden, those lines (`connectionsShownBetween`); `ShownEmptyHint` says "Nothing in this plan changes here." when Diffs Only hid every box. `HiddenBoxes`, `HideCommand` (box menu Hide, via the protected `HideMenuItem()`, and Ctrl+H), `ExpandDiffsCommand` (View → Diffs → Expand Diffs) and `ExpandDiffsFromHereCommand` (box menu, from `DiffMenuItems()`, starting from each box's `BoxRefOf`) read `CodeMapFor` with the level's `MapRequest()` and `OpenDiffs`, keep the opened boxes `DiffOpenings.KeptOf` finds shown with something shown inside after bringing back the hidden boxes Core names in `CallStack` (`HiddenCallStack.BroughtBack`, applied to the hiding sets by `ApplyBroughtBack`) (`LevelHiding.IsHidden`, from a copy of the hiding sets taken before the read), add them to the expanded boxes, apply the map (`BoxesOf`, `ApplyMap`) or reload when some were dropped, and raise `ViewRequested` with `FitToView`; `OpensDiffs` (false; true on the component and code levels) greys out Expand Diffs elsewhere. `HideEverythingElseCommand` (from `HideEverythingElseMenuItems()`) puts the boxes `EverythingElse.BoxesToHide` names into Hide's list. Both act on the shown selected boxes that are `MapBoxViewModel.IsSystemCode`, `Show(boxes)`, `ShowHiddenCommand` (opens `ShowHiddenDialogViewModel`) and `ShowAllHiddenCommand`; `HideAllConnectionsCommand` (Ctrl+') and `ShowAllConnectionsCommand` set whether the level's lines are hidden, and `ShowConnectionsToCommand` / `ShowConnectionsFromCommand` (the box menu's `ShowConnectionsToMenuItem()` / `ShowConnectionsFromMenuItem()`, enabled while hidden) bring back the lines ending at, or starting from, the selected box or a box inside it; `ReplaceLines` leaves out the rest; `OpenInEditorCommand` (Ctrl+G, and the box menu's Open in Editor from `OpenInEditorMenuItems()`, which yields it only while the command can run) opens the selected box's `Spot` through the `openInEditor` delegate given to the second protected constructor; it isn't tied to `CanEdit()`, so it works read only; `FindScope` (null for the world and system levels, the component for a component's level, the scope for a code level) is the level View → Find searches from, and `SelectAndCenter(key)` selects a box (showing it first if hidden) and raises `ViewRequested` with `CenterOnSelectedBox`; `ReplaceBoxes` leaves hidden boxes and the boxes inside them out, and `ReplaceLines` leaves out every line to any of them. Hidden boxes are kept per level, by box key, while the system is open, and never saved. `LinkCountLines` lists links by pattern for remove questions, and `LineFor(IntegrationDto)` builds a link's line. Levels show dialogs through the protected `Dialogs`. Subscribes to `IOpenSystem.Changed` and reloads its boxes from `Current`. `IsReadOnly` (another app holds the edit lock) turns off every command that changes the system through the protected `CanEdit()` each level's edit commands check, and makes `SourcePointsOf` empty, so no hover icons and no linking; levels give their items' points by overriding `ItemSourcePointsOf`. `IsShown` (a hidden level only marks itself out of date on `Changed`, and reloads when shown again), `IsBusy` (mirrors `Activity.IsBusy`; `CanEdit()` and the other commands check it), `Close()` (stops listening), and an async reload (`ReloadAsync`) whose result is dropped if a newer one started. `Comments` (the level's `CommentThreadsViewModel`), `ThreadView` (the `ThreadViewRef` each level gives for what it shows), `TargetOf(box)` / `TargetOf(line)` (a drawn item's `NoteTargetRef`, or null), Comment in each menu through `CommentMenu`, and `ReloadComments()`, which `SystemMapViewModel` calls on every kept level on `NotesChanged`. `Reveal(thread)` (from the comments list) shows hidden target boxes (`PlanItemRefs.BoxKeyOf`), then, on `ThreadRevealed`, selects the drawn targets and raises `ViewRequested` with `CenterOnSelectedBox`; an inside thread selects nothing. |
| `CommentMenu` | A level's Comment menu items, only while a plan is open: `WithSelectionItem(items)` (on the selected boxes and lines) and `WithInsideItem(items)` (on empty space, inside the level shown). Comment asks for the text through `IDialogService.AskComment`, then calls `IOpenSystem.StartThread`. Doesn't check `CanEdit()`, so it works while read only. A method flow's lines take no comments. |
| `CommentThreadsViewModel` | A level's threads: `Threads` (each a `ThreadMatch`), `Inside` (the inside threads of what it looks into), and `OpenAnchors` (the open markers, `Toggle`). `Reload()` reads `IOpenSystem.ThreadsOn` through `MapActivity.RunAside` after each reload and note write (nothing with no plan open); `Rematch()` matches the last read threads to the drawn boxes and lines again when they change, without a new read. `ThreadViewsOf(ids)` gives `CommentLayer` each marker's thread views, kept while a thread is unchanged. `OpenThreadIds` (threads opened alone, from the comments list), `OpenAlone`, `ShownThreadIdsOf(anchor, threadIds)`, and `Reveal(threadId)`, which waits until the thread is matched (surviving a dropped read), opens it alone and raises `ThreadRevealed` (with its `ThreadMatch`, or null for an inside thread); `Toggle(anchor, threadIds)` closes a marker that's open fully or partly; `Rematch` drops open-alone threads no longer shown. |
| `ThreadMatch` | A thread on a level with the keys of the drawn boxes and lines its targets are; targets the level doesn't draw (hidden, in a closed box, left out by Diffs Only, or elsewhere) are left out. |
| `CommentThreadViewModel` | One open thread: its `Notes` (comment first) and the reply box (`ReplyText`, `ReplyCommand`, which calls `IOpenSystem.Reply`). |
| `NoteViewModel` | One note: `AuthorText` (an agent's as "agent (…)"), `WrittenText`, `EditedText`, `Text` and `IsMine`; on the user's own notes, Edit, Cancel and Save (`IOpenSystem.EditNote`) and Delete (`IOpenSystem.RemoveNote`; deleting a thread's comment first asks through `IDialogService.Confirm`, since the thread goes with it). |
| `MapSelection` | The boxes and lines selected on one level: boxes by key, lines by the link they show, so items stay selected across reloads and while hidden; actions use only the shown ones (`SingleBox`, `SingleLine`, `IsEmpty`). `Replace` (click, CTRL+drag), `Add` (CTRL+SHIFT+drag) and toggling (CTRL+click) change it and raise `Changed`. Screen state, never saved. |
| `LevelHiding` | A level's hiding rules at one moment (Hide's keys, Show Only Diffs with Primarily Nodes and Show Removed, and the boxes brought back by hand): `IsHidden(box)`, `IsHiddenByHide`, `IsHiddenByDiffsOnly`, `IsHiddenByDiffsOnlyItself` (hidden by Show Only Diffs even with Primarily Nodes off), `IsHiddenByShowRemoved`, and `With(broughtBack)`, the same rule once boxes are brought back. Built from copies for work off the UI thread. |
| `DiffOpenings` | Which boxes Core opened for Expand Diffs a level keeps: shown, inside kept boxes, with a shown box inside. Pure; unit tested. |
| `HiddenCallStack` | Which hidden boxes Expand Diffs From Here brings back: the boxes on the call stack Core names leave Hide's list (their children off the call stack go into it in their place) and are brought back from Show Only Diffs (unless only Primarily Nodes hides them) and Show Removed. Gives a `BroughtBackBoxes`. Pure; unit tested. |
| `BroughtBackBoxes` | How a level's hiding changes to bring back the call stack: `UnhiddenKeys`, `DiffsOnlyKeys`, `RemovedKeys`, `NewlyHidden`, `IsEmpty`, `None`. |
| `EverythingElse` | Which boxes Hide Everything Else hides: each top-most box that isn't selected, holding a selected box or inside one. Pure; unit tested. |
| `PackageGroupMenu` | The package group items of the component and code levels' menus: Group Packages (`GroupPackagesItems`, offered when every selected box is a whole external package; opens `PackageGroupDialogViewModel.ForAdd` with the level's scope as the group's home), and Edit, Rename and Ungroup on a package group's box (`GroupItems`). |
| `CodeMoveMenu` | Cut and Paste for the code levels, one per map: Cut sets the shared cut (`SystemMapViewModel.CutCode`); Paste picks the target (`TargetOf`: the selected box, or the level's scope), reads the cut's `Targets` to gray out Paste, asks `IOpenSystem.CodeMoveCheckFor` in the background, shows a refusal as an error, asks about each saved package reference the move would leave unused (`DialogText.RemoveUnusedReference…`), and calls `MoveCodeNode`, then ends the cut; the level hands Paste its `OpenToShowMoved`, which opens the target's box first, as a drop does, so the item shows inside it. `MoveAll(nodes, target)` is that check, question and move, shared by Paste (`Move`, one item) and a drop of one or more: it checks every move first and moves none when any is refused, asks once per unused reference, and moves them one after another. The loading bar shows at once while the moves are checked and while they're made in the background (`MapActivity.ShowBar`, `WriteInBackground`). `ItemsToMove` drops the dragged items inside another dragged one, which go with it, and those already in the target. |
| `PlanItemRefs` | Names map boxes the way a plan names its items, for Revert Change and for removing several items; a package group's box is `PlanItemRef.ForPackageGroup`. `NoteTargetOf(box, itemOnLevel)` and `NoteLineOf(line, from, to, patterns)` name a box or line as a comment's target (a method flow's member use or member names its member). |
| `WorldLevelViewModel` | The world level (`Depth` 0): a box for the open system and one per external system (`IsExternal`), and a line per "calls out to" link. Add, Edit, Rename, Remove external system; Open on the open system's box only, which shows the System level; linking from a system's source points. Its box menu depends on the selected box. Reads `ItemIdChange` (kinds `System` and `ExternalSystem`) to set `PreviousKey`. |
| `SystemLevelViewModel` | The System level (`Depth` 1): a box per component; Add, Open, Edit, Rename, Remove component. Reads the change event's `ItemIdChange` (kind `Component`) to set `PreviousKey`. Its lines are the "references code in" lines `CodeMapFor(CodeScopeRef.ForSystem())` rolls up between components, keyed by component ID, with Show Breakdown in their menu. |
| `ComponentLevelViewModel` | One component's level (`Depth` 2): a box per build unit (with its status and badges, and its contents when expanded), the packages its code uses and every line from `CodeMapFor`: rolled-up code lines and the saved links, merged by Core; Open (to the build unit's code; a box from elsewhere, such as another component's build unit or a package, opens its own level), Add, Edit, Rename, Edit Code, Generate / Refresh Code, Expand / Collapse, Remove build unit (Edit, Rename, Edit Code, Generate and Remove only for the component's own build units); after an add or a code path change it offers to generate (the question lists its links by pattern); its `LinkEndOf` and `AddItemForLink` for linking build units. Reads the change event's `ItemIdChange` (kind `BuildUnit`) to set `PreviousKey`. Its box menu, for one box or several, adds Expand Diffs From Here (with a plan) and Hide Everything Else on build units and the system's own code boxes; it gives `MapRequest()`, `BoxesOf` and `ApplyMap`, which its reload uses too. `BoxRefOf` names an own build unit by its ID. Build units (own, and another component's shown here) move on a drop onto the level's space or another component's box (`StartBuildUnitDrag`, `MoveVerdictFor`, `DropBuildUnits`, `EndBuildUnitDrag`), and Remove works on another component's build unit shown here too (`BuildUnitOf`); Edit, Rename, Edit Code and Generate stay on its own. |
| `CodeLevelViewModel` | One code level (`Depth` 3 and down): shows the `CodeMapDto` `IOpenSystem.CodeMapFor` gives for its scope, and keeps its expanded and collapsed boxes (`MapLevelViewModel.Expanded`, `Collapsed`: collapsing a context box that starts open keeps it closed). Open, Expand / Collapse; Refresh on a mismatched line; no add, rename or remove, and no hand linking (starting a link says links come only from the code). Levels don't work out roll-ups or which nodes show; Core does. Opening a member whose box has `HasFlow` shows its method flow level; opening any other member shows Core's reason it has no flow (from `MethodFlowFor`), such as its build unit needing a refresh. Its box menu adds Cut and Paste, and `CutCommand` / `PasteCommand` back Ctrl+X and Ctrl+V, through the map's `CodeMoveMenu`. Under a plan, code items dropped on another code box move into it (`MapLevelViewModel.DropCodeItems`, which opens the box, then `CodeMoveMenu.MoveAll`). Its box menu, for one box or several, adds Expand Diffs From Here (with a plan) and Hide Everything Else on build units and the system's own code boxes; it gives `MapRequest()`, `BoxesOf` and `ApplyMap`, which its reload uses too. Move to Component… (Ctrl+M) on other build units' boxes. |
| `MethodFlowLevelViewModel` | One member's method flow (one per member visited, kept by `SystemMapViewModel`): shows the `MethodFlowDto` `IOpenSystem.MethodFlowFor` gives, as a box per node (`MapBoxViewModel.ForFlowNode`), a line per step down a branch, an arrow-back line, and a box per class frame; keeps its collapsed paths (`Toggle`), and highlights every copy of the selected node (`HighlightedCopyKey`, `IsHighlighted`). Its `Path` ends the breadcrumbs. Under a plan (and not read only) it takes palette drops (`DropAt`: after the node dropped on, or first in a branch dropped on its line; a member use starts a draft in the details panel, the other kinds are added at once), moves a step (`MoveStep`, within its own member's flow), removes one (Remove Step, and Delete), and gives each step's `PlanItemRef` (`PlanItemOf`) for Revert Change. Core's refusals show in a message box. Builds the boxes and lines in the background with Core's read; a flow over `BarAtOnceNodeCount` nodes shows the loading bar before they're laid out and drawn. |
| `MapBoxViewModel` | One box on any level: the item's ID (null for a code box), its layout `Key`, its name, `PreviousKey`, the key it had before an ID change, and `Ownership` (`BoxOwnership`); on code levels also `Node`, `KindLabel`, `Shape` (`BoxShape`), `CanExpand`, `IsExpanded`, `Children`, and a build unit's `Status` (`BoxStatus`: status text, "code not found" reason, new mark), and `Spot` (the `CodeSpotDto` Open in Editor uses, or null when the box has nothing to open), and `HasFlow` (a member with a method flow to open). On a method flow (`ForFlowNode`, `ForClassBox`) also `FlowNode` (the `FlowNodeDto` it stands for), `FlowPath`, `CopyKey` and `IsFlowCollapsed`, with the flow's shapes in `Shape`. `IsCut` while it's the map's cut item's box, or a box inside it. `IsSystemCode`: a build unit's box (an own build unit's box is named by its ID and always has a `Status`), or a node box whose owner is a build unit; never a method flow's boxes. |
| `MapLineViewModel` | One line: a hand-made link (or null for code links), its two box keys, its label (the pattern's name, or empty for a plain roll-up), its `Count`, its `Mismatch`, its `ArrowHead`, `IsRollUp` for a line holding links rolled up from inside closed boxes, `IsMissingReference` for a rolled-up "package reference" line no saved link shares (`HasWarning` is either warning), `LinkPoints` for the saved link it shows, and `Breakdown`, its count per pattern, each with the found patterns under it, which the line menu's Show Breakdown (`ShowBreakdownCommand` in `MapLevelViewModel`, offered by `BreakdownMenuItems()`) shows through `IDialogService.ShowInfo`. |
| `LinkingViewModel` | The link being drawn: source box, source point, and the verdicts from `IOpenSystem.LinkTargetsFor`, which arrive after it starts (`TargetsReady`; `VerdictFor` is null until then). |
| `MapActivity` | Runs a map action's slow part: `IsBusy` while any runs (other map actions wait), and `IsBarShown` once one has run longer than `BarDelay` (250 ms). `ShowBar` shows the bar at once. `WriteInBackground` runs a write to the open system off the UI thread, with the map busy, raising `WriteStarted` first so the change's toast shows in this map's window; every write goes through it (dialogs through `RuleCheckedDialogViewModel.Activity`). `ShowBarBeforeHeavyWork` shows the bar at once and waits `FrameDelay` (30 ms) so it's drawn before heavy UI-thread work. Runs the work and waits out the delay through `IBackgroundRunner`. One per open system, held by `SystemMapViewModel` and shared by its levels. |
| `IBackgroundRunner` / `TaskBackgroundRunner` | Runs work off the UI thread (`Task.Run`) and waits (`Task.Delay`). Built in `App.axaml.cs` and passed to `MainWindowViewModel`. Tests use an inline fake that runs work at once (`InlineBackgroundRunner`), or a held one that finishes when told (`HeldBackgroundRunner`). |
| `MapMenuItemViewModel` | One right-click menu entry: header, command and an optional `ShortcutKey` (shown through `ShortcutKeyConverter`). |
| `CodeEditorOpener` | Open in Editor's steps: shows a spot's problem as an error; else starts the picked editor through `ICodeEditorLauncher`, offers the "pick an editor" hint once per machine (`IMachineSettings.HasShownEditorHint`), and shows a start failure (`IOException`) as an error. |
| `CodeEditorPicker` | Edit → Code Editor…: opens `CodeEditorDialogViewModel` with the current pick and saves the new one through `IMachineSettings.SetCodeEditor`, showing any file error. |
| `BreadcrumbViewModel` | One breadcrumb: text, command, and whether it's the level shown. |
| `UnsavedWorkGuard` | Runs before leaving the open system (new, open, exit, close). Asks Save / Discard / Cancel when there's unsaved work, and uses `AppSessionViewModel.SaveOpenSystem` to save. `ConfirmSwitchPlan` asks the same before Open, New and Close Plan (Save / Cancel for a system never saved). |
| `PlanChangesViewModel` | The change list: `IsShown` (only while a plan is open), `Header` (the plan's title), `IsCollapsed`, `IsHidden` (the panel hidden to a strip, by `HideCommand` and `ShowCommand`), `Width`, `ViewMode` (with `IsStructured`, `IsCompact`, `IsMinimal` and `PickModeCommand`), starting at `ChangeListModeMemory.Last` and noted there on each pick, and `Items`, re-read on every `Changed` and laid out by `PlanChangeLayout` in that mode. An entry's jump goes through `SystemMapViewModel.GoTo`, which Find uses too. `Comments` (the comments list) reloads with it; it collapses on its own. |
| `PlanCommentsViewModel` | The comments list: `Rows`, `HeadingText` ("Comments (n)"), `IsEmpty`, and `IsCollapsed` / `AreRowsShown` / `CollapseButtonText` (its own collapse, apart from the change list's); `Reload()` reads `IOpenSystem.ThreadList` through `MapActivity.RunAside` (nothing with no plan open), dropping a read a newer one replaced. Held by `PlanChangesViewModel.Comments`; `SystemMapViewModel` also reloads it on `NotesChanged`. |
| `PlanCommentRowViewModel` | One row of the comments list: `Where` (up to three target names, then "+N more"; "Inside X" or "World view" for an inside comment), `AuthorText` (through `NoteAuthorText`, shared with `NoteViewModel`), `ReplyCountText`, `LastReplierText` / `HasLastReplier`, and `ShowCommand`, which calls `SystemMapViewModel.ShowThread`: it goes to the level `ShowsIn` names, then calls that level's `Reveal`. |
| `PlanChangeItemViewModel` | One line of the change list: its entry (the last of a folded run): name, kind label, `PlanLook`, status text, what a rename or move was from, its problem; `Path` / `HasPath`; its child lines, `IsExpanded` (bound two-way to its tree entry), `JumpCommand` and `RevertCommand` (off while read only). |
| `PlanChangeLayout` | Turns the change tree into the lines a mode shows (`PlanChangeLine`: entry, path, child lines): Structured as is; Compact folds an entry into its only child when the parent isn't changed itself and both are build units, namespaces, folders, files, types, external packages or package groups; Minimal keeps each entry changed itself as a flat line, in tree order. Unit tested. |
| `PlanChangePath` | Writes a line's path from the entries above it: `#` after a build unit or external package, `/` after a namespace, folder, file or package group, `.` between types and members. |
| `ChangeListModeMemory` | The change list view mode last picked on this machine, one per app: loads it from `IMachineSettings` at startup (Minimal when none), keeps each pick and writes it in the background, showing a failed read or write through `IDialogService`. |
| `PlanChangeExpansion` | Which change list entries are open: types, and files with no type change inside them, start closed, the rest open; keeps what the user opens or closes until another plan opens or the plan closes. |
| `PlanReverter` | Revert Change's steps, shared by the change list and the box and line menus: asks first when more than one change goes, and shows Core's refusal as an error. It counts the link changes that came with a move (`PlanChangeDto.Follows`) among those a revert drops. |
| `PaletteViewModel`, `PaletteItemViewModel` | The palette: the kinds the level shown can hold (code kinds from the planning help, in the grouping in use; on a method flow, member use, decision, loop, try block and exit). Hidden with no plan open and while read only. |
| `PlanItemDetailsViewModel` | The details panel: a palette draft's fields, or a selected planned code item's or package's; `ApplyCommand` (off while read only) sends them, and Core's refusal shows in `Error`. In step mode (`IsStep`: a selected flow step, or a member use dropped from the palette) it shows `StepText` for a decision, loop or exit (`HasStepText`) and the `UsesPicker` for a member use (`HasUses`), and sends `AddFlowStep` or `EditFlowStep`; a step has no name or description fields. |
| `FlowUsesPicker` | Picks the member a planned member use uses: searches the whole system through `IOpenSystem.Find` as the text is typed, listing only code items, and keeps the one `Picked`. |
| `PlanLook` | How the map colors an item under a plan: none, new, removed or changed (`PlanLooks.Of` works it out from a `PlanStatusDto`). |

### Dialog view models

| Class | Purpose |
|---|---|
| `RuleCheckedDialogViewModel` | Base class. `Confirm()` runs `IsReadyToAccept()` (an overridable check that may ask the user something, and keeps the dialog open when it returns false), then `Accept()`; a `DomainRuleException` keeps the dialog open and shows the message in `ErrorMessage`. |
| `ItemDetailsDialogViewModel` | Base class with `Title`, `IdText`, `Name`, `Description`. |
| `NewSystemDialogViewModel` | Calls `ISystemSessions.CreateNew`; the result is `CreatedSystem`. |
| `SystemDetailsDialogViewModel` | Calls `IOpenSystem.EditSystemDetails` when the details changed. Also picks where code artifacts are saved (`IsMachineOnly`, `IsSystemFiles`, `ArtifactsFolder`, `BrowseFolderCommand`), warns when the picked folder already holds code artifacts, and calls `SetCodeArtifactsPlace` when the choice or folder changed. |
| `CodeArtifactsDialogViewModel` | Edit → Code Artifacts on This Machine…: `Load()` fills `Entries` from `IMachineSettings.CodeArtifactsFolders`; `DeleteCommand` asks, then deletes through `IOpenSystem.DeleteMachineCodeArtifacts` for the open system (refused while it has unsaved work) or `IMachineSettings.DeleteCodeArtifacts` for any other. |
| `CodeArtifactsEntryViewModel` | One folder in that list: `SystemFile`, `Folder`, `Size`, `IsMissing` and `IsOpenSystem`. |
| `ComponentDialogViewModel` | `ForAdd` / `ForEdit`; calls `IOpenSystem.AddComponent` or `EditComponent`. |
| `ExternalSystemDialogViewModel` | `ForAdd` / `ForEdit`; calls `IOpenSystem.AddExternalSystem` or `EditExternalSystem`. `AddedId` is the new external system's ID after an add. |
| `CodeLocationDialogViewModel` | Only collects the choices and checks them. `SystemMapViewModel.SetCodeLocation` applies them after OK, since they may write the settings file. |
| `RenameDialogViewModel` | Base for the ID / name dialog: `Title`, `IdText`, `Name`. |
| `RenameComponentDialogViewModel` | Derives `RenameDialogViewModel`; calls `IOpenSystem.EditComponent`, keeping the component's description. |
| `RenameExternalSystemDialogViewModel` | Derives `RenameDialogViewModel`; calls `IOpenSystem.EditExternalSystem`, keeping the description. |
| `PackageGroupDialogViewModel` | Derives `ItemDetailsDialogViewModel`. `ForAdd` takes the chosen package names and the group's home and calls `IOpenSystem.AddPackageGroup`; `ForEdit` calls `EditPackageGroup`. |
| `RenamePackageGroupDialogViewModel` | Derives `RenameDialogViewModel`; calls `IOpenSystem.EditPackageGroup`, keeping the description and packages. |
| `RenameBuildUnitDialogViewModel` | ID and name; calls `IOpenSystem.EditBuildUnit`, keeping the description and code path. |
| `PlanDialogViewModel` | `ForNew` / `ForEdit`; calls `IOpenSystem.StartPlan` or `EditPlan`. On a new plan, `SaveToPath` (null for the plans folder) is set by Save to… through `IDialogService.PickPlanFileToSave`, and shown as `SaveToText`. |
| `OpenPlanDialogViewModel` | The plans to pick from (`Plans`, one `OpenPlanChoice` each: a plan's title and, for a recent plan, its path); `Picked` is the one chosen, or `PickedFile` the `.vap` picked with Browse… (`IDialogService.PickPlanFileToOpen`). |
| `PlanSystemDialogViewModel` | Which system to open a plan file with: the one it names (`SystemFilePath`, if `IsSystemFileFound`) or another system file picked; `Chosen` is the system file, and the dialog closes once it's set. `OpenSystemName` / `HasOpenSystem` offer Use the Open System (`UseOpenSystemCommand`), which sets `IsOpenSystemChosen`. |
| `BuildUnitDialogViewModel` | `ForAdd` / `ForEdit`; `Components` and the selected component let Edit move the build unit (`MoveBuildUnits`), with or without a plan; `LanguageAdapters` (with "None" first) and `SelectedAdapter`; calls `IOpenSystem.AddBuildUnit` or `EditBuildUnit`, turning the code path text into a `CodePath` with `IOpenSystem.CodePathFor`. `AddedId` is the new build unit's ID after an add. |
| `CodePathDialogViewModel` | Edit Code; calls `IOpenSystem.EditBuildUnit`, keeping the ID, name and description. |
| `FindDialogViewModel` | View → Find: `SearchText` and `SearchesEntireSystem` (off at first) ask `IOpenSystem.Find` again from the level's `FindScope` on every change; `Results` (one `FoundItemViewModel` each, in Core's order) with the first selected, so Enter picks it; `Pick(result)` keeps `Picked` for `MainWindowViewModel` to jump to once the dialog closes. `FoundItemViewModel` gives an item's `Name`, `KindLabel` and `ContextText` ("Orders › Orders API › Shop"). |
| `MoveToComponentDialogViewModel` | Move to Component…: a `RuleCheckedDialogViewModel` for the build units it's opened with (`BuildUnits`); `SearchText` asks `IOpenSystem.Find` for components only (`FindRequest.Kinds`) across the system on every change; `Results` (`FoundItemViewModel` rows) with the first selected; OK calls `MoveBuildUnits` with the selected component, and a refusal (or no component picked) shows as `ErrorMessage`. Opened by `MapLevelViewModel.MoveToComponentCommand` (Ctrl+M), which takes every shown selected box's `BuildUnitOf` and is off unless all are build units. |
| `ShowHiddenDialogViewModel` | View → Show Hidden: `SearchText`, and `Matches`, the level's hidden boxes whose text (name and kind label) has the search text anywhere in it, ignoring case. `Show(picked)` shows them on the level right away and drops them from the list. |
| `HiddenBoxViewModel` | A hidden box as remembered: its key, name and kind label, and `Text` for the list and the search. |
| `CodeEditorDialogViewModel` | Edit → Code Editor…: the known editors and Other… (`KnownCodeEditors.All`), the one picked and, for Other…, the command; Other…'s command must hold `{file}` (`DialogText.CodeEditorCommandNeedsFile`). Only collects the choice; `CodeEditorPicker` saves it. |
| `CommentDialogViewModel` | The Comment dialog: `Title` and `Text`; `IsOkEnabled` while the text isn't blank. Only collects the text; `AvaloniaDialogService.AskComment` makes it and returns the text. |
| `CodePathFieldViewModel` | The code path text and the Browse file / Browse folder commands, which start in the code location and are disabled without one. |

See the [request flow example](component-diagram.md#request-flow-example--add-a-component-from-the-right-click-menu-then-file--save)
for how a dialog view model, `IOpenSystem` and the map work together.

## Dialog service (`Dialogs/`)

- `IDialogService.cs` — everything that asks the user something in a separate window: the two
  folder pickers (where a new system goes, where the code is), the system file picker
  (`PickSystemFileToOpen`, which shows `.vas` files, for Choose Another System…), the system-or-plan
  file picker (`PickSystemOrPlanFileToOpen`, which shows `.vas` and `.vap` files, for File → Open…), the plan file pickers (`PickPlanFileToOpen`
  and `PickPlanFileToSave`, which show `.vap` files), the build unit file and folder pickers (`PickBuildUnitFile`,
  `PickBuildUnitFolder`, which start in a given folder), the code artifacts folder picker
  (`PickCodeArtifactsFolder`), the unsaved-work question, what happens to code artifacts a save moves
  (`AskCodeArtifactsCarryOver`, given a `CodeArtifactsCarryOverQuestion` naming both places), error
  messages, other messages with their own title (`ShowInfo`), `AskComment()` (a comment's text, or
  null when backed out), and `ShowDialog(object)` for the app's own dialogs. View models depend only on this
  interface.
- `AvaloniaDialogService.cs` — the real implementation. Pickers use Avalonia's
  `StorageProvider.OpenFolderPickerAsync` and `OpenFilePickerAsync`. `ShowDialog` picks the window
  for a view model by its type (`BuildUnitDialogViewModel` → `BuildUnitDialog` and
  `SystemDetailsDialogViewModel` → `SystemDetailsDialog`, checked before
  `ItemDetailsDialogViewModel` → `ItemDetailsDialog`, `CodeLocationDialogViewModel` →
  `CodeLocationDialog`, `RenameDialogViewModel` → `RenameDialog`, `CodePathDialogViewModel` →
  `CodePathDialog`, `ShowHiddenDialogViewModel` → `ShowHiddenDialog`, `FindDialogViewModel` → `FindDialog`, `MoveToComponentDialogViewModel` → `MoveToComponentDialog`, `CodeEditorDialogViewModel` → `CodeEditorDialog`, `PlanDialogViewModel` → `PlanDialog`, `OpenPlanDialogViewModel` → `OpenPlanDialog`, `PlanSystemDialogViewModel` → `PlanSystemDialog`, `CodeArtifactsDialogViewModel` → `CodeArtifactsDialog`) and throws for any other type. `AskComment` makes a `CommentDialogViewModel`
  and shows `CommentDialog` itself.
- `IToastService.cs` — shows short messages that confirm what just happened, without stopping the
  user: each fades on its own and newer ones stack on older ones. View models depend only on this
  interface; `MainWindowViewModel` is the only one that uses it.
- `AvaloniaToastService.cs` — the real implementation: shows toasts in the main window's
  notification area (a `WindowNotificationManager`) for `ShownFor` (4 seconds).
- `UnsavedChoice.cs` — Save, Discard or Cancel. `AskUnsaved(canDiscard)` can leave out Discard.

Tests replace the service with `ScriptedDialogService`
(`tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/ScriptedDialogService.cs`), which hands back
answers the test queued, and the toast service with `ScriptedToastService` (same folder), which
records each toast instead of showing it.

## Launching (`Launching/`)

- `ICodeEditorLauncher.cs` — opens a `CodeSpotDto` in a `CodeEditorDto` (or the default app when
  none is picked). View models depend only on this interface.
- `ProcessCodeEditorLauncher.cs` — the real implementation. `StartInfoFor(spot, editor)` (public
  static, for tests) splits a known editor's command template, or Other…'s command, at spaces
  outside double quotes, then fills in `{file}` and `{line}` (an Other… command with `{line}` and
  no line uses 1). An editor ID it doesn't know, or an empty command, opens the file in the OS
  default app through the shell. A `Win32Exception` becomes an `IOException` with
  `MapText.CodeEditorCannotStartFormat`.
- `KnownCodeEditor.cs` / `KnownCodeEditors.cs` — each editor the app knows (`Id`, `Name`,
  `CommandWithLine`, `CommandWithoutLine`; the commands are null for Other…), with the IDs
  (`VsCodeId`, `RiderId`, `VisualStudioId`, `OtherId`) and `All`.
- `IRunningApp.cs` — the one app running for this user: `HandOver(filePath)` gives a plan file to
  it, `Listen()` starts taking them, and `FileHandedOver` is raised with each one taken.
  `MainWindowViewModel` depends only on this interface.
- `PipeRunningApp.cs` — the real implementation, over a per-user named pipe (`VizArchitect-<user>`,
  `ForThisUser`). A hand-over writes one line (the file's full path) and waits up to 1 second for
  "ok"; no answer means no app is running. If another app already owns the pipe, this one doesn't
  listen. `FileHandedOver` is raised on the UI thread's `SynchronizationContext`.
- `GitNoteAuthorFinder.cs` — the app's `INoteAuthorFinder`, passed to `AddVizArchitectCore`: a
  note's author is the code location's `git config user.email`, then the general one, then the
  login name; never an agent. It asks git through `IGitConfig.cs`.
- `ProcessGitConfig.cs` — the real `IGitConfig`: runs `git -C <folder> config user.email` (or
  `git config --global user.email`) with a 2-second limit. Missing git, a failed run or no email
  gives null.

Tests replace the launcher with `ScriptedCodeEditorLauncher` and the running app with
`ScriptedRunningApp`, and levels that don't open code take
`NoCodeEditor.Open` (both in `tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/`).

## VizArchitect.Core.Api, Domain.Common and Core

The app calls `ISystemSessions`, `IOpenSystem` and `IMachineSettings` from
[VizArchitect.Core.Api](../../modules/VizArchitect.Core.Api.md) (`src/Core/VizArchitect.Core.Api`),
and reads its DTOs (`SystemDto`, `ComponentDto`, `BuildUnitDto`, `ExternalSystemDto`, `CodeLocationsDto`,
`FolderCheckDto`, `CodeSpotDto`, `CodeEditorDto`). The value types and errors it uses (`ItemId`, `CodePath`, `CodeLocationSource`,
`DomainRuleException`, `SystemFolderException`) come from
[VizArchitect.Domain.Common](../../modules/VizArchitect.Domain.Common.md)
(`src/Core/VizArchitect.Domain.Common`).

[VizArchitect.Core](../../modules/VizArchitect.Core.md) (`src/Core/VizArchitect.Core`) implements
the interfaces in its `ApiAdapters/` folder (`SystemSessionsApi`, `OpenSystemApi`,
`SystemMapper`, `MachineSettingsApi`) and registers them with `AddVizArchitectCore`. The app references Core only for
that call. Inside Core, in short:

- **Editing** — `SystemSessions` creates a new system (nothing written) or opens one by its system file,
  and returns an `OpenSystem`. `OpenSystem` holds the system with every pending change applied,
  raises `Changed`, and saves only the files the pending changes touch. Change classes are in
  `Editing/Changes/`.
- **Systems** — `SoftwareSystem`, `Component`, `BuildUnit`, `ExternalSystem` and `ItemName`.
  Every domain rule is checked here and breaks with a `DomainRuleException` whose message is shown
  to the user.
- **Generating** — `CodeGeneration` reads build units' code through every registered
  `ICodeAdapter` ([VizArchitect.CodePort](../../modules/VizArchitect.CodePort.md)) and applies a run
  as one `GenerateCodeChange`.
- **CodeMaps** — `CodeMapBuilder` works out what each code level shows, for `CodeMapFor`.
- **CodeSpots** — `CodeSpotFinder` then gives each box its spot (file and line) or a problem,
  checking the disk through `IDiskProbe`.
- **Storage** — `JsonSystemFolderStore` reads and writes the system folder; `SafeFileWriter`
  writes each file through a temporary file and a move. A folder that can't be read throws
  `SystemFolderException`, which `MainWindowViewModel` shows as an error.
- **Settings** — `JsonCodeLocationSettings` reads and writes this machine's code location settings
  file, and `JsonCodeEditorSettings` its code editor settings file.

## Data stores

- **System folder** — `<system-id>.vas`, `components/<component-id>.json`,
  `build-units/<component-id>.<build-unit-id>.json`, `code/<component-id>.<build-unit-id>.json`,
  `external-packages/<name>@<version>.json`, `external-systems/<id>.json` and
  `plans/<name>.vap` (`<plan-id>.vap` by default), in a folder the user
  picks on the first save, and opened again by picking its `.vas` file. Written only on File → Save,
  except a plan file's comment threads, which are written right away. See
  [External Dependencies](../../external-dependencies.md#system-folder).
- **Machine code artifacts folders and their list** — for a system set to This machine only, its
  code artifacts in a folder on this machine, and `code-artifacts-folders.json` beside
  `code-locations.json`, which says which folder is whose. Read and written through Core. See
  [External Dependencies](../../external-dependencies.md#machine-code-artifacts-folders).
- **Machine settings** — `<app-data>/VizArchitect/code-locations.json`, keyed by each system
  folder's full path. See
  [External Dependencies](../../external-dependencies.md#machine-code-location-settings-code-locationsjson).
- **Machine code editor settings** — `code-editor.json` beside `code-locations.json`: the code
  editor picked on this machine and whether the hint was shown. See
  [External Dependencies](../../external-dependencies.md#machine-code-editor-settings-code-editorjson).
- **Plan files outside the folder and machine recent plans** — a `.vap` the user picks (Save to…,
  Save As…, Browse…), and `recent-plans.json` beside `code-locations.json`, the plan files outside a
  plans folder each system used last on this machine. See
  [External Dependencies](../../external-dependencies.md#machine-recent-plans-recent-plansjson).
- **The architect's code editor** — started as a separate process by `ProcessCodeEditorLauncher`
  on Open in Editor, never talked to after that. See
  [External Dependencies](../../external-dependencies.md#the-architects-code-editor).

## External packages

Avalonia 12.2 (`Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Avalonia.Skia`)
and CommunityToolkit.Mvvm 8.4 are NuGet packages outside this repo, with
versions set in `Directory.Packages.props`.

Markdown.Avalonia.Tight 12.0.2 draws comment notes as Markdown (`MarkdownScrollViewer` in
`CommentThreadView`), with its version in `Directory.Packages.props`.

Roslyn (`Microsoft.CodeAnalysis.CSharp.Workspaces`, `Microsoft.CodeAnalysis.Workspaces.MSBuild`) is
used only by `VizArchitect.CodePort.Net`, with versions in `Directory.Packages.props`.

`Microsoft.Extensions.DependencyInjection` (app) and
`Microsoft.Extensions.DependencyInjection.Abstractions` (Core), 10.0.10, are NuGet packages too,
with versions in `Directory.Packages.props`.
