namespace VizArchitect.App.Desktop.Text;

/// <summary>
/// Text shown on the map of the open system and its status bar.
/// </summary>
public static class MapText
{
  /// <summary>The status when the system's code has never been read.</summary>
  public const string NeverRefreshed = "Never refreshed";

  /// <summary>The status once the code has been read: {0} is when, in local time.</summary>
  public const string LastRefreshedFormat = "Last refreshed {0:g}";

  /// <summary>The status when no code location is set.</summary>
  public const string NoCodeLocation = "No code location set";

  /// <summary>The status showing the code location in use: {0} is its path.</summary>
  public const string CodeLocationFormat = "Code: {0}";

  /// <summary>The tooltip of the button that goes back to the place shown before (Alt+Left).</summary>
  public const string Back = "Back (Alt+Left)";

  /// <summary>The tooltip of the button that goes forward again after going back (Alt+Right).</summary>
  public const string Forward = "Forward (Alt+Right)";

  /// <summary>Said when Back, Forward or the list of past places leads to a place that no longer exists.</summary>
  public const string PlaceGone = "That place no longer exists, so the map stayed where it was.";

  /// <summary>The Back button's face.</summary>
  public const string BackArrow = "←";

  /// <summary>The Forward button's face.</summary>
  public const string ForwardArrow = "→";

  /// <summary>The first breadcrumb: the world view, showing the open system and its external systems.</summary>
  public const string World = "World";

  /// <summary>Shown on the world view when it has no boxes.</summary>
  public const string EmptyWorldHint = "Right-click to add an external system";

  /// <summary>Shown on an empty System level.</summary>
  public const string EmptySystemHint = "Right-click to add a component";

  /// <summary>Shown on a component's level when it has no build units.</summary>
  public const string EmptyComponentHint = "Right-click to add a build unit";

  /// <summary>Shown above the map when this machine has no code artifacts for the system yet.</summary>
  public const string NoCodeArtifactsHint = "This machine has no code artifacts for this system yet. Refresh All Code to read its code here.";

  /// <summary>The button beside the no code artifacts hint.</summary>
  public const string RefreshAllCode = "Refresh All Code";

  /// <summary>Shown on a build unit's code level before its code has been generated.</summary>
  public const string NeverGeneratedHint = "This build unit's code hasn't been generated yet. Right-click its box and pick Generate Code.";

  /// <summary>A rolled-up line's label: {0} is its pattern's name, {1} how many links it stands for.</summary>
  public const string LineCountFormat = "{0} ({1})";

  /// <summary>Reads the code of the build unit a mismatched line points into again: a line menu item.</summary>
  public const string Refresh = "Refresh";

  /// <summary>
  /// The warning for a mismatched line: {0} is the other build unit's name, {1} when its code was
  /// last generated (or "Never generated").
  /// </summary>
  public const string MismatchFormat = "This link doesn't match the code of \"{0}\" as it was generated ({1}). Refresh it to update the link.";

  /// <summary>
  /// The warning for a rolled-up line between two build units that no saved link joins: {0} is the
  /// build unit whose code uses the other, {1} the other.
  /// </summary>
  public const string MissingReferenceFormat = "The code of \"{0}\" uses \"{1}\", but no package reference joins them.";

  /// <summary>The warning for a mismatched line whose build unit is gone: {0} is its ID.</summary>
  public const string MismatchGoneFormat = "This link points into \"{0}\", which isn't in the system any more.";

  /// <summary>Why links can't be drawn between types and members by hand.</summary>
  public const string FromCodeOnly = "Links between code come only from the code.";

  /// <summary>Shown on a code level with nothing public in it.</summary>
  public const string NoPublicCodeHint = "There's no public code here.";

  /// <summary>Shown on an opened region's level when nothing is in it.</summary>
  public const string EmptyRegionHint = "Nothing is in this region yet. Right-click to add a region, or use Move to Region… on another level.";

  /// <summary>Shown between two breadcrumbs above the map.</summary>
  public const string BreadcrumbSeparator = "›";

  /// <summary>Adds a component.</summary>
  public const string AddComponent = "Add component";

  /// <summary>Adds an external system to the world view.</summary>
  public const string AddExternalSystem = "Add external system";

  /// <summary>Edits the selected external system: an external system menu item.</summary>
  public const string EditExternalSystem = "Edit";

  /// <summary>Renames the selected external system: an external system menu item.</summary>
  public const string RenameExternalSystem = "Rename";

  /// <summary>Removes the selected external system: an external system menu item.</summary>
  public const string RemoveExternalSystem = "Remove";

  /// <summary>Adds a build unit to the component shown.</summary>
  public const string AddBuildUnit = "Add build unit";

  /// <summary>Shows the level below the selected item: a box menu item.</summary>
  public const string Open = "Open";

  /// <summary>The tab bar's new tab button.</summary>
  public const string NewTabGlyph = "+";

  /// <summary>A tab's close button on the tab bar.</summary>
  public const string CloseTabGlyph = "×";

  /// <summary>Opens the level below the selected item in a new tab in front: a box menu item.</summary>
  public const string OpenInNewTab = "Open in New Tab";

  /// <summary>A menu item that opens its item in a new window, or moves a tab to one.</summary>
  public const string SplitToNewWindow = "Split to New Window";

  /// <summary>The details panel's label for a flow step's condition or keyword.</summary>
  public const string DetailsStepText = "Condition or keyword";

  /// <summary>The details panel's label for the member a member use uses.</summary>
  public const string DetailsUses = "Uses";

  /// <summary>The hint in the box that searches for the member a member use uses.</summary>
  public const string DetailsUsesSearch = "Search for a member…";

  /// <summary>The condition a decision dropped from the palette starts with, to be changed in the details panel.</summary>
  public const string NewDecisionCondition = "condition";

  /// <summary>The keyword an exit dropped from the palette starts with.</summary>
  public const string NewExitKeyword = "return";

  /// <summary>Why a class box in a method flow for a type in an outside package can't be opened.</summary>
  public const string ExternalClassBoxReason = "This type is in an outside package, so it has no level to open.";

  /// <summary>Why a step can't be moved into another member's flow.</summary>
  public const string MoveStepToOtherFlowReason = "A step can only move within its own member's flow.";

  /// <summary>The box menu entry that removes a flow step.</summary>
  public const string RemoveFlowStep = "Remove Step";

  /// <summary>The hint on a method flow level that shows nothing.</summary>
  public const string NoMethodFlowHint = "This member's method flow can't be shown.";

  /// <summary>A build unit's box: when its code was last generated. {0} is the local time.</summary>
  public const string GeneratedFormat = "Generated {0:g}";

  /// <summary>A build unit's box when its code has never been generated.</summary>
  public const string NeverGenerated = "Never generated";

  /// <summary>The badge on a build unit whose code couldn't be read; its tooltip says why.</summary>
  public const string CodeNotFound = "code not found";

  /// <summary>The badge on a build unit generating added or read along the way.</summary>
  public const string New = "new";

  /// <summary>Shows a box's contents inside it: a box menu item.</summary>
  public const string Expand = "Expand";

  /// <summary>Adds a region where the map was right-clicked: a map menu item.</summary>
  public const string AddRegion = "Add Region…";

  /// <summary>Adds a region fitted to a part of the one right-clicked: a region menu item.</summary>
  public const string AddSubRegion = "Add Sub-region…";

  /// <summary>Fits a nested region to the one it's in: a region menu item.</summary>
  public const string MakeSubRegion = "Make Sub-region";

  /// <summary>Divides a region equally between its sub-regions: a region menu item.</summary>
  public const string ShareEqually = "Share Equally";

  /// <summary>Edits a region's details: a region menu item.</summary>
  public const string EditRegion = "Edit…";

  /// <summary>Renames a region: a region menu item.</summary>
  public const string RenameRegion = "Rename…";

  /// <summary>Changes a region's color: a region menu item.</summary>
  public const string RegionColor = "Color…";

  /// <summary>Removes a region and keeps the nodes in it: a region menu item.</summary>
  public const string RemoveRegion = "Remove";

  /// <summary>The menu item that puts the selected external packages in a new package group.</summary>
  public const string GroupPackages = "Group Packages";

  /// <summary>Removes every selected item, without asking: a menu item for several selected items.</summary>
  public const string RemoveSelected = "Remove";

  /// <summary>Edits the selected package group: a package group menu item.</summary>
  public const string EditPackageGroup = "Edit";

  /// <summary>Renames the selected package group: a package group menu item.</summary>
  public const string RenamePackageGroup = "Rename";

  /// <summary>Takes the packages out of the selected package group and removes it: a package group menu item.</summary>
  public const string Ungroup = "Ungroup";

  /// <summary>Hides an expanded box's contents again: a box menu item.</summary>
  public const string Collapse = "Collapse";

  /// <summary>Takes a box, and the lines to it, off the map until it's shown again: a box menu item.</summary>
  public const string Hide = "Hide";

  /// <summary>
  /// Brings back the lines ending at a box (or a box inside it) while connections are hidden: a box
  /// menu item.
  /// </summary>
  public const string ShowConnectionsTo = "Show Connections To This";

  /// <summary>
  /// Brings back the lines starting at a box (or a box inside it) while connections are hidden: a
  /// box menu item.
  /// </summary>
  public const string ShowConnectionsFrom = "Show Connections From This";

  /// <summary>A type box's base types: {0} is the names of the types it inherits from.</summary>
  public const string InheritsFormat = "inherits {0}";

  /// <summary>A type box's base types: {0} is the names of the interfaces it implements.</summary>
  public const string ImplementsFormat = "implements {0}";

  /// <summary>Goes between the inherits and implements parts of a type box's base types.</summary>
  public const string BaseTypesSeparator = "; ";

  /// <summary>Shows how many of a rolled-up line's links follow each pattern: a line menu item.</summary>
  public const string ShowBreakdown = "Show Breakdown";

  /// <summary>
  /// The first line of a rolled-up line's breakdown: {0} is how many links it stands for, {1} the
  /// name of the box they start in, {2} the name of the box they end in.
  /// </summary>
  public const string BreakdownHeadingFormat = "{0} links from \"{1}\" to \"{2}\":";

  /// <summary>
  /// The breakdown line for the saved link a line shows: {0} is its source point's name, {1} its
  /// target point's.
  /// </summary>
  public const string BreakdownSavedLinkFormat = "{0} → {1} (saved)";

  /// <summary>
  /// The breakdown line for a pattern links rolled up through: {0} is its name, {1} how many links,
  /// {2} the count of each of their own patterns.
  /// </summary>
  public const string BreakdownWithPartsFormat = "{0}: {1} ({2})";

  /// <summary>What goes between the counts of the links' own patterns in a breakdown line.</summary>
  public const string BreakdownPartsSeparator = ", ";

  /// <summary>Goes between the names in one part of a type box's base types.</summary>
  public const string BaseTypeNameSeparator = ", ";

  /// <summary>Edits the selected component: a component menu item.</summary>
  public const string EditComponent = "Edit";

  /// <summary>Renames the selected component: a component menu item.</summary>
  public const string RenameComponent = "Rename";

  /// <summary>Removes the selected component: a component menu item.</summary>
  public const string RemoveComponent = "Remove";

  /// <summary>Edits the selected build unit: a build unit menu item.</summary>
  public const string EditBuildUnit = "Edit";

  /// <summary>Renames the selected build unit: a build unit menu item.</summary>
  public const string RenameBuildUnit = "Rename";

  /// <summary>Changes where the selected build unit's code is: a build unit menu item.</summary>
  public const string EditCode = "Edit Code";

  /// <summary>A build unit's box menu entry that reads its code for the first time.</summary>
  public const string GenerateCode = "Generate Code";

  /// <summary>A build unit's box menu entry that reads its code again.</summary>
  public const string RefreshCode = "Refresh Code";

  /// <summary>Shown over the map while code is being generated.</summary>
  public const string GeneratingCode = "Generating code…";

  /// <summary>On the loading screen, how far the run is: {0} build units done of {1}, the run's total right then.</summary>
  public const string GenerationDoneFormat = "{0} of {1} build units done";

  /// <summary>The stage while code generates, with the member reached: {0} the stage, {1} the member's number, {2} the stage's total.</summary>
  public const string GenerationMemberCountFormat = "{0} · member {1} of {2}";

  /// <summary>The stage while a build unit's project is loaded and compiled.</summary>
  public const string LoadingProjectStage = "Loading project…";

  /// <summary>The stage while a build unit's types and members are read.</summary>
  public const string ReadingMembersStage = "Reading members";

  /// <summary>The stage while the calls between members are found.</summary>
  public const string FindingCallsStage = "Finding calls";

  /// <summary>The stage while inheritance and implementations are found.</summary>
  public const string FindingInheritanceStage = "Finding inheritance";

  /// <summary>The stage while each member's method flow is read.</summary>
  public const string ReadingMethodFlowsStage = "Reading method flows";

  /// <summary>Moves the selected build units to a component picked in a dialog: a build unit menu item.</summary>
  public const string MoveToComponent = "Move to Component…";

  /// <summary>The key, with the platform's command key, that runs Move to Component….</summary>
  public const string MoveToComponentShortcutKey = "M";

  /// <summary>Puts what's selected in a region picked in a dialog: a node or region menu item.</summary>
  public const string MoveToRegion = "Move to Region…";

  /// <summary>Takes what's selected out of its region: a placed node's or nested region's menu item.</summary>
  public const string RemoveFromRegion = "Remove from Region";

  /// <summary>Removes the selected build unit: a build unit menu item.</summary>
  public const string RemoveBuildUnit = "Remove";

  /// <summary>Removes the selected link: a link line's menu item.</summary>
  public const string RemoveIntegration = "Remove";

  /// <summary>Opens the selected box's code in the code editor: a box menu item.</summary>
  public const string OpenInEditor = "Open in Editor";

  /// <summary>The key, with the platform's command key, that runs Open in Editor.</summary>
  public const string OpenInEditorShortcutKey = "G";

  /// <summary>Why the code editor didn't open: {0} is the program, {1} what went wrong.</summary>
  public const string CodeEditorCannotStartFormat =
    "The code editor couldn't be started ({0}): {1} Check that it's installed and on the path, or pick another with Edit → Code Editor….";

  /// <summary>The title of the hint shown the first time code opens in the computer's default app.</summary>
  public const string EditorHintTitle = "Pick a code editor";

  /// <summary>The hint shown the first time code opens in the computer's default app.</summary>
  public const string EditorHintQuestion =
    "The file opened in your computer's default app, at the top. Pick a code editor to open code at the line it's written on.";

  /// <summary>Confirms the code editor hint, opening Edit → Code Editor….</summary>
  public const string EditorHintConfirm = "Pick Editor…";

  /// <summary>The status of an item the open plan adds.</summary>
  public const string PlanNew = "New";

  /// <summary>The status of an item the open plan removes.</summary>
  public const string PlanRemoved = "Removed";

  /// <summary>The status of an item the open plan changes in another way.</summary>
  public const string PlanModified = "Modified";

  /// <summary>The status of an item the open plan gives a new ID or name.</summary>
  public const string PlanRenamed = "Renamed";

  /// <summary>The status of an item the open plan moves to another parent.</summary>
  public const string PlanMoved = "Moved";

  /// <summary>Goes between an item's plan statuses, such as "Renamed, Moved".</summary>
  public const string PlanStatusSeparator = ", ";

  /// <summary>Reverts the open plan's change to an item and everything inside it: a box, line and change list item.</summary>
  public const string RevertChange = "Revert Change";

  /// <summary>The badge on a box whose change in the open plan no longer lines up; its tooltip says why.</summary>
  public const string PlanProblemBadge = "⚠ Plan";

  /// <summary>The change list's heading, above the plan's title.</summary>
  public const string PlanChangesHeading = "Plan changes";

  /// <summary>The change list's text when the plan changes nothing yet.</summary>
  public const string PlanChangesEmpty = "No changes yet.";

  /// <summary>The change list's view mode choice that shows the tree as it follows the map.</summary>
  public const string ChangeListStructured = "Structured";

  /// <summary>The change list's view mode choice that folds runs of single entries onto one line.</summary>
  public const string ChangeListCompact = "Compact";

  /// <summary>The change list's view mode choice that lists only the entries the plan changes itself.</summary>
  public const string ChangeListMinimal = "Minimal";

  /// <summary>The comments list's heading, with how many threads it lists.</summary>
  public const string CommentsHeadingFormat = "Comments ({0})";

  /// <summary>A side panel section's toggle while the section is open: clicking it hides the section's contents.</summary>
  public const string SectionCollapse = "Collapse";

  /// <summary>The change list's hide button's tooltip: hides it to a strip at the map's edge.</summary>
  public const string HidePlanChanges = "Hide the change list";

  /// <summary>The change list's hide button: an arrow pointing at the map's edge.</summary>
  public const string HidePlanChangesGlyph = "‹";

  /// <summary>The tooltip of the strip the change list is hidden to: clicking it brings it back.</summary>
  public const string ShowPlanChanges = "Show the change list";

  /// <summary>The strip the change list is hidden to: an arrow pointing back into the map.</summary>
  public const string ShowPlanChangesGlyph = "›";

  /// <summary>A side panel section's toggle while the section is collapsed: clicking it shows the contents again.</summary>
  public const string SectionExpand = "Expand";

  /// <summary>The comments list's text when the plan has no threads.</summary>
  public const string CommentsEmpty = "No comments yet.";

  /// <summary>Goes between the names of what a comment is on, in the comments list.</summary>
  public const string CommentTargetSeparator = ", ";

  /// <summary>A comments list row's first names, then how many more the comment is on.</summary>
  public const string CommentTargetsMoreFormat = "{0} +{1} more";

  /// <summary>A line a comment is on, in the comments list: its two ends.</summary>
  public const string CommentLineFormat = "{0} → {1}";

  /// <summary>Where an inside comment is, in the comments list: the node it's inside.</summary>
  public const string CommentInsideFormat = "Inside {0}";

  /// <summary>Where a comment inside the world view is, in the comments list.</summary>
  public const string CommentInsideWorld = "World view";

  /// <summary>A comments list row's reply count when there's one reply.</summary>
  public const string CommentOneReply = "1 reply";

  /// <summary>A comments list row's reply count for none or several.</summary>
  public const string CommentRepliesFormat = "{0} replies";

  /// <summary>Who replied last to a thread, in the comments list.</summary>
  public const string CommentLastReplierFormat = "last: {0}";

  /// <summary>The palette's heading.</summary>
  public const string PaletteHeading = "Drag onto the map:";

  /// <summary>The palette entry that adds an external system.</summary>
  public const string PaletteExternalSystem = "External system";

  /// <summary>The palette entry that adds a component.</summary>
  public const string PaletteComponent = "Component";

  /// <summary>The palette entry for a region.</summary>
  public const string PaletteRegion = "Region";

  /// <summary>The palette entry that adds a build unit.</summary>
  public const string PaletteBuildUnit = "Build unit";

  /// <summary>The palette entry that adds an external package.</summary>
  public const string PaletteExternalPackage = "External package";

  /// <summary>The palette entry that adds a step using a member to a method flow.</summary>
  public const string PaletteMemberUse = "Member use";

  /// <summary>The palette entry that adds a decision to a method flow.</summary>
  public const string PaletteDecision = "Decision";

  /// <summary>The palette entry that adds a loop to a method flow.</summary>
  public const string PaletteLoop = "Loop";

  /// <summary>The palette entry that adds a try block to a method flow.</summary>
  public const string PaletteTryBlock = "Try block";

  /// <summary>The palette entry that adds an exit to a method flow.</summary>
  public const string PaletteExit = "Exit";

  /// <summary>Picks a code box to move under the open plan, until it's pasted somewhere: a code box menu item.</summary>
  public const string Cut = "Cut";

  /// <summary>Moves the cut code item into a box under the open plan: a code box menu item.</summary>
  public const string Paste = "Paste";

  /// <summary>Removes the selected code item or package in the open plan: a code box menu item.</summary>
  public const string RemoveCodeItem = "Remove";

  /// <summary>The details panel's title for a palette draft: {0} is the palette entry.</summary>
  public const string NewItemFormat = "New {0}";

  /// <summary>The details panel's ID label.</summary>
  public const string DetailsId = "ID";

  /// <summary>The details panel's name label.</summary>
  public const string DetailsName = "Name";

  /// <summary>The details panel's kind label.</summary>
  public const string DetailsKind = "Kind";

  /// <summary>The details panel's description label.</summary>
  public const string DetailsDescription = "Description";

  /// <summary>The details panel's version label.</summary>
  public const string DetailsVersion = "Version";

  /// <summary>The details panel's parent label.</summary>
  public const string DetailsParent = "Parent (code key; empty for the top)";

  /// <summary>The details panel's Apply button.</summary>
  public const string DetailsApply = "Apply";

  /// <summary>
  /// The box menu's item that brings back the hidden boxes joined to the box by a line, one step out.
  /// </summary>
  public const string ShowConnectedNodes = "Show Connected Nodes";

  /// <summary>
  /// The box menu's item, under a plan, that opens only the changed boxes linked to the selected
  /// build units and code boxes, or inside them, then fits the level in view.
  /// </summary>
  public const string ExpandDiffsFromHere = "Expand Diffs From Here";

  /// <summary>
  /// The box menu's item that hides every shown box but the selected build units and code boxes,
  /// the boxes around them and the boxes inside them.
  /// </summary>
  public const string HideEverythingElse = "Hide Everything Else";

  /// <summary>What a level says when Diffs Only hid every box on it.</summary>
  public const string DiffsOnlyEmptyHint = "Nothing in this plan changes here.";

  /// <summary>Starts a comment thread in the open plan: on the boxes and lines selected, or inside the level shown.</summary>
  public const string Comment = "Comment";

  /// <summary>How an agent's note names its author; {0} is the email or login name.</summary>
  public const string AgentAuthorFormat = "agent ({0})";

  /// <summary>Says a note was edited; {0} is when.</summary>
  public const string EditedFormat = "edited {0}";

  /// <summary>How a note's times are shown, in this machine's time.</summary>
  public const string NoteTimeFormat = "yyyy-MM-dd HH:mm";

  /// <summary>The button that adds the reply typed under an open thread.</summary>
  public const string Reply = "Reply";

  /// <summary>The hint in an open thread's empty reply box.</summary>
  public const string ReplyHint = "Reply… (Markdown)";

  /// <summary>The button that starts editing one of this app's own notes.</summary>
  public const string EditNote = "Edit";

  /// <summary>The button that saves an edited note.</summary>
  public const string SaveNote = "Save";

  /// <summary>The button that stops editing a note without saving.</summary>
  public const string CancelEditNote = "Cancel";

  /// <summary>The button that deletes one of this app's own notes.</summary>
  public const string DeleteNote = "Delete";
}
