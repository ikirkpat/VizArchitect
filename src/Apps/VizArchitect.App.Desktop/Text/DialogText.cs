using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Text;

/// <summary>
/// Text shown in the app's dialogs.
/// </summary>
public static class DialogText
{
  /// <summary>Confirms a dialog.</summary>
  public const string Ok = "OK";

  /// <summary>Closes a dialog without doing anything.</summary>
  public const string Cancel = "Cancel";

  /// <summary>The ID field's label.</summary>
  public const string Id = "ID";

  /// <summary>The name field's label.</summary>
  public const string Name = "Name";

  /// <summary>The description field's label.</summary>
  public const string Description = "Description (optional)";

  /// <summary>The New Plan dialog's title.</summary>
  public const string NewPlanTitle = "New plan";

  /// <summary>The label of where a new plan's file goes.</summary>
  public const string SaveToLabel = "Save to:";

  /// <summary>The button that picks where a new plan's file goes.</summary>
  public const string SaveToButton = "Save to…";

  /// <summary>Where a new plan's file goes when no other place was picked.</summary>
  public const string PlansFolderSaveTo = "The system's plans folder";

  /// <summary>The Open Plan dialog's title.</summary>
  public const string OpenPlanTitle = "Open plan";

  /// <summary>The Open Plan dialog's button that opens the picked plan.</summary>
  public const string OpenPlanConfirm = "Open";

  /// <summary>The Edit Plan dialog's title.</summary>
  public const string EditPlanTitle = "Edit plan";

  /// <summary>The plan title field's label.</summary>
  public const string PlanTitleLabel = "Title";

  /// <summary>The plan links field's label.</summary>
  public const string PlanLinksLabel = "Links (optional, one per line)";

  /// <summary>The Delete Plan confirmation's title.</summary>
  public const string DeletePlanTitle = "Delete plan";

  /// <summary>The Delete Plan confirmation's question: {0} is the plan's title.</summary>
  public const string DeletePlanQuestionFormat = "Delete the plan \"{0}\" and every change in it? This can't be undone.";

  /// <summary>The Delete Plan confirmation's button.</summary>
  public const string DeletePlanConfirm = "Delete";

  /// <summary>The Revert Change confirmation's title, when it drops more than one change.</summary>
  public const string RevertChangesTitle = "Revert changes";

  /// <summary>The Revert Change confirmation's question: {0} is how many changes it drops.</summary>
  public const string RevertChangesQuestionFormat = "This reverts {0} changes: this item's, those inside it, and any build-unit links its move added or removed. Revert them?";

  /// <summary>The question asked when a pasted code item's move leaves a package reference unused.</summary>
  public const string RemoveUnusedReferenceTitle = "Remove unused package reference";

  /// <summary>
  /// The unused package reference question: {0} is the build unit the link starts at, {1} the one it
  /// ends at.
  /// </summary>
  public const string RemoveUnusedReferenceQuestionFormat = "After this move, no code in {0} uses {1}. Remove the package reference from {0} to {1}?";

  /// <summary>The unused package reference question's button.</summary>
  public const string RemoveUnusedReferenceConfirm = "Remove";

  /// <summary>The Revert Change confirmation's button.</summary>
  public const string RevertChangesConfirm = "Revert";

  /// <summary>The New system dialog's title.</summary>
  public const string NewSystemTitle = "New system";

  /// <summary>The Edit system dialog's title.</summary>
  public const string SystemDetailsTitle = "Edit system";

  /// <summary>The Edit system dialog's label over where code artifacts are saved.</summary>
  public const string CodeArtifactsLabel = "Save code artifacts to...";

  /// <summary>The choice that keeps code artifacts on this machine only.</summary>
  public const string CodeArtifactsMachineOnly = "This machine only";

  /// <summary>The choice that keeps code artifacts in the system's files.</summary>
  public const string CodeArtifactsSystemFiles = "This system's files (may highly increase Git repository size)";

  /// <summary>The label over the folder on this machine code artifacts are saved in.</summary>
  public const string CodeArtifactsFolderLabel = "Folder on this machine";

  /// <summary>Why This machine only can't be picked without a folder.</summary>
  public const string CodeArtifactsFolderNeeded =
    "Pick a folder on this machine for the code artifacts, as a full path.";

  /// <summary>The title of the question when the folder picked already holds code artifacts.</summary>
  public const string CodeArtifactsFolderInUseTitle = "Folder already holds code artifacts";

  /// <summary>The question when the folder picked holds code artifacts saved for a named system.</summary>
  public const string CodeArtifactsFolderInUseForSystemFormat =
    "{0} already holds code artifacts saved for the system \"{1}\". This system will show them as its own, and moving code artifacts there replaces them. Use it anyway?";

  /// <summary>The question when the folder picked holds code artifacts that don't say whose they are.</summary>
  public const string CodeArtifactsFolderInUseFormat =
    "{0} already holds code artifacts. This system will show them as its own, and moving code artifacts there replaces them. Use it anyway?";

  /// <summary>The button that uses a folder that already holds code artifacts.</summary>
  public const string CodeArtifactsFolderInUseConfirm = "Use This Folder";

  /// <summary>How a code artifacts question names the system's files as a place.</summary>
  public const string CodeArtifactsInSystemFiles = "this system's files";

  /// <summary>The title of the question asked when a save moves code artifacts.</summary>
  public const string CodeArtifactsCarryOverTitle = "Code artifacts are moving";

  /// <summary>The question asked when a save moves code artifacts, naming where from and where to.</summary>
  public const string CodeArtifactsCarryOverQuestionFormat =
    "Code artifacts will now be saved in {1} instead of {0}. What should happen to the ones already in {0}?";

  /// <summary>The choice that moves code artifacts to their new place.</summary>
  public const string CodeArtifactsMove = "Move";

  /// <summary>The choice that deletes code artifacts from their old place.</summary>
  public const string CodeArtifactsDelete = "Delete";

  /// <summary>The choice that leaves code artifacts where they are.</summary>
  public const string CodeArtifactsLeave = "Leave";

  /// <summary>The title of the dialog that lists this machine's code artifacts folders.</summary>
  public const string CodeArtifactsOnMachineTitle = "Code artifacts on this machine";

  /// <summary>What the dialog says when this machine keeps no code artifacts folder.</summary>
  public const string NoCodeArtifactsOnMachine = "No system keeps its code artifacts on this machine.";

  /// <summary>Marks a code artifacts folder whose system file is gone.</summary>
  public const string SystemFileMissing = "System file not found";

  /// <summary>Marks the code artifacts folder of the system open in this app.</summary>
  public const string SystemIsOpen = "Open now";

  /// <summary>The button that deletes one folder's code artifacts.</summary>
  public const string DeleteCodeArtifactsButton = "Delete…";

  /// <summary>The title of the question asked before deleting code artifacts.</summary>
  public const string DeleteCodeArtifactsTitle = "Delete code artifacts";

  /// <summary>The question asked before deleting code artifacts: {0} is the folder, {1} the system file.</summary>
  public const string DeleteCodeArtifactsQuestionFormat =
    "Delete the code artifacts in {0}, kept for {1}? The system itself isn't changed. Refresh All Code makes them again.";

  /// <summary>The button that goes ahead with deleting code artifacts.</summary>
  public const string DeleteCodeArtifactsConfirm = "Delete";

  /// <summary>Why the open system's code artifacts can't be deleted while it has unsaved work.</summary>
  public const string SaveBeforeDeletingCodeArtifacts =
    "The open system has unsaved changes. Save them first, then delete its code artifacts.";

  /// <summary>A size under a kilobyte.</summary>
  public const string BytesFormat = "{0} bytes";

  /// <summary>A size in kilobytes.</summary>
  public const string KilobytesFormat = "{0:0.#} KB";

  /// <summary>A size in megabytes.</summary>
  public const string MegabytesFormat = "{0:0.#} MB";

  /// <summary>A size in gigabytes.</summary>
  public const string GigabytesFormat = "{0:0.#} GB";

  /// <summary>The title of the picker for the folder code artifacts are saved in.</summary>
  public const string PickCodeArtifactsFolderTitle = "Choose the folder on this machine for the system's code artifacts";

  /// <summary>The Add component dialog's title.</summary>
  public const string AddComponentTitle = "Add component";

  /// <summary>The Add external system dialog's title.</summary>
  public const string AddExternalSystemTitle = "Add external system";

  /// <summary>The Edit external system dialog's title.</summary>
  public const string EditExternalSystemTitle = "Edit external system";

  /// <summary>The Rename external system dialog's title.</summary>
  public const string RenameExternalSystemTitle = "Rename external system";

  /// <summary>The Remove external system confirmation's title.</summary>
  public const string RemoveExternalSystemTitle = "Remove external system";

  /// <summary>The title of the dialog that groups external packages.</summary>
  public const string AddPackageGroupTitle = "Group packages";

  /// <summary>The title of the dialog that edits a package group.</summary>
  public const string EditPackageGroupTitle = "Edit package group";

  /// <summary>The title of the dialog that adds a region.</summary>
  public const string AddRegionTitle = "Add region";

  /// <summary>The title of the dialog that adds a sub-region.</summary>
  public const string AddSubRegionTitle = "Add sub-region";

  /// <summary>The title of the dialog that edits a region.</summary>
  public const string EditRegionTitle = "Edit region";

  /// <summary>The title of the dialog that renames a region.</summary>
  public const string RenameRegionTitle = "Rename region";

  /// <summary>The title of the dialog that changes only a region's color.</summary>
  public const string RegionColorTitle = "Region color";

  /// <summary>The title of the question asked before nested regions are removed.</summary>
  public const string RemoveRegionsTitle = "Remove regions";

  /// <summary>The question asked before nested regions are removed. Their names follow, one to a line.</summary>
  public const string NestedRegionsRemovedIntro = "These regions are nested in what you're removing, and will be removed too. The nodes in them stay in the system.";

  /// <summary>The label of a region's shapes.</summary>
  public const string ShapeLabel = "Shape";

  /// <summary>A region's rectangle shape.</summary>
  public const string RectangleShape = "Rectangle";

  /// <summary>A region's circle shape.</summary>
  public const string CircleShape = "Circle";

  /// <summary>A region's oval shape.</summary>
  public const string OvalShape = "Oval";

  /// <summary>A region's triangle shape.</summary>
  public const string TriangleShape = "Triangle";

  /// <summary>A region's hexagon shape.</summary>
  public const string HexagonShape = "Hexagon";

  /// <summary>A region's octagon shape.</summary>
  public const string OctagonShape = "Octagon";

  /// <summary>The check box that gives a region an empty middle.</summary>
  public const string Hollow = "Hollow";

  /// <summary>The label of a region's color.</summary>
  public const string ColorLabel = "Color";

  /// <summary>The label of the slider that makes a region's color brighter or darker.</summary>
  public const string BrightnessLabel = "Brightness";

  /// <summary>The title of the dialog that renames a package group.</summary>
  public const string RenamePackageGroupTitle = "Rename package group";

  /// <summary>The Remove external system question: {0} is the external system's name.</summary>
  public const string RemoveExternalSystemQuestionFormat = "Remove \"{0}\"?";

  /// <summary>The Edit component dialog's title.</summary>
  public const string EditComponentTitle = "Edit component";

  /// <summary>The Add build unit dialog's title.</summary>
  public const string AddBuildUnitTitle = "Add build unit";

  /// <summary>The Edit build unit dialog's title.</summary>
  public const string EditBuildUnitTitle = "Edit build unit";

  /// <summary>The Rename build unit dialog's title.</summary>
  public const string RenameBuildUnitTitle = "Rename build unit";

  /// <summary>The Edit Code dialog's title.</summary>
  public const string EditCodeTitle = "Edit code";

  /// <summary>The Remove build unit confirmation's title.</summary>
  public const string RemoveBuildUnitTitle = "Remove build unit";

  /// <summary>The Remove build unit question: {0} is the build unit's name.</summary>
  public const string RemoveBuildUnitQuestionFormat = "Remove \"{0}\"?";

  /// <summary>
  /// The Remove question for a build unit or external system that has links: {0} is its name. One
  /// <see cref="LinkCountLineFormat"/> line per pattern follows it.
  /// </summary>
  public const string RemoveWithLinksQuestionFormat = "Remove \"{0}\"? Its integrations will be removed too.";

  /// <summary>One line of the links a removal takes away: {0} is a pattern's name, {1} how many.</summary>
  public const string LinkCountLineFormat = "{0}: {1}";

  /// <summary>The label of a build unit's code path field.</summary>
  public const string CodePathLabel = "Code path (inside the code location)";

  /// <summary>The title of the question asked after a build unit gets a language adapter and a code path.</summary>
  public const string GenerateNowTitle = "Generate code";

  /// <summary>Asked after a build unit is added, or its code path is set, with a language adapter.</summary>
  public const string GenerateNowQuestion = "Generate this build unit's code now?";

  /// <summary>The button that generates the code now.</summary>
  public const string Generate = "Generate";

  /// <summary>The first line of the message listing build units whose code couldn't be read.</summary>
  public const string CodeProblemsHeading = "Some code couldn't be read:";

  /// <summary>One line of that message: {0} is a build unit's name, {1} why its code couldn't be read.</summary>
  public const string CodeProblemLineFormat = "{0}: {1}";

  /// <summary>Label for the build unit's language adapter picker.</summary>
  public const string LanguageAdapterLabel = "Language adapter (reads the code)";

  /// <summary>The build unit dialog's component label, shown when editing in a plan.</summary>
  public const string ComponentLabel = "Component";

  /// <summary>The language adapter picker's entry for no adapter.</summary>
  public const string NoLanguageAdapter = "None";

  /// <summary>Picks a build unit's code file.</summary>
  public const string BrowseFile = "Browse file…";

  /// <summary>Picks a build unit's code folder.</summary>
  public const string BrowseFolder = "Browse folder…";

  /// <summary>The Rename component dialog's title.</summary>
  public const string RenameComponentTitle = "Rename component";

  /// <summary>The code location dialog's title.</summary>
  public const string CodeLocationTitle = "System Code Location";

  /// <summary>The code location dialog's path label.</summary>
  public const string CodePath = "Where the code is (leave empty to only switch which one is used)";

  /// <summary>Picks the code folder.</summary>
  public const string Browse = "Browse…";

  /// <summary>Keeps the code location on this machine only.</summary>
  public const string KeepOnThisMachine = "Keep on this machine only";

  /// <summary>Shares the code location with everyone who opens the system.</summary>
  public const string ShareWithSystem = "Share with the system (saved as a path relative to its folder)";

  /// <summary>Uses this machine's code location.</summary>
  public const string UseThisMachines = "Use this machine's code location";

  /// <summary>Uses the shared code location.</summary>
  public const string UseShared = "Use the shared code location";

  /// <summary>The Remove component confirmation's title.</summary>
  public const string RemoveComponentTitle = "Remove component";

  /// <summary>The Remove component question: {0} is the component's name.</summary>
  public const string RemoveComponentQuestionFormat = "Remove \"{0}\"? Anything it owns will be removed with it.";

  /// <summary>The Reset Layout confirmation's title.</summary>
  public const string ResetLayoutTitle = "Reset layout";

  /// <summary>The Reset Layout question.</summary>
  public const string ResetLayoutQuestion = "Lay out every box on this level again? Boxes you moved will move back.";

  /// <summary>The Reset Layout question when the level's regions are reset too.</summary>
  public const string ResetLayoutWithRegionsQuestion =
    "Lay out every box and region on this level again? Boxes you moved will move back, and regions will lose the position, rotation and size they have here. Resetting the regions is an unsaved change.";

  /// <summary>Confirms resetting the layout.</summary>
  public const string ResetLayoutConfirm = "Reset";

  /// <summary>The View → Layout confirmation's title.</summary>
  public const string ChangeLayoutTitle = "Change layout";

  /// <summary>The View → Layout question: changing which way boxes are laid out resets every level.</summary>
  public const string ChangeLayoutQuestion = "Lay out every level again this way? Boxes you moved will move back.";

  /// <summary>Confirms changing which way boxes are laid out.</summary>
  public const string ChangeLayoutConfirm = "Change";

  /// <summary>Confirms removing something.</summary>
  public const string Remove = "Remove";

  /// <summary>Shown when the code location dialog is confirmed with nothing to do.</summary>
  public const string ChooseCodeLocation = "Choose where the system's code is.";

  /// <summary>The error message box's title.</summary>
  public const string ErrorTitle = "Something went wrong";

  /// <summary>The unsaved work prompt's title.</summary>
  public const string UnsavedTitle = "Unsaved work";

  /// <summary>The unsaved work prompt's question.</summary>
  public const string UnsavedQuestion = "This system has work that hasn't been saved. Save it first?";

  /// <summary>Saves, then goes ahead.</summary>
  public const string Save = "Save";

  /// <summary>Drops the work, then goes ahead.</summary>
  public const string Discard = "Discard";

  /// <summary>The title of the picker for a new system folder.</summary>
  public const string PickFolderToSaveTitle = "Choose an empty folder for the system";

  /// <summary>The title of the picker for a system file to open.</summary>
  public const string PickSystemFileToOpenTitle = "Open a system file";

  /// <summary>The name the system file picker shows for <c>.vas</c> files.</summary>
  public const string SystemFileTypeName = "VizArchitect system";

  /// <summary>The title of File → Open…'s picker, for a system file or a plan file.</summary>
  public const string PickSystemOrPlanFileToOpenTitle = "Open a system or plan file";

  /// <summary>The name File → Open…'s picker shows for <c>.vas</c> and <c>.vap</c> files together.</summary>
  public const string SystemOrPlanFileTypeName = "VizArchitect system or plan";

  /// <summary>
  /// Says File → Open… was given a file that's neither a system file nor a plan file; {0} is the
  /// file's name.
  /// </summary>
  public const string NotSystemOrPlanFileFormat = $"{{0}} isn't a system or plan file: system files end in {SystemFileFormat.Extension} and plan files in {PlanFileFormat.Extension}.";

  /// <summary>The title of the dialog that asks which system to open a plan file with.</summary>
  public const string PlanSystemTitle = "Open the plan with which system?";

  /// <summary>Says the path below is the system the plan was made from.</summary>
  public const string PlanSystemFoundLabel = "This plan was made from the system at:";

  /// <summary>Says the system the plan was made from isn't where the plan says.</summary>
  public const string PlanSystemNotFoundLabel = "This plan was made from a system that's no longer at:";

  /// <summary>Says the path below is the system the plan was made from, which isn't the open one.</summary>
  public const string PlanSystemOtherLabel = "This plan was made from another system:";

  /// <summary>The button that opens a plan file over the open system; {0} is its name.</summary>
  public const string UseOpenSystemButtonFormat = "Use {0}";

  /// <summary>The button that opens a plan file with the system it names.</summary>
  public const string UsePlansSystemButton = "Open with This System";

  /// <summary>The button that picks another system to open a plan file with.</summary>
  public const string ChooseAnotherSystemButton = "Choose Another System…";

  /// <summary>The title of the picker for a plan file to open.</summary>
  public const string PickPlanFileToOpenTitle = "Open a plan file";

  /// <summary>The Open Plan dialog's button that picks a plan file anywhere.</summary>
  public const string BrowseButton = "Browse…";

  /// <summary>The title of the picker for where to save a plan file.</summary>
  public const string PickPlanFileToSaveTitle = "Save the plan as";

  /// <summary>The name the plan file picker shows for <c>.vap</c> files.</summary>
  public const string PlanFileTypeName = "VizArchitect plan";

  /// <summary>The title of the picker for the code's folder.</summary>
  public const string PickCodeFolderTitle = "Choose where the system's code is";

  /// <summary>The title of the picker for a build unit's code file.</summary>
  public const string PickBuildUnitFileTitle = "Choose the file the build unit's code is in";

  /// <summary>The title of the picker for a build unit's code folder.</summary>
  public const string PickBuildUnitFolderTitle = "Choose the folder the build unit's code is in";

  /// <summary>The title of the message that breaks a rolled-up line down by pattern.</summary>
  public const string BreakdownTitle = "Connection breakdown";

  /// <summary>The title of the dialog that finds and shows hidden boxes.</summary>
  public const string ShowHiddenTitle = "Show hidden boxes";

  /// <summary>The hint in the hidden boxes dialog's search box.</summary>
  public const string SearchHidden = "Search hidden boxes";

  /// <summary>How the hidden boxes dialog says what clicking does.</summary>
  public const string ShowHiddenHint = "Pick a box to show it. Hold Ctrl or Shift to pick several.";

  /// <summary>The title of View → Find.</summary>
  public const string FindTitle = "Find";

  /// <summary>The hint in View → Find's search box.</summary>
  public const string FindSearchPlaceholder = "Part of a name";

  /// <summary>View → Find's check box that also searches outside the level shown.</summary>
  public const string SearchEntireSystem = "Search Entire System";

  /// <summary>How to pick an item in View → Find.</summary>
  public const string FindHint = "Use the arrow keys and Enter, or double-click an item, to go to it.";

  /// <summary>The title of Move to Component….</summary>
  public const string MoveToComponentTitle = "Move to Component";

  /// <summary>The hint in Move to Component…'s search box.</summary>
  public const string MoveToComponentSearchPlaceholder = "Part of a component's name";

  /// <summary>How to pick a component in Move to Component….</summary>
  public const string MoveToComponentHint = "Use the arrow keys and Enter, or double-click a component, to move the build units into it.";

  /// <summary>Why Move to Component… can't move anything yet: no component is picked.</summary>
  public const string PickAComponentReason = "Pick a component to move the build units into.";

  /// <summary>Moves the items into the picked component or region.</summary>
  public const string Move = "Move";

  /// <summary>The title of Move to Region….</summary>
  public const string MoveToRegionTitle = "Move to Region";

  /// <summary>The hint in Move to Region…'s search box.</summary>
  public const string MoveToRegionSearchPlaceholder = "Part of a region's name";

  /// <summary>How to pick a region in Move to Region….</summary>
  public const string MoveToRegionHint = "Use the arrow keys and Enter, or double-click a region, to move what's selected into it.";

  /// <summary>Why Move to Region… can't move anything yet: no region is picked.</summary>
  public const string PickARegionReason = "Pick a region to move into.";

  /// <summary>The title of the question asked before a move drops placements or connections.</summary>
  public const string MoveDropsTitle = "Move Anyway?";

  /// <summary>What comes before the nodes a move takes out of their regions.</summary>
  public const string PlacementsDroppedIntro = "These are inside what you're moving, and would leave their own regions:";

  /// <summary>A node a move takes out of its region: its name and the region's.</summary>
  public const string PlacementDroppedFormat = "• {0}, in {1}";

  /// <summary>What comes before the connections a move removes.</summary>
  public const string ConnectionsDroppedIntro = "These connections would be removed, since a region can't be connected to one it's in:";

  /// <summary>A connection a move removes: its source, its pattern and its target.</summary>
  public const string ConnectionDroppedFormat = "• {0} {1} {2}";

  /// <summary>What goes between the names of the items holding a found item.</summary>
  public const string FindContextSeparator = " › ";

  /// <summary>Closes a dialog whose changes already happened.</summary>
  public const string Close = "Close";

  /// <summary>The Take Over confirmation's title.</summary>
  public const string TakeOverTitle = "Take over";

  /// <summary>The Take Over question.</summary>
  public const string TakeOverQuestion =
    "End the command-line session and edit the system here? The agent's next change will be refused.";

  /// <summary>Confirms Take Over.</summary>
  public const string TakeOverConfirm = "Take Over";

  /// <summary>The Code Editor dialog's title.</summary>
  public const string CodeEditorTitle = "Code editor";

  /// <summary>What the Code Editor dialog is for.</summary>
  public const string CodeEditorIntro =
    "Open in Editor opens code in this editor, at the line it's written on. It's kept on this machine only.";

  /// <summary>The label of the Code Editor dialog's editor picker.</summary>
  public const string CodeEditorLabel = "Editor";

  /// <summary>The label of the Code Editor dialog's command field, for Other….</summary>
  public const string CodeEditorCommandLabel = "Command";

  /// <summary>The hint under the Code Editor dialog's command field.</summary>
  public const string CodeEditorCommandHint =
    "The command that starts your editor. {file} is replaced by the file's full path and {line} by its line, for example: subl {file}:{line}";

  /// <summary>Why Other… can't be picked with a command that doesn't say where the file goes.</summary>
  public const string CodeEditorCommandNeedsFile =
    "The command must contain {file}, where the file's path goes.";

  /// <summary>Visual Studio Code's name in the editor picker.</summary>
  public const string VsCodeEditorName = "Visual Studio Code";

  /// <summary>JetBrains Rider's name in the editor picker.</summary>
  public const string RiderEditorName = "JetBrains Rider";

  /// <summary>Visual Studio's name in the editor picker.</summary>
  public const string VisualStudioEditorName = "Visual Studio";

  /// <summary>The editor picker's entry for an editor given by its command.</summary>
  public const string OtherEditorName = "Other…";

  /// <summary>The Comment dialog's title.</summary>
  public const string CommentTitle = "Comment";

  /// <summary>Says what the Comment dialog's text box takes.</summary>
  public const string CommentHint = "Write your comment. Markdown is shown formatted.";

  /// <summary>The title of the question asked before deleting a thread's comment.</summary>
  public const string DeleteThreadTitle = "Delete comment";

  /// <summary>Asked before deleting a thread's comment, which deletes its replies too.</summary>
  public const string DeleteThreadQuestion = "Delete this comment and every reply to it? This can't be undone.";

  /// <summary>The button that deletes the thread.</summary>
  public const string DeleteThreadConfirm = "Delete";
}
