namespace VizArchitect.App.Cli.Text;

/// <summary>
/// Every message the command-line app itself prints: command and option descriptions, and its
/// own errors. Messages about broken rules or unreadable folders come from Core and are printed as
/// they are.
/// </summary>
public static class CliText
{
  /// <summary>The app's own description, at the root of the command tree.</summary>
  public const string AppDescription =
    "VizArchitect's command-line app: look at and change a system folder. Every answer is JSON unless --text is given. Read `vizarchitect man` (or `man vizarchitect` after `vizarchitect man --install`) and the docs folder beside the app; `describe` gives its path.";

  /// <summary>Describes the <c>--system</c> option.</summary>
  public const string SystemOption = "The system file (.vas) to work on. Defaults to the one .vas file in the current folder.";

  /// <summary>Describes the <c>--text</c> option.</summary>
  public const string TextOption = "Print readable text instead of JSON.";

  /// <summary>Describes <c>describe</c>.</summary>
  public const string DescribeCommand =
    "List every command, with its arguments, its options and the result it prints. Needs no system folder.";

  /// <summary>The shape of <c>describe</c>'s result.</summary>
  public const string DescribeResult =
    "{ commands: [{ path, description, arguments: [{ name, isRequired, description }], options: [...], result, resultFields: [{ name, meaning }], failures: [{ kind, when }] }], docs: { manPage, folder }, planFields: [{ name, meaning }] }";

  /// <summary>Describes the <c>system</c> command group.</summary>
  public const string SystemGroup = "The system's own details.";

  /// <summary>Describes <c>system show</c>.</summary>
  public const string SystemShowCommand = "Show the system's details.";

  /// <summary>Describes the <c>plan</c> command group.</summary>
  public const string PlanGroup =
    "The system's plans: list, show, start, edit, remove, copy and revert them. These commands ignore VIZARCHITECT_PLAN.";

  /// <summary>Describes <c>plan list</c>.</summary>
  public const string PlanListCommand =
    "List the system's plans: those in its plans folder, then this machine's recent plan files for it, newest first.";

  /// <summary>The shape of <c>plan list</c>'s result.</summary>
  public const string PlanListResult = "[{ id, title, file?, recent }]";

  /// <summary>Describes <c>plan show</c>.</summary>
  public const string PlanShowCommand = "Show a plan's details and the change tree of everything it changes.";

  /// <summary>The shape of a plan's details and change tree.</summary>
  public const string PlanShowResult =
    "{ id, title, description?, links, createdAt, updatedAt, file?, recent, changes: [{ item, kind, name, planStatus, what?, planProblem?, level?, children }] }";

  /// <summary>Describes the plan argument of the <c>plan</c> commands.</summary>
  public const string PlanArgument =
    "The plan: its ID in the plans folder, or its .vap file anywhere. A .vap file with no --system opens the system the file names.";

  /// <summary>Why a plan can't start at a file that's already there; {0} is the file.</summary>
  public const string PlanFileAlreadyThereFormat =
    "There's already a file at {0}. Pick another --path.";

  /// <summary>Why <c>--plan</c> can't go with a <c>plan</c> command.</summary>
  public const string PlanOptionWithPlanCommandReason =
    "The plan commands name their plan as an argument, not with --plan.";

  /// <summary>Means a plan's <c>changes</c> field.</summary>
  public const string PlanChangesField =
    "The plan's change tree: each item it changes, with planStatus, what changed and the items inside it.";

  /// <summary>Means a plan's <c>file</c> field.</summary>
  public const string PlanFileField = "The full path of the plan's file; left out before the system's first save.";

  /// <summary>Means a plan's <c>recent</c> field.</summary>
  public const string PlanRecentField =
    "Whether the plan's file is outside the plans folder, listed from this machine's recent plans.";

  /// <summary>Describes <c>system create</c>.</summary>
  public const string SystemCreateCommand =
    "Create a system and save it straight into a folder that's empty or doesn't exist yet.";

  /// <summary>The shape of a system's details.</summary>
  public const string SystemResult = "{ id, name, description?, lastRefreshedAt?, codeLocation?, codeArtifacts, codeArtifactsFolder? }";

  /// <summary>Describes the folder argument of <c>system create</c>.</summary>
  public const string NewSystemFolderArgument =
    "The folder to save the new system in: empty, or not there yet. The system file is named after the system's ID.";

  /// <summary>Describes an <c>--id</c> option.</summary>
  public const string IdOption = "The item's ID: a-z, 0-9 and -, starting with a letter.";

  /// <summary>Describes a <c>--name</c> option.</summary>
  public const string NameOption = "The item's name.";

  /// <summary>Describes a <c>--description</c> option.</summary>
  public const string DescriptionOption = "The item's description. Leave it out for none.";

  /// <summary>Describes the <c>component</c> command group.</summary>
  public const string ComponentGroup = "The system's components.";

  /// <summary>Describes <c>component list</c>.</summary>
  public const string ComponentListCommand = "List every component.";

  /// <summary>The shape of <c>component list</c>'s result.</summary>
  public const string ComponentListResult = "{ components: [{ id, name, description? }] }";

  /// <summary>Describes the <c>build-unit</c> command group.</summary>
  public const string BuildUnitGroup = "The build units inside the components.";

  /// <summary>Describes <c>build-unit list</c>.</summary>
  public const string BuildUnitListCommand =
    "List build units, with where their code is, when it was last read, and why it couldn't be.";

  /// <summary>The shape of a list of build units.</summary>
  public const string BuildUnitListResult =
    "{ buildUnits: [{ componentId, id, name, description?, codePath?, languageAdapter?, lastGeneratedAt?, codeProblem? }] }";

  /// <summary>Describes <c>build-unit list --component</c>.</summary>
  public const string ComponentFilterOption = "Only the build units of this component (its ID).";

  /// <summary>Describes the <c>external-system</c> command group.</summary>
  public const string ExternalSystemGroup = "The systems the system talks to.";

  /// <summary>Describes <c>external-system list</c>.</summary>
  public const string ExternalSystemListCommand = "List every external system.";

  /// <summary>The shape of <c>external-system list</c>'s result.</summary>
  public const string ExternalSystemListResult = "{ externalSystems: [{ id, name, description? }] }";

  /// <summary>Describes the <c>link</c> command group.</summary>
  public const string LinkGroup = "Saved links between build units, and between systems.";

  /// <summary>Describes <c>link list</c>.</summary>
  public const string LinkListCommand = "List the saved links, or only those touching a scope.";

  /// <summary>The shape of <c>link list</c>'s result.</summary>
  public const string LinkListResult =
    "{ links: [{ source, sourcePoint, target, targetPoint, pattern, patternId, isFromCode }] }";

  /// <summary>Describes <c>link list --scope</c>.</summary>
  public const string LinkScopeOption = "Only links with an end in this scope: " + ScopeForms;

  /// <summary>Describes <c>link targets</c>.</summary>
  public const string LinkTargetsCommand =
    "List what a link from a source point could end at, through which target points and patterns, or why not.";

  /// <summary>The shape of <c>link targets</c>' result.</summary>
  public const string LinkTargetsResult = "{ targets: [{ item, pairs: [{ targetPoint, pattern }], refusedReason? }] }";

  /// <summary>Describes a link's source argument.</summary>
  public const string LinkSourceArgument = "Where the link starts: " + LinkEndForms;

  /// <summary>Describes <c>link targets --point</c>.</summary>
  public const string SourcePointOption = "The ID of the source integration point (see patterns list).";

  /// <summary>Describes the <c>map</c> command group.</summary>
  public const string MapGroup = "What the map shows.";

  /// <summary>Describes <c>map show</c>.</summary>
  public const string MapShowCommand =
    "Show one map level: its boxes and lines, rolled up to the boxes directly inside the scope unless boxes are opened.";

  /// <summary>The shape of <c>map show</c>'s result.</summary>
  public const string MapShowResult =
    "{ scope, path: [{ name, scope }], boxes: [{ key, kind, name, ownership, canOpen, isOpen, children: [...], code?: { file?, path?, line?, problem? }, hasLeftOutNeighbors?, region?: { shape?, hollow, color, middle?, order?, share?, x?, y?, rotation?, width?, height?, middleWidth?, middleHeight? } }], lines: [{ from, to, pattern?, count, isRollUp, breakdown: [{ pattern, count, below: [...] }], mismatch?, isMissingReference }] }";

  /// <summary>Describes <c>map show --scope</c>.</summary>
  public const string MapScopeOption = "The level to show: " + ScopeForms;

  /// <summary>Describes <c>map show --open</c>.</summary>
  public const string OpenOption = "Boxes to show open, as expanding them on the map does. Give it once per box.";

  /// <summary>Describes <c>map show --packages</c>.</summary>
  public const string PackagesOption = "Show external packages.";

  /// <summary>Describes <c>map show --platform-libraries</c>.</summary>
  public const string PlatformLibrariesOption = "Show platform libraries among the packages.";

  /// <summary>Describes <c>--grouping</c>.</summary>
  public const string GroupingOption =
    "How build units' code is grouped: namespace or folder. Defaults to the languages' own grouping (namespace for C#).";

  /// <summary>Describes <c>map show --no-other-build-units</c>.</summary>
  public const string NoOtherBuildUnitsOption = "Below a build unit, leave out other build units and their links.";

  /// <summary>Describes <c>map show --diffs-only</c> and <c>flow show --diffs-only</c>.</summary>
  public const string DiffsOnlyOption =
    "Under a plan, show only what the plan changes or flags, what a line the plan changes joins to those (one step out), and what holds them. Each item shown says whether it has neighbors left out (hasLeftOutNeighbors). Needs --plan.";

  /// <summary>Describes the <c>hasLeftOutNeighbors</c> field of <c>map show</c> and <c>flow show</c>.</summary>
  public const string HasLeftOutNeighborsField =
    "Whether a box joined to it by a line was left out by --diffs-only; only with --diffs-only.";

  /// <summary>Describes <c>find</c>.</summary>
  public const string FindCommand =
    "Find components, build units, code and regions by part of their name, best match first, as View > Find does.";

  /// <summary>The shape of <c>find</c>'s result.</summary>
  public const string FindResult = "{ items: [{ name, kind, context, place, level? }] }";

  /// <summary>Describes <c>find</c>'s text argument.</summary>
  public const string FindTextArgument = "Part of the name to look for.";

  /// <summary>Describes <c>find --scope</c>.</summary>
  public const string FindScopeOption = "The level looked from: its own boxes first, then what's inside them. " + ScopeForms;

  /// <summary>Describes <c>find --everywhere</c>.</summary>
  public const string EverywhereOption = "Also look in the rest of the system.";

  /// <summary>Describes the <c>patterns</c> command group.</summary>
  public const string PatternsGroup = "The built-in integration patterns.";

  /// <summary>Describes <c>patterns list</c>.</summary>
  public const string PatternsListCommand = "List the integration patterns, and the source points on each kind of item.";

  /// <summary>The shape of <c>patterns list</c>' result.</summary>
  public const string PatternsListResult = "{ patterns: [{ id, name }], points: [{ itemKind, sourcePoints: [{ id, name }] }] }";

  /// <summary>Describes the <c>code-location</c> command group.</summary>
  public const string CodeLocationGroup = "Where the system's code is on this machine.";

  /// <summary>Describes <c>code-location show</c>.</summary>
  public const string CodeLocationShowCommand = "Show both code locations, which one is picked, and the one in use.";

  /// <summary>The shape of a code location answer.</summary>
  public const string CodeLocationResult = "{ inUse?, machine?, shared?, picked? }";

  /// <summary>How a scope is written.</summary>
  public const string ScopeForms =
    "world, system, component:<id>, build-unit:<component>/<id>, package:<name>@<version>, region:<id> or node:<build-unit or package>#<code key>.";

  /// <summary>How a link end is written.</summary>
  public const string LinkEndForms =
    "system, external-system:<id>, region:<id>, build-unit:<component>/<id>, or a type or member written node:<build-unit or package>#<code key> (in a plan).";

  /// <summary>Describes <c>system edit</c>.</summary>
  public const string SystemEditCommand =
    "Change the system's ID, name or description, and save. Options left out keep what's there. Use the plan commands to start or change a plan.";

  /// <summary>Describes <c>--plan</c>.</summary>
  public const string PlanOption = "The plan to work under, by its ID in the plans folder or by its .vap file anywhere: reads show the system as planned, and changes go into the plan. A .vap file with no --system opens the system the file names. Defaults to the VIZARCHITECT_PLAN environment variable.";

  /// <summary>Describes <c>--no-plan</c>.</summary>
  public const string NoPlanOption = "Work on the actual state, ignoring the VIZARCHITECT_PLAN environment variable.";

  /// <summary>Why <c>--plan</c> can't go with <c>--no-plan</c>.</summary>
  public const string PlanWithNoPlanReason = "--plan and --no-plan can't go together.";

  /// <summary>Describes <c>plan start</c>.</summary>
  public const string PlanStartCommand =
    "Start a plan with this ID and open it, in the plans folder or at --path, and save.";

  /// <summary>Describes the ID argument of <c>plan start</c>.</summary>
  public const string NewPlanIdArgument = "The new plan's ID. It must be unique among the plans in the plans folder.";

  /// <summary>Describes <c>plan edit</c>.</summary>
  public const string PlanEditCommand =
    "Change a plan's ID, title, description or links, and save. Options left out keep what's there. A plan file named after its old ID is renamed after the new one.";

  /// <summary>Describes <c>plan remove</c>.</summary>
  public const string PlanRemoveCommand = "Delete a plan and its file, and save.";

  /// <summary>The shape of <c>plan remove</c>'s result.</summary>
  public const string PlanRemoveResult = "{ id, file? }";

  /// <summary>Describes <c>plan revert</c>.</summary>
  public const string PlanRevertCommand = "Revert every change in a plan, keeping the plan, and save.";

  /// <summary>Describes <c>plan copy</c>.</summary>
  public const string PlanCopyCommand =
    "Copy a plan's file to a folder, as <id>.vap in it, or to a .vap file. The copy names the same system, by its path from its new place. Takes no edit lock.";

  /// <summary>The shape of <c>plan copy</c>'s result.</summary>
  public const string PlanCopyResult = "{ id, title, file, systemFile }";

  /// <summary>Describes the target argument of <c>plan copy</c>.</summary>
  public const string CopyTargetArgument = "Where the copy goes: a folder, for <id>.vap in it, or a .vap file.";

  /// <summary>Describes <c>plan copy --overwrite</c>.</summary>
  public const string PlanOverwriteOption = "Write over a plan file that's already at the target.";

  /// <summary>Describes the system file a copied plan names.</summary>
  public const string PlanSystemFileField = "The full path of the system file the plan names.";

  /// <summary>Describes the <c>plan</c> commands' <c>--new-id</c>.</summary>
  public const string PlanNewIdOption = "A new ID for the plan.";

  /// <summary>Describes the <c>plan</c> commands' <c>--title</c>.</summary>
  public const string PlanTitleOption = "The plan's title.";

  /// <summary>Describes the <c>plan</c> commands' <c>--description</c>.</summary>
  public const string PlanDescriptionOption = "The plan's description; empty clears it.";

  /// <summary>Describes the <c>plan</c> commands' <c>--link</c>.</summary>
  public const string PlanLinkOption = "A link to related work (a ticket, document or pull request). Repeat it for several; the links given replace the plan's.";

  /// <summary>Describes <c>plan start --path</c>.</summary>
  public const string PlanPathOption =
    "Where the plan's file goes: a folder, for <id>.vap in it, or a .vap file. Left out, it goes in the plans folder. It names the system by its path from there.";

  /// <summary>Why <c>plan edit</c> needs an option.</summary>
  public const string PlanEditNeedsAnOptionReason = "Give --new-id, --title, --description or --link to say what to change.";

  /// <summary>Why a plan can't be found: {0} is the ID given.</summary>
  public const string NoPlanFormat = "There's no plan with the ID \"{0}\".";

  /// <summary>Describes <c>component add</c>.</summary>
  public const string ComponentAddCommand = "Add a component, and save.";

  /// <summary>Describes <c>component edit</c>.</summary>
  public const string ComponentEditCommand =
    "Change or rename a component, and save. Its build units stay with it. Options left out keep what's there.";

  /// <summary>Describes <c>component remove</c>.</summary>
  public const string ComponentRemoveCommand = "Remove a component and its build units, and save.";

  /// <summary>The shape of <c>component add</c> and <c>edit</c>'s result.</summary>
  public const string ComponentResult = "{ component: { id, name, description? } }";

  /// <summary>Describes <c>build-unit add</c>.</summary>
  public const string BuildUnitAddCommand = "Add a build unit to a component, and save.";

  /// <summary>Describes <c>build-unit edit</c>.</summary>
  public const string BuildUnitEditCommand =
    "Change or rename a build unit, or set its code path or language adapter, and save. Options left out keep what's there.";

  /// <summary>Describes <c>build-unit remove</c>.</summary>
  public const string BuildUnitRemoveCommand = "Remove a build unit and its links, and save.";

  /// <summary>Describes <c>build-unit move</c>.</summary>
  public const string BuildUnitMoveCommand = "Move a build unit, with its code and links, to another component, and save.";

  /// <summary>Describes <c>build-unit move</c>'s <c>--to</c>.</summary>
  public const string MoveToOption = "The ID of the component to move it to.";

  /// <summary>The shape of <c>build-unit add</c> and <c>edit</c>'s result.</summary>
  public const string BuildUnitResult =
    "{ buildUnit: { componentId, id, name, description?, codePath?, languageAdapter?, lastGeneratedAt?, codeProblem? } }";

  /// <summary>The result of <c>build-unit move</c>.</summary>
  public const string BuildUnitMovedResult =
    "{ buildUnit: { componentId, id, name, description?, codePath?, languageAdapter?, lastGeneratedAt?, codeProblem? }, " + DroppedPlacementsOfResult + " }";

  /// <summary>Describes a build unit's component argument.</summary>
  public const string ComponentArgument = "The ID of the component holding the build unit.";

  /// <summary>Describes <c>--code-path</c>.</summary>
  public const string CodePathOption =
    "Where the build unit's code is: a full path inside the code location, or one relative to it. Empty for none.";

  /// <summary>Describes <c>--adapter</c>.</summary>
  public const string AdapterOption = "The ID of the language adapter that reads its code, such as csharp or typescript. Empty for none.";

  /// <summary>Describes <c>external-system add</c>.</summary>
  public const string ExternalSystemAddCommand = "Add a system the system talks to, and save.";

  /// <summary>Describes <c>external-system edit</c>.</summary>
  public const string ExternalSystemEditCommand =
    "Change or rename an external system, and save. Its links follow a new ID. Options left out keep what's there.";

  /// <summary>Describes <c>external-system remove</c>.</summary>
  public const string ExternalSystemRemoveCommand = "Remove an external system and its links, and save.";

  /// <summary>The shape of <c>external-system add</c> and <c>edit</c>'s result.</summary>
  public const string ExternalSystemResult = "{ externalSystem: { id, name, description? } }";

  /// <summary>Describes an item's ID argument.</summary>
  public const string IdArgument = "The item's ID.";

  /// <summary>Describes <c>--new-id</c>.</summary>
  public const string NewIdOption = "A new ID for the item.";

  /// <summary>Describes <c>link add</c>.</summary>
  public const string LinkAddCommand =
    "Link two build units in one component, two systems, or (in a plan) two types or members, such as a planned class that implements an interface, through a pattern that pairs the points, and save.";

  /// <summary>Describes <c>link remove</c>.</summary>
  public const string LinkRemoveCommand = "Remove a link made by hand, and save.";

  /// <summary>The shape of <c>link add</c>'s result.</summary>
  public const string LinkResult = "{ link: { source, sourcePoint, target, targetPoint, pattern, patternId, isFromCode } }";

  /// <summary>Describes a link's target argument.</summary>
  public const string LinkTargetArgument = "Where the link ends: " + LinkEndForms;

  /// <summary>Describes <c>--target-point</c>.</summary>
  public const string TargetPointOption = "The ID of the target integration point (see link targets).";

  /// <summary>Describes <c>--pattern</c>.</summary>
  public const string PatternOption = "The ID of the integration pattern (see patterns list).";

  /// <summary>The result of a command with nothing to report.</summary>
  public const string EmptyResult = "{}";

  /// <summary>Describes the <c>code</c> command group.</summary>
  public const string CodeGroup = "Reading build units' code, and planning new code in a plan.";

  /// <summary>Describes the <c>package-group</c> command group.</summary>
  public const string PackageGroupsGroup = "Package groups: named groups of external packages, drawn as one box.";

  /// <summary>Describes <c>package-group add</c>.</summary>
  public const string PackageGroupsAddCommand =
    "Put external packages, by name, into a new package group, taking them out of any group they were in, and save.";

  /// <summary>Describes <c>package-group list</c>.</summary>
  public const string PackageGroupsListCommand = "List every package group and the packages in it.";

  /// <summary>Describes <c>package-group show</c>.</summary>
  public const string PackageGroupsShowCommand = "Show one package group and the packages in it.";

  /// <summary>The result of <c>package-group list</c>.</summary>
  public const string PackageGroupsListResult = "{ packageGroups: [{ id, name, description?, packages }] }";

  /// <summary>What this result field means.</summary>
  public const string PackageGroupsListField = "Every package group, in the order they were made.";

  /// <summary>Describes <c>--package</c> on the <c>package-group</c> commands.</summary>
  public const string PackageGroupsPackageOption = "An external package's name; repeat it for several.";

  /// <summary>The result of <c>package-group add</c>.</summary>
  public const string PackageGroupsResult = "{ packageGroup: { id, name, description?, packages } }";

  /// <summary>The result of <c>package-group join</c>.</summary>
  public const string PackageGroupsJoinedResult = "{ packageGroup: { id, name, description?, packages }, " + DroppedPlacementsOfResult + " }";

  /// <summary>What this result field means.</summary>
  public const string PackageGroupsField = "The package group as it is now.";

  /// <summary>What this result field means.</summary>
  public const string PackageGroupsPackagesField = "The names of the packages in the group.";

  /// <summary>Describes <c>package-group edit</c>.</summary>
  public const string PackageGroupsEditCommand =
    "Change a package group's ID, name or description, and save. Options left out keep their values; an empty description clears it.";

  /// <summary>Describes <c>package-group remove</c>.</summary>
  public const string PackageGroupsRemoveCommand = "Ungroup a package group, keeping its packages, and save.";

  /// <summary>Describes <c>package-group revert</c>.</summary>
  public const string PackageGroupsRevertCommand =
    "Revert the open plan's change to a package group and the packages put in it, or with --package only that package's place in it, and save.";

  /// <summary>Describes <c>--package</c> on <c>package-group revert</c>.</summary>
  public const string PackageGroupsRevertPackageOption = "Revert only this package's place in the group, by name.";

  /// <summary>Describes <c>package-group join</c>.</summary>
  public const string PackageGroupsJoinCommand =
    "Move external packages, by name, into a package group, taking them out of any group they were in, and save.";

  /// <summary>Describes <c>package-group leave</c>.</summary>
  public const string PackageGroupsLeaveCommand = "Take external packages, by name, out of the package group they're in, and save.";

  /// <summary>Describes the package names argument of <c>package-group join</c> and <c>leave</c>.</summary>
  public const string PackageGroupsNamesArgument = "External package names.";

  /// <summary>The message when no package group has the ID asked for.</summary>
  public const string PackageGroupsNoGroupFormat = "There's no package group with the ID \"{0}\".";

  /// <summary>Describes the <c>region</c> command group.</summary>
  public const string RegionsGroup = "Regions: named, colored areas of the map that hold nodes and other regions.";

  /// <summary>Describes <c>region list</c>.</summary>
  public const string RegionsListCommand = "List every region, with what's in it and how it's arranged.";

  /// <summary>Describes <c>region show</c>.</summary>
  public const string RegionsShowCommand = "Show one region, with what's in it and how it's arranged.";

  /// <summary>Describes <c>region add</c>.</summary>
  public const string RegionsAddCommand = "Add an empty region, and save. The map's layout places it.";

  /// <summary>The shape of one region in an answer.</summary>
  private const string RegionShapeOfResult =
    "{ id, name, description?, shape?, hollow, color, parent?, isSubRegion, surroundedBy?, middle?, regions, nodes: [{ box, name, isOnThisMachine }], levels: [{ level, x?, y?, rotation?, width?, height?, middleWidth?, middleHeight?, order?, share? }], links }";

  /// <summary>The result of <c>region list</c>.</summary>
  public const string RegionsListResult = "{ regions: [" + RegionShapeOfResult + "] }";

  /// <summary>The result of the <c>region</c> commands that print one region.</summary>
  public const string RegionsResult = "{ region: " + RegionShapeOfResult + " }";

  // The nodes a move took out of their regions, as every move prints them.
  private const string DroppedPlacementsOfResult = "droppedPlacements: [{ box, name, region }]";

  /// <summary>The result of the <c>region</c> commands that may drop something.</summary>
  public const string RegionsChangedResult =
    "{ region: " + RegionShapeOfResult + ", dropped: { placements: [{ box, name, region }], links, surroundings: [{ outer, inner }] } }";

  /// <summary>Describes <c>region place</c>.</summary>
  public const string RegionsPlaceCommand = "Put nodes or regions in a region, out of any they were in, and save.";

  /// <summary>Describes <c>region revert</c>.</summary>
  public const string RegionsRevertCommand =
    "Revert the open plan's change to a region and the nodes placed in it, or with --node only that node's place in it, and save. Plan only.";

  /// <summary>Describes <c>--node</c> on <c>region revert</c>.</summary>
  public const string RegionsRevertNodeOption = "Revert only this node's place in the region, written as a box.";

  /// <summary>Describes <c>region take-out</c>.</summary>
  public const string RegionsTakeOutCommand = "Take nodes or regions out of the regions they're in, and save.";

  /// <summary>Describes the boxes of <c>region place</c> and <c>region take-out</c>.</summary>
  public const string RegionsBoxesArgument =
    "What to move: component:<id>, external-system:<id>, build-unit:<component>/<id>, package:<name>@<version>, region:<id> or node:<build-unit or package>#<code key>.";

  /// <summary>What this result field means.</summary>
  public const string DroppedField = "What the change dropped along the way.";

  /// <summary>What this result field means.</summary>
  public const string DroppedPlacementsField = "The nodes that left their own regions, since they're now inside something that's in one.";

  /// <summary>What this result field means.</summary>
  public const string DroppedPlacementRegionField = "The ID of the region it was in.";

  /// <summary>What this result field means.</summary>
  public const string DroppedLinksField = "The connections removed, since a region can't be connected to one it's in; as link list prints them.";

  /// <summary>What this result field means.</summary>
  public const string DroppedSurroundingsField = "The regions that left another's hollow middle.";

  /// <summary>What this result field means.</summary>
  public const string DroppedSurroundingOuterField = "The ID of the region that was around it.";

  /// <summary>What this result field means.</summary>
  public const string DroppedSurroundingInnerField = "The ID of the region that left the middle.";

  /// <summary>The result of <c>region remove</c>.</summary>
  public const string RegionsRemovedResult = "{ removedRegions: [id], removedLinks: [link] }";

  /// <summary>What this result field means.</summary>
  public const string RemovedRegionsField = "The IDs of the regions removed: the one asked for, then those nested in it.";

  /// <summary>What this result field means.</summary>
  public const string RemovedLinksField = "The connections removed with them, as link list prints them.";

  /// <summary>Describes <c>region edit</c>.</summary>
  public const string RegionsEditCommand =
    "Change a region's details, what it's in, or what's around it, and save. What you leave out stays as it is. If any part is refused, nothing is saved.";

  /// <summary>Describes <c>region remove</c>.</summary>
  public const string RegionsRemoveCommand =
    "Remove a region, the regions nested in it and their connections, without asking, and save. Their nodes stay in the system, in the region around it if there is one.";

  /// <summary>Describes <c>--shape</c> on <c>region edit</c>.</summary>
  public const string RegionsEditShapeOption = "Its shape: rectangle, circle, oval, triangle, hexagon or octagon. A sub-region has none of its own.";

  /// <summary>Describes <c>--hollow</c> on <c>region edit</c>.</summary>
  public const string RegionsEditHollowOption = "Whether it has an empty middle. Making it solid lets go of the region in it.";

  /// <summary>Describes <c>--color</c> on <c>region edit</c>.</summary>
  public const string RegionsEditColorOption = "Its color, as #RRGGBB.";

  /// <summary>Describes <c>--parent</c> on <c>region edit</c>.</summary>
  public const string RegionsEditParentOption = "The ID of the region to put it in. Empty takes it out. A sub-region stops being one.";

  /// <summary>Describes <c>--sub-region</c> on <c>region edit</c>.</summary>
  public const string RegionsEditSubRegionOption =
    "Make it a part its parent is divided into. Its parent is the one it's in, or --parent. Takes no --shape or --hollow.";

  /// <summary>Describes <c>--middle-of</c> on <c>region edit</c>.</summary>
  public const string RegionsEditMiddleOfOption = "The ID of the hollow region whose middle it goes in. Empty takes it out. Can't go with --parent.";

  /// <summary>Describes <c>region arrange</c>.</summary>
  public const string RegionsArrangeCommand =
    "Move, size or turn a region on one map level, and save. What you leave out stays as it is. Giving a region in a hollow one's middle a position takes it out.";

  /// <summary>Describes <c>region share-equally</c>.</summary>
  public const string RegionsShareEquallyCommand = "Divide a region equally between the sub-regions a map level shows, and save.";

  /// <summary>Describes <c>--level</c> on <c>region arrange</c> and <c>region share-equally</c>.</summary>
  public const string RegionsLevelOption = "The map level to change. " + ScopeForms;

  /// <summary>Describes <c>--x</c>.</summary>
  public const string RegionsXOption = "How far right its center is, from the center of its parent region, if any. Goes with --y.";

  /// <summary>Describes <c>--y</c>.</summary>
  public const string RegionsYOption = "How far down its center is, from the center of its parent region, if any. Goes with --x.";

  /// <summary>Describes <c>--rotation</c>.</summary>
  public const string RegionsRotationOption = "How far it's turned clockwise, in degrees.";

  /// <summary>Describes <c>--width</c>.</summary>
  public const string RegionsWidthOption = "Its width before it's turned. The map draws it bigger when its contents don't fit. Goes with --height.";

  /// <summary>Describes <c>--height</c>.</summary>
  public const string RegionsHeightOption = "Its height before it's turned. Goes with --width.";

  /// <summary>Describes <c>--middle-width</c>.</summary>
  public const string RegionsMiddleWidthOption = "The width of its hollow middle, and of the region in it. Goes with --middle-height.";

  /// <summary>Describes <c>--middle-height</c>.</summary>
  public const string RegionsMiddleHeightOption = "The height of its hollow middle, and of the region in it. Goes with --middle-width.";

  /// <summary>Describes <c>--share</c>.</summary>
  public const string RegionsShareOption = "The part of its parent a sub-region takes up, more than 0 and at most 1.";

  /// <summary>Describes <c>--after</c>.</summary>
  public const string RegionsAfterOption = "The ID of the sub-region this one goes after. Empty puts it first.";

  /// <summary>Describes <c>--reset</c>.</summary>
  public const string RegionsResetOption =
    "Clear how the region is arranged on the level, so the map's layout places it. Can't go with any other change.";

  /// <summary>Describes <c>--middle-of</c>.</summary>
  public const string RegionsMiddleOfOption = "The ID of the hollow region whose middle it goes in. Can't go with --parent.";

  /// <summary>Describes <c>--sub-region</c>.</summary>
  public const string RegionsSubRegionOption =
    "Make it a part its parent is divided into, after any others. Needs --parent, and takes no --shape or --hollow.";

  /// <summary>The usage error when only one of two options that go together is given.</summary>
  public const string OptionsGoTogetherFormat = "{0} and {1} go together.";

  /// <summary>The usage error when two options that don't go together are given.</summary>
  public const string OptionsDontGoTogetherFormat = "{0} can't go with {1}.";

  /// <summary>The usage error when a sub-region has no parent to divide.</summary>
  public const string SubRegionNeedsParentReason = "--sub-region needs --parent.";

  /// <summary>The usage error when <c>region arrange</c> is given nothing to change.</summary>
  public const string NothingToArrangeReason = "Give at least one thing to change, such as --x and --y.";

  /// <summary>Describes <c>--shape</c>.</summary>
  public const string RegionsShapeOption = "The region's shape: rectangle, circle, oval, triangle, hexagon or octagon. Default: rectangle.";

  /// <summary>Describes <c>--hollow</c>.</summary>
  public const string RegionsHollowOption = "Give the region an empty middle, where it can surround another region.";

  /// <summary>Describes <c>--color</c>.</summary>
  public const string RegionsColorOption = "The region's color, as #RRGGBB. Default: a pastel no region on the level uses.";

  /// <summary>Describes <c>--parent</c> on the <c>region</c> commands.</summary>
  public const string RegionsParentOption = "The ID of the region to put it in.";

  /// <summary>Describes <c>region add --level</c>.</summary>
  public const string RegionsAddLevelOption = "The map level the region is made on. Default: system. " + ScopeForms;

  /// <summary>The message when no region has the ID asked for.</summary>
  public const string RegionsNoRegionFormat = "There's no region with the ID \"{0}\".";

  /// <summary>What this result field means.</summary>
  public const string RegionsListField = "Every region, in the order they were added.";

  /// <summary>What this result field means.</summary>
  public const string RegionsField = "The region as it is now.";

  /// <summary>What this result field means.</summary>
  public const string RegionShapeField = "Its shape: rectangle, circle, oval, triangle, hexagon or octagon. Left out for a sub-region, which is shaped by its parent.";

  /// <summary>What this result field means.</summary>
  public const string RegionHollowField = "Whether it has an empty middle, where it can surround another region.";

  /// <summary>What this result field means.</summary>
  public const string RegionColorField = "Its color, as #RRGGBB.";

  /// <summary>What this result field means.</summary>
  public const string RegionParentField = "The ID of the region it's in, if any.";

  /// <summary>What this result field means.</summary>
  public const string RegionIsSubRegionField = "Whether it's a part its parent is divided into.";

  /// <summary>What this result field means.</summary>
  public const string RegionSurroundedByField = "The ID of the region right around it, if any.";

  /// <summary>What this result field means.</summary>
  public const string RegionMiddleField = "The ID of the region it surrounds, if any.";

  /// <summary>What this result field means.</summary>
  public const string RegionRegionsField = "The IDs of the regions right inside it.";

  /// <summary>What this result field means.</summary>
  public const string RegionNodesField = "The nodes placed in it, in the order they were placed.";

  /// <summary>What this result field means.</summary>
  public const string RegionNodeBoxField = "The node, as map show --open takes it.";

  /// <summary>What this result field means.</summary>
  public const string RegionNodeIsOnThisMachineField = "Whether the node was found; a code item isn't until its code is read on this machine.";

  /// <summary>What this result field means.</summary>
  public const string RegionLevelsField = "How it's arranged by hand on each map level. A field left out is automatic.";

  /// <summary>What this result field means.</summary>
  public const string RegionLevelField = "The map level, as map show --scope takes it.";

  /// <summary>What this result field means.</summary>
  public const string RegionXField = "How far right its center is, from the center of its parent region, if any.";

  /// <summary>What this result field means.</summary>
  public const string RegionYField = "How far down its center is, from the center of its parent region, if any.";

  /// <summary>What this result field means.</summary>
  public const string RegionRotationField = "How far it's turned clockwise, in degrees.";

  /// <summary>What this result field means.</summary>
  public const string RegionWidthField = "Its width before it's turned.";

  /// <summary>What this result field means.</summary>
  public const string RegionHeightField = "Its height before it's turned.";

  /// <summary>What this result field means.</summary>
  public const string RegionMiddleWidthField = "The width of its hollow middle.";

  /// <summary>What this result field means.</summary>
  public const string RegionMiddleHeightField = "The height of its hollow middle.";

  /// <summary>What this result field means.</summary>
  public const string RegionOrderField = "A sub-region's place among its parent's, from 1.";

  /// <summary>What this result field means.</summary>
  public const string RegionShareField = "The part of its parent a sub-region takes up, from 0 to 1.";

  /// <summary>What this result field means.</summary>
  public const string RegionLinksField = "The connections that start or end at it, as link list prints them.";

  /// <summary>Describes the <c>package</c> command group.</summary>
  public const string PackageGroup = "Planning the external packages the system's code uses. Plan only.";

  /// <summary>Describes <c>package add</c>.</summary>
  public const string PackageAddCommand = "Add an external package to the plan given with --plan, and save. Plan only.";

  /// <summary>Describes <c>package edit</c>.</summary>
  public const string PackageEditCommand =
    "Change an external package's name or version in the plan given with --plan, and save; options left out keep what it has. Plan only.";

  /// <summary>Describes <c>component revert</c>.</summary>
  public const string ComponentRevertCommand = "Revert a component's change in the plan given with --plan, and every change inside it, and save. Plan only.";

  /// <summary>Describes <c>build-unit revert</c>.</summary>
  public const string BuildUnitRevertCommand = "Revert a build unit's change in the plan given with --plan, and every change inside it, and save. Plan only.";

  /// <summary>Describes <c>external-system revert</c>.</summary>
  public const string ExternalSystemRevertCommand = "Revert an external system's change in the plan given with --plan, and save. Plan only.";

  /// <summary>Describes <c>link revert</c>.</summary>
  public const string LinkRevertCommand = "Revert a link's change in the plan given with --plan, and save. Plan only.";

  /// <summary>Describes <c>code revert</c>.</summary>
  public const string CodeRevertCommand = "Revert a code item's change in the plan given with --plan, and every change inside it, and save. Plan only.";

  /// <summary>Describes <c>package revert</c>.</summary>
  public const string PackageRevertCommand = "Revert an external package's change in the plan given with --plan, and every change inside it, and save. Plan only.";

  /// <summary>Describes <c>package remove</c>.</summary>
  public const string PackageRemoveCommand = "Remove an external package in the plan given with --plan, and save. Plan only.";

  /// <summary>The shape of <c>package add</c> and <c>package edit</c>'s result.</summary>
  public const string PackageResult = "{ package: { key, name, version } }";

  /// <summary>Describes <c>package add</c>'s name argument.</summary>
  public const string PackageNameArgument = "The package's name.";

  /// <summary>Describes a package key argument.</summary>
  public const string PackageKeyArgument = "The package's key, written <name>@<version>.";

  /// <summary>Describes <c>--version</c>.</summary>
  public const string PackageVersionOption = "The package's version.";

  /// <summary>Says there's no such package; {0} is its key.</summary>
  public const string NoPackageFormat = "There's no package \"{0}\".";

  /// <summary>Describes <c>package.key</c>.</summary>
  public const string PackageKeyField = "The package's key, <name>@<version>.";

  /// <summary>Describes <c>package.version</c>.</summary>
  public const string PackageVersionField = "The package's version.";

  /// <summary>Describes <c>code kinds</c>.</summary>
  public const string CodeKindsCommand =
    "List the kinds of code item a plan can add to a build unit or package, with the labels --kind takes and the details --detail takes.";

  /// <summary>The shape of <c>code kinds</c>' result.</summary>
  public const string PlanningKindsResult = "{ kinds: [{ kind, labels, details: [{ name, label, isList }] }] }";

  /// <summary>Describes <c>code add</c>.</summary>
  public const string CodeAddCommand = "Add a code item to the plan given with --plan, and save. Plan only.";

  /// <summary>Describes <c>code edit</c>.</summary>
  public const string CodeEditCommand =
    "Change a code item in the plan given with --plan, and save; options left out keep what it has. Plan only.";

  /// <summary>Describes <c>code move</c>.</summary>
  public const string CodeMoveCommand = "Move a code item to another parent in the plan given with --plan, and save. Plan only.";

  /// <summary>Describes <c>code remove</c>.</summary>
  public const string CodeRemoveCommand = "Remove a code item, and what's inside it, in the plan given with --plan, and save. Plan only.";

  /// <summary>The shape of the result of a command that changes one code item.</summary>
  public const string BoxResult = "{ box: { key, kind, name, ownership, canOpen, isOpen, children, planStatus } }";

  /// <summary>Describes a code owner argument.</summary>
  public const string CodeOwnerArgument = "The build unit or package, written build-unit:<component>/<id> or package:<name>@<version>.";

  /// <summary>Describes a code node argument.</summary>
  public const string CodeNodeArgument = "The code item, written node:<build-unit or package>#<code key> (see map show).";

  /// <summary>Describes <c>code add</c>'s name argument.</summary>
  public const string CodeNameArgument = "The code item's name.";

  /// <summary>Describes <c>--kind</c>.</summary>
  public const string KindOption = "The code item's kind, as one of the labels code kinds lists, such as class.";

  /// <summary>Describes <c>code add</c>'s <c>--parent</c>.</summary>
  public const string ParentOption = "The code item to put it in, written node:<build-unit or package>#<code key>; left out, it goes at the top.";

  /// <summary>Describes <c>code move</c>'s <c>--parent</c>.</summary>
  public const string MoveParentOption =
    "Where to move it: a code item, written node:<build-unit or package>#<code key>, in any build unit or package; or a build unit (build-unit:<component>/<id>) or package (package:<name>@<version>), for its top. Left out, it moves to the top of its own build unit or package.";

  /// <summary>Describes <c>code move --remove-unused-links</c>.</summary>
  public const string RemoveUnusedLinksOption =
    "Also remove the saved package references between build units that no code uses after the move. Left out, they stay and are listed in unusedLinks.";

  /// <summary>The shape of <c>code move</c>'s result.</summary>
  public const string MovedResult =
    "{ box: { key, kind, name, ownership, canOpen, isOpen, children, planStatus }, addedLinks: [{ source, sourcePoint, target, targetPoint, pattern, patternId, isFromCode, planStatus }], unusedLinks: [same], removedUnusedLinks, " + DroppedPlacementsOfResult + " }";

  /// <summary>Describes <c>code move</c>'s added links.</summary>
  public const string MovedAddedLinksField = "The package references between build units the move added, since the item's code now needs them.";

  /// <summary>Describes <c>code move</c>'s unused links.</summary>
  public const string MovedUnusedLinksField = "The saved package references between build units that no code uses after the move.";

  /// <summary>Describes <c>code move</c>'s removedUnusedLinks.</summary>
  public const string MovedRemovedUnusedLinksField = "Whether the move removed the unused links, as --remove-unused-links asks.";

  /// <summary>Says a code move's --parent can't hold code; {0} is the text.</summary>
  public const string NotAMoveParentFormat =
    "\"{0}\" can't hold code. Give a code item (node:…), a build unit (build-unit:…) or a package (package:…).";

  /// <summary>Describes <c>--detail</c>.</summary>
  public const string DetailOption =
    "A detail, written name=value (see code kinds). Repeat it for several; repeat a list detail once per value.";

  /// <summary>Says no kind of code item has the label given; {0} is the label, {1} the labels offered.</summary>
  public const string NoKindFormat = "There's no kind of code item called \"{0}\" here. Pick one of: {1}.";

  /// <summary>Says a <c>--detail</c> isn't written name=value; {0} is what was given.</summary>
  public const string DetailWithoutEqualsFormat = "\"{0}\" isn't a detail. Write it as name=value.";

  /// <summary>Says no level shows the code item; {0} is the item.</summary>
  public const string NoBoxFormat = "There's no code item \"{0}\" here.";

  /// <summary>Says a code item can't be a link end; {0} is the item.</summary>
  public const string NotALinkEndFormat = "\"{0}\" can't be a link end: only types and members can.";

  /// <summary>Says the text names a build unit or package, not a code item; {0} is the text.</summary>
  public const string NotANodeFormat = "\"{0}\" isn't a code item. Write it as node:<build-unit or package>#<code key>.";

  /// <summary>Describes <c>code generate</c>.</summary>
  public const string CodeGenerateCommand =
    "Generate (or refresh) build units' code, and every build unit it uses that was never generated, and save. Writes progress lines to standard error while it reads.";

  /// <summary>Describes <c>code generate</c>'s argument.</summary>
  public const string BuildUnitsArgument = "The build units to generate, each written build-unit:<component>/<id>.";

  /// <summary>Describes <c>code refresh-all</c>.</summary>
  public const string CodeRefreshAllCommand =
    "Generate (or refresh) every build unit with a language adapter and a code path, and save. Writes progress lines to standard error while it reads.";

  /// <summary>Describes <c>code-location set</c>.</summary>
  public const string CodeLocationSetCommand =
    "Set the code location: kept on this machine only (--machine, written right away, no lock), or shared with the system (--shared, saved).";

  /// <summary>Describes <c>code-location set</c>'s argument.</summary>
  public const string CodeLocationPathArgument = "The code location's folder.";

  /// <summary>Describes <c>--machine</c>.</summary>
  public const string MachineOption = "Keep it on this machine only.";

  /// <summary>Describes <c>--shared</c>.</summary>
  public const string SharedOption = "Share it with the system, relative to its folder.";

  /// <summary>Describes <c>code generate --parallel</c> and <c>code refresh-all --parallel</c>.</summary>
  public const string ParallelOption =
    "How many build units to read at the same time for this run: a whole number of 1 or more. Left out, this machine's setting is used.";

  /// <summary>Why <c>--parallel</c> was refused.</summary>
  public const string ParallelBelowOneReason = "--parallel needs a whole number of 1 or more.";

  /// <summary>Why <c>code-location set</c> needs exactly one of its two options.</summary>
  public const string MachineOrSharedReason = "Give exactly one of --machine or --shared.";

  /// <summary>Describes <c>code-location pick</c>.</summary>
  public const string CodeLocationPickCommand =
    "Pick which code location this machine uses when the system has both. Written right away; takes no lock.";

  /// <summary>Describes <c>code-location pick</c>'s argument.</summary>
  public const string PickArgument = "machine or shared.";

  /// <summary>Why a command can't find a component: {0} is the ID given.</summary>
  public const string NoComponentFormat = "There's no component with the ID \"{0}\".";

  /// <summary>Why a command can't find a build unit: {0} is the component's ID, {1} the build unit's.</summary>
  public const string NoBuildUnitFormat = "The component \"{0}\" has no build unit with the ID \"{1}\".";

  /// <summary>Why a command can't find an external system: {0} is the ID given.</summary>
  public const string NoExternalSystemFormat = "There's no external system with the ID \"{0}\".";

  /// <summary>Describes <c>--session</c>.</summary>
  public const string SessionOption =
    "The token lock gave: make the change in that session. Defaults to the VIZARCHITECT_SESSION environment variable; without either, the change holds the edit lock only while it runs.";

  /// <summary>Describes <c>lock</c>.</summary>
  public const string LockCommand =
    "Start a session: take the system's edit lock so only this agent can change it, and print the session's token. Pass the token to change commands; the session lapses after 10 minutes with no command.";

  /// <summary>The shape of <c>lock</c>'s result.</summary>
  public const string LockResult = "{ session, since }";

  /// <summary>Describes <c>unlock</c>.</summary>
  public const string UnlockCommand = "End a session, letting go of the edit lock.";

  /// <summary>Why <c>unlock</c> needs a session.</summary>
  public const string NoSessionToEndReason =
    "There's no session to end: pass --session or set the VIZARCHITECT_SESSION environment variable.";

  /// <summary>Describes <c>man</c>.</summary>
  public const string ManCommand =
    "Print the man page as roff text, or, with --json, inside the usual answer; with --install, copy it into your own man folder so `man vizarchitect` opens it. Needs no system folder.";

  /// <summary>Describes <c>man</c>'s <c>--json</c> option.</summary>
  public const string ManJsonOption = "Print the page inside the usual JSON answer instead of as it is.";

  /// <summary>Describes <c>man</c>'s <c>--install</c> option.</summary>
  public const string ManInstallOption =
    "Copy the page into $XDG_DATA_HOME/man/man1 (default ~/.local/share/man/man1), for you only; needs no admin rights.";

  /// <summary>The shape of <c>man</c>'s result.</summary>
  public const string ManResult = "The page's roff text; with --json, { page }; with --install, { installedTo, manPath }.";

  // What each result field means, for describe.

  /// <summary>When a command gives this failure, and what to do next.</summary>
  public const string UsageFailureWhen =
    "The command line is wrong: an unknown command or option, a missing argument, or text such as a scope or ID that can't be read. Fix the command line. Exit code 2.";

  /// <summary>When a command gives this failure, and what to do next.</summary>
  public const string FolderFailureWhen =
    "The file isn't a system file (.vas), isn't there, or has another .vas file beside it; without --system, the current folder has no .vas file or several; or the folder can't be read. Check --system.";

  /// <summary>When a command gives this failure, and what to do next.</summary>
  public const string DiskFailureWhen =
    "A file couldn't be read or written. Check the path and its permissions, then try again.";

  /// <summary>When a command gives this failure, and what to do next.</summary>
  public const string RuleFailureWhen =
    "The change breaks one of the product's rules, such as an ID already in use or a link its pattern doesn't allow. Nothing was saved; the message says which rule.";

  /// <summary>When a command gives this failure, and what to do next.</summary>
  public const string NoSuchItemFailureWhen =
    "There's no item with the ID given. Nothing was changed; the message names the ID. Check it with the matching list command.";

  /// <summary>When a command gives this failure, and what to do next.</summary>
  public const string LockedFailureWhen =
    "Another app holds the system's edit lock; error.lock says which and since when. Nothing was saved. Wait for it to let go and try again, or pass your own session's token.";

  /// <summary>When a command gives this failure, and what to do next.</summary>
  public const string CreateRuleFailureWhen =
    "The folder already holds a system or isn't empty, or the ID or name breaks a rule. Nothing was saved; pick an empty or new folder, or fix the ID or name.";

  /// <summary>What this result field means.</summary>
  public const string IdField =
    "Its ID.";

  /// <summary>What this result field means.</summary>
  public const string NameField =
    "Its name.";

  /// <summary>What this result field means.</summary>
  public const string DescriptionField =
    "Its description, if any.";

  /// <summary>What this result field means.</summary>
  public const string ComponentIdField =
    "The ID of the component holding it.";

  /// <summary>What this result field means.</summary>
  public const string BuildUnitIdField =
    "Its ID, unique within its component.";

  /// <summary>What this result field means.</summary>
  public const string CodePathField =
    "Where its code is, relative to the code location, if set.";

  /// <summary>What this result field means.</summary>
  public const string LanguageAdapterField =
    "The ID of the language adapter that reads its code, if set.";

  /// <summary>What this result field means.</summary>
  public const string LastGeneratedAtField =
    "When its code was last read, if ever.";

  /// <summary>What this result field means.</summary>
  public const string CodeProblemField =
    "Why its code couldn't be read the last time, if it couldn't.";

  /// <summary>What this result field means.</summary>
  public const string LinkSourceField =
    "The item it starts at, written as link add takes it.";

  /// <summary>What this result field means.</summary>
  public const string LinkSourcePointField =
    "The ID of the source integration point.";

  /// <summary>What this result field means.</summary>
  public const string LinkTargetField =
    "The item it ends at, written as link add takes it.";

  /// <summary>What this result field means.</summary>
  public const string LinkTargetPointField =
    "The ID of the target integration point.";

  /// <summary>What this result field means.</summary>
  public const string LinkPatternField =
    "The name of the integration pattern it follows.";

  /// <summary>What this result field means.</summary>
  public const string LinkPatternIdField =
    "The ID of that pattern, as link add --pattern takes it.";

  /// <summary>What this result field means.</summary>
  public const string LinkIsFromCodeField =
    "Whether it was found in code, rather than made by hand; only links made by hand can be removed.";

  /// <summary>What this result field means.</summary>
  public const string CommandsField =
    "Every command, in the order the tree holds them.";

  /// <summary>What this result field means.</summary>
  public const string CommandPathField =
    "What to type, such as component add.";

  /// <summary>What this result field means.</summary>
  public const string CommandDescriptionField =
    "What it does.";

  /// <summary>What this result field means.</summary>
  public const string CommandArgumentsField =
    "Its arguments, in order, each { name, isRequired, description }.";

  /// <summary>What this result field means.</summary>
  public const string CommandOptionsField =
    "Its options, including the ones every command takes, each { name, isRequired, description }.";

  /// <summary>What this result field means.</summary>
  public const string CommandResultField =
    "The shape of the result it prints; ? marks a field that's left out when it has no value.";

  /// <summary>What this result field means.</summary>
  public const string CommandResultFieldsField =
    "Each field of its result and what it means, each { name, meaning }; a field inside a list or object is named by its path, such as components.id.";

  /// <summary>What this result field means.</summary>
  public const string CommandFailuresField =
    "Each kind of failure it can give, and when, each { kind, when }.";

  /// <summary>What this result field means.</summary>
  public const string DocsField =
    "Where the reference docs are.";

  /// <summary>What this result field means.</summary>
  public const string DocsManPageField =
    "How to open the man page once vizarchitect man --install has run.";

  /// <summary>What this result field means.</summary>
  public const string DocsFolderField =
    "The full path of the docs folder beside the app: start with its README.md.";

  /// <summary>What this result field means.</summary>
  public const string PlanFieldsField =
    "The fields any answer can carry when a command runs under a plan, each { name, meaning }.";

  /// <summary>What the <c>planId</c> answer field means.</summary>
  public const string PlanIdAnswerField =
    "At the root of every answer given under a plan: the plan's ID, whether --plan or VIZARCHITECT_PLAN named it by ID or by its .vap file.";

  /// <summary>
  /// The failure when a plan file given without <c>--system</c> names a system file that isn't
  /// there; {0} is that system file.
  /// </summary>
  public const string PlanSystemFileMissingFormat =
    "The plan file belongs to the system file {0}, which isn't there. Pass --system to say which system to use.";

  /// <summary>What the <c>planFile</c> answer field means.</summary>
  public const string PlanFileAnswerField =
    "At the root of every answer given under a plan: the full path of the plan's file, which may be outside the system folder.";

  /// <summary>What the <c>planStatus</c> answer field means.</summary>
  public const string PlanStatusAnswerField =
    "On each item read under a plan: how the plan changes it, a list of new, removed, modified, renamed, moved or unchanged.";

  /// <summary>What the <c>planProblem</c> answer field means.</summary>
  public const string PlanProblemAnswerField =
    "On an item whose change in the plan no longer lines up with the actual state: why. Left out otherwise.";

  /// <summary>What this result field means.</summary>
  public const string LastRefreshedAtField =
    "When Refresh All last ran, if ever.";

  /// <summary>What this result field means.</summary>
  public const string SystemCodeLocationField =
    "Where its code is on this machine (the code location in use), if set.";

  /// <summary>What this result field means.</summary>
  public const string CodeArtifactsField =
    "Where its code artifacts (read code, flows, external packages and package groups) are saved: machine (on this machine only, out of the system folder) or systemFiles (in the system folder, shared through Git).";

  /// <summary>What this result field means.</summary>
  public const string CodeArtifactsFolderField =
    "The folder on this machine its code artifacts are saved in. Left out for systemFiles.";

  /// <summary>Means a plan's <c>title</c> field.</summary>
  public const string PlanTitleField = "The plan's title.";

  /// <summary>Means a plan's <c>links</c> field.</summary>
  public const string PlanLinksField = "Links to related work.";

  /// <summary>Means a plan's <c>createdAt</c> field.</summary>
  public const string PlanCreatedAtField = "When the plan was started.";

  /// <summary>Means a plan's <c>updatedAt</c> field.</summary>
  public const string PlanUpdatedAtField = "When the plan was last changed.";

  /// <summary>Describes <c>kinds</c>.</summary>
  public const string PlanningKindsField = "The kinds of code item a plan can add to the build unit or package.";

  /// <summary>Describes <c>kinds.kind</c>.</summary>
  public const string PlanningKindField = "The language-neutral kind: namespace, folder, file, type or member.";

  /// <summary>Describes <c>kinds.labels</c>.</summary>
  public const string PlanningLabelsField = "The labels --kind takes for it, such as «class».";

  /// <summary>Describes <c>kinds.details</c>.</summary>
  public const string PlanningDetailsField = "The details --detail takes for it.";

  /// <summary>Describes <c>kinds.details.name</c>.</summary>
  public const string PlanningDetailNameField = "The name to give with --detail name=value.";

  /// <summary>Describes <c>kinds.details.label</c>.</summary>
  public const string PlanningDetailLabelField = "What the detail is.";

  /// <summary>Describes <c>kinds.details.isList</c>.</summary>
  public const string PlanningDetailIsListField = "Whether it's a list: repeat --detail once per value.";

  /// <summary>Describes <c>box</c>.</summary>
  public const string BoxField = "The code item's box, on the level that shows it; null if no level shows it.";

  /// <summary>What this result field means.</summary>
  public const string ComponentsField =
    "Every component, in the system's order.";

  /// <summary>What this result field means.</summary>
  public const string ComponentField =
    "The component as it is now.";

  /// <summary>What this result field means.</summary>
  public const string ExternalSystemsField =
    "Every external system, in the system's order.";

  /// <summary>What this result field means.</summary>
  public const string ExternalSystemField =
    "The external system as it is now.";

  /// <summary>What this result field means.</summary>
  public const string BuildUnitsField =
    "The build units, in the system's order.";

  /// <summary>What this result field means.</summary>
  public const string BuildUnitField =
    "The build unit as it is now.";

  /// <summary>What this result field means.</summary>
  public const string LinksField =
    "The saved links.";

  /// <summary>What this result field means.</summary>
  public const string LinkField =
    "The link as it was saved.";

  /// <summary>What this result field means.</summary>
  public const string TargetsField =
    "Every item the link could end at, and whether it can.";

  /// <summary>What this result field means.</summary>
  public const string TargetItemField =
    "The item, written as link add takes it.";

  /// <summary>What this result field means.</summary>
  public const string TargetPairsField =
    "The target points and patterns the link could use; none when it's refused.";

  /// <summary>What this result field means.</summary>
  public const string TargetPairPointField =
    "The target integration point's ID.";

  /// <summary>What this result field means.</summary>
  public const string TargetPairPatternField =
    "The integration pattern's ID.";

  /// <summary>What this result field means.</summary>
  public const string TargetRefusedReasonField =
    "Why the item can't be the target, if it can't.";

  /// <summary>What this result field means.</summary>
  public const string MapScopeField =
    "The scope shown.";

  /// <summary>What this result field means.</summary>
  public const string MapPathField =
    "The steps down to it, from the system.";

  /// <summary>What this result field means.</summary>
  public const string MapPathNameField =
    "The step's name.";

  /// <summary>What this result field means.</summary>
  public const string MapPathScopeField =
    "The scope it opens, written as map show --scope takes it.";

  /// <summary>What this result field means.</summary>
  public const string BoxesField =
    "The boxes on the level.";

  /// <summary>What this result field means.</summary>
  public const string BoxKeyField =
    "The box, written as map show --open and --scope take it.";

  /// <summary>What this result field means.</summary>
  public const string BoxRegionField = "For a region, how it's drawn; its children are what's placed in it. A size or spot left out is automatic.";

  /// <summary>What this result field means.</summary>
  public const string BoxKindField =
    "What kind of item it is, such as «component», «namespace» or «class».";

  /// <summary>What this result field means.</summary>
  public const string BoxOwnershipField =
    "Whose it is: viewed, otherOwned or external.";

  /// <summary>What this result field means.</summary>
  public const string BoxCanOpenField =
    "Whether it has contents to open.";

  /// <summary>What this result field means.</summary>
  public const string BoxIsOpenField =
    "Whether it's shown open, with its contents inside it.";

  /// <summary>What this result field means.</summary>
  public const string BoxChildrenField =
    "The boxes inside it, when it's open, in the same shape.";

  /// <summary>What this result field means.</summary>
  public const string BoxCodeField =
    "Where its code is, to open it in an editor: on a build unit whose code path is a file, a code file, a type or a member. Left out on boxes with no code to open.";

  /// <summary>What this result field means.</summary>
  public const string BoxCodeFileField =
    "The full path of its file on this machine. Left out when there's a problem.";

  /// <summary>What this result field means.</summary>
  public const string BoxCodePathField =
    "Its file as a path inside the system's code location, the same on every machine.";

  /// <summary>What this result field means.</summary>
  public const string BoxCodeLineField =
    "The line of its name in that file, starting at 1. Only on types and members.";

  /// <summary>What this result field means.</summary>
  public const string BoxCodeProblemField =
    "Why its code can't be opened: no code location set on this machine, the file isn't there, or its build unit needs refreshing first.";

  /// <summary>What this result field means.</summary>
  public const string LinesField =
    "The lines between the boxes.";

  /// <summary>What this result field means.</summary>
  public const string LineFromField =
    "The box it starts at.";

  /// <summary>What this result field means.</summary>
  public const string LineToField =
    "The box it ends at.";

  /// <summary>What this result field means.</summary>
  public const string LinePatternField =
    "The name of the pattern it follows, if any.";

  /// <summary>What this result field means.</summary>
  public const string LineCountField =
    "How many links it stands for.";

  /// <summary>What this result field means.</summary>
  public const string LineIsRollUpField =
    "Whether it rolls up links with an end inside a closed box.";

  /// <summary>What this result field means.</summary>
  public const string LineBreakdownField =
    "What its links follow, for a rolled-up line.";

  /// <summary>What this result field means.</summary>
  public const string BreakdownPatternField =
    "The pattern's name.";

  /// <summary>What this result field means.</summary>
  public const string BreakdownCountField =
    "How many links follow it.";

  /// <summary>What this result field means.</summary>
  public const string BreakdownBelowField =
    "The patterns they rolled up from, in the same shape.";

  /// <summary>What this result field means.</summary>
  public const string LineMismatchField =
    "Why its far end wasn't found, if it wasn't: the other build unit, its name, and when its code was last read.";

  /// <summary>What this result field means.</summary>
  public const string LineIsMissingReferenceField =
    "Whether code uses a build unit that no saved link references.";

  /// <summary>What this result field means.</summary>
  public const string FoundItemsField =
    "The items found, best match first.";

  /// <summary>What this result field means.</summary>
  public const string FoundKindField =
    "What kind of item it is.";

  /// <summary>What this result field means.</summary>
  public const string FoundContextField =
    "The names holding it, from its component down.";

  /// <summary>What this result field means.</summary>
  public const string FoundPlaceField =
    "Where it is from the scope looked at: currentLevel, insideCurrentLevel or elsewhereInSystem.";

  /// <summary>What this result field means.</summary>
  public const string FoundLevelField =
    "The map level it's a box on, if it's on one.";

  /// <summary>What this result field means.</summary>
  public const string PatternsField =
    "The built-in integration patterns, in catalog order.";

  /// <summary>What this result field means.</summary>
  public const string PatternIdField =
    "Its ID, as link add --pattern takes it.";

  /// <summary>What this result field means.</summary>
  public const string PointsField =
    "The source points on each kind of item that has any.";

  /// <summary>What this result field means.</summary>
  public const string PointsItemKindField =
    "The kind of item, such as buildUnit.";

  /// <summary>What this result field means.</summary>
  public const string SourcePointsField =
    "Its source points, in the order they're shown.";

  /// <summary>What this result field means.</summary>
  public const string SourcePointIdField =
    "Its ID, as link add and link targets take it.";

  /// <summary>What this result field means.</summary>
  public const string CodeLocationInUseField =
    "The code location in use, as a full path, if there's one.";

  /// <summary>What this result field means.</summary>
  public const string CodeLocationMachineField =
    "The code location kept on this machine only, if set.";

  /// <summary>What this result field means.</summary>
  public const string CodeLocationSharedField =
    "The code location shared with the system, relative to its folder, if set.";

  /// <summary>What this result field means.</summary>
  public const string CodeLocationPickedField =
    "Which one this machine picked: machine or shared, if either.";

  /// <summary>What this result field means.</summary>
  public const string SessionField =
    "The session's token: pass it with --session, or set it in VIZARCHITECT_SESSION.";

  /// <summary>What this result field means.</summary>
  public const string SessionSinceField =
    "When the session took the edit lock.";

  /// <summary>What this result field means.</summary>
  public const string ManPageField =
    "With --json: the man page's roff text.";

  /// <summary>What this result field means.</summary>
  public const string ManInstalledToField =
    "With --install: the installed page's full path.";

  /// <summary>What this result field means.</summary>
  public const string ManPathField =
    "With --install: the man folder it's in; add it to MANPATH if man vizarchitect doesn't find the page.";

  /// <summary>How <c>describe</c> says to open the man page.</summary>
  public const string ManPageCommandLine = "man vizarchitect";

  /// <summary>Describes the <c>flow</c> command group.</summary>
  public const string FlowGroup = "A member's method flow: the steps it takes and the members it uses.";

  /// <summary>Describes <c>flow show</c>.</summary>
  public const string FlowShowCommand =
    "Show a member's method flow as a tree: its own decisions, loops, try blocks, exits and the members it uses, one level at a time. Each used member starts closed (isCollapsed): run flow show on its uses to see its own flow.";

  /// <summary>The shape of <c>flow show</c>'s result.</summary>
  public const string FlowShowResult =
    "{ member, path: [{ name, scope }], root: { path, copyKey, kind, name, text?, uses?, classBox?, branches: [{ label?, nodes: [...] }], loopsBackTo?, isCollapsed, code?, step?, hasLeftOutNeighbors? }, classBoxes: [{ id, label, type }] }";

  /// <summary>Describes a flow command's member argument.</summary>
  public const string FlowMemberArgument = "The member whose flow it is, written node:<build unit>#<code key>.";

  /// <summary>Says a flow step kind given isn't one; {0} is what was typed, {1} the kinds.</summary>
  public const string NoFlowStepKindFormat = "\"{0}\" isn't a kind of flow step. Use one of: {1}.";

  /// <summary>What this result field means.</summary>
  public const string FlowMemberField =
    "The member the flow starts at, written as code boxes are.";

  /// <summary>What this result field means.</summary>
  public const string FlowRootField =
    "The node for the member, with the flow below it. Every node below has the same shape.";

  /// <summary>What this result field means.</summary>
  public const string FlowNodePathField =
    "Where the node is in the flow shown, such as 0.0.1.";

  /// <summary>What this result field means.</summary>
  public const string FlowNodeCopyKeyField =
    "The same for every node that stands for the same thing, such as each use of one member.";

  /// <summary>What this result field means.</summary>
  public const string FlowNodeKindField =
    "What kind of node it is: method, member-use, decision, loop, try-block, exit, inner-function or arrow-back.";

  /// <summary>What this result field means.</summary>
  public const string FlowNodeTextField =
    "A decision's or loop's condition, or an exit's keyword. Left out otherwise.";

  /// <summary>What this result field means.</summary>
  public const string FlowNodeUsesField =
    "The member or type a member use uses, written as code boxes are. Left out on other kinds.";

  /// <summary>What this result field means.</summary>
  public const string FlowNodeClassBoxField =
    "The ID of the class box the node sits in. Left out when it's in none.";

  /// <summary>What this result field means.</summary>
  public const string FlowNodeBranchesField =
    "The branches below the node: a decision has one per condition, ending with else.";

  /// <summary>What this result field means.</summary>
  public const string FlowBranchLabelField =
    "What leads into the branch, such as a condition or else. Left out with none.";

  /// <summary>What this result field means.</summary>
  public const string FlowBranchNodesField =
    "The nodes in the branch, in order.";

  /// <summary>What this result field means.</summary>
  public const string FlowNodeLoopsBackToField =
    "On an arrow back, the path of the node further up it points to.";

  /// <summary>What this result field means.</summary>
  public const string FlowNodeIsCollapsedField =
    "Whether the node's branches are hidden: a used member's own flow isn't shown here; run flow show on its uses to walk into it.";

  /// <summary>What this result field means.</summary>
  public const string FlowNodeStepField =
    "The step's key in its member's flow, as flow edit, move, remove and revert take it. Left out on nodes that aren't steps.";

  /// <summary>What this result field means.</summary>
  public const string FlowClassBoxesField =
    "The boxes for the types whose members the flow uses.";

  /// <summary>What this result field means.</summary>
  public const string FlowClassBoxIdField =
    "The box's ID, as the nodes' classBox names it.";

  /// <summary>What this result field means.</summary>
  public const string FlowClassBoxLabelField =
    "The type's name with where it lives.";

  /// <summary>What this result field means.</summary>
  public const string FlowClassBoxTypeField =
    "The type, written as code boxes are.";

  /// <summary>Describes <c>flow add</c>.</summary>
  public const string FlowAddCommand =
    "Add a step to a member's flow under the plan: a member use, decision, loop, try block, exit or inner function. A member use the member didn't use before adds a calls link too.";

  /// <summary>Describes <c>flow edit</c>.</summary>
  public const string FlowEditCommand =
    "Change a step under the plan: what it uses, its condition or keyword, or its name. Options left out keep what it has; its kind stays.";

  /// <summary>Describes <c>flow move</c>.</summary>
  public const string FlowMoveCommand =
    "Move a step, with the steps inside it, to another place in the same member's flow under the plan.";

  /// <summary>Describes <c>flow remove</c>.</summary>
  public const string FlowRemoveCommand =
    "Remove a step, with the steps inside it, under the plan.";

  /// <summary>Describes <c>flow revert</c>.</summary>
  public const string FlowRevertCommand =
    "Revert the plan's change to a step, and to the steps inside it.";

  /// <summary>Describes a flow command's step argument.</summary>
  public const string FlowStepArgument = "The step's key in the member's flow, as flow show prints it in step.";

  /// <summary>Describes <c>flow add --kind</c>.</summary>
  public const string FlowKindOption = "The kind of step: member-use, decision, loop, try-block, exit or inner-function.";

  /// <summary>Describes <c>flow add --uses</c>.</summary>
  public const string FlowUsesOption = "For a member use, the member or type it uses, written node:<build unit>#<code key>.";

  /// <summary>Describes <c>flow add --step-text</c>.</summary>
  public const string FlowStepTextOption = "A decision's or loop's condition, or an exit's keyword such as return or throw. Blank clears it.";

  /// <summary>Describes <c>flow add --name</c>.</summary>
  public const string FlowStepNameOption = "For an inner function, its name.";

  /// <summary>Describes <c>flow add --parent</c>.</summary>
  public const string FlowParentOption = "The step whose branch it goes in; left out, it goes in the member's own steps.";

  /// <summary>Describes <c>flow add --branch</c>.</summary>
  public const string FlowBranchOption = "Which of the parent's branches it goes in, from 0. Defaults to 0.";

  /// <summary>Describes <c>flow add --after</c>.</summary>
  public const string FlowAfterOption = "The step it goes right after; left out, it goes first in the branch.";

  /// <summary>Says a member's flow has no such step; {0} is the step's key.</summary>
  public const string NoFlowStepFormat = "There's no step \"{0}\" in this flow.";

  /// <summary>Describes the <c>comment</c> command group.</summary>
  public const string CommentGroup =
    "Comments on a plan: threads on boxes and lines, or inside a box or the world view, with replies. Needs --plan. Written straight to the plan file: no edit lock, no session, no save.";

  /// <summary>Describes <c>comment add</c>.</summary>
  public const string CommentAddCommand =
    "Start a thread with a comment on one or more boxes and lines, or, with --inside, inside one box or (with none) the world view.";

  /// <summary>Describes <c>comment reply</c>.</summary>
  public const string CommentReplyCommand = "Add a reply at the end of a thread.";

  /// <summary>Describes <c>comment edit</c>.</summary>
  public const string CommentEditCommand = "Change the text of one of your own notes (written from the command line) and mark it edited.";

  /// <summary>Describes <c>comment remove</c>.</summary>
  public const string CommentRemoveCommand = "Delete one of your own notes (written from the command line). Deleting a thread's comment deletes the whole thread, replies and all.";

  /// <summary>Describes a <c>comment</c> command's note argument.</summary>
  public const string NoteArgument = "The note's ID, as comment show gives it.";

  /// <summary>Describes <c>comment add</c>'s targets.</summary>
  public const string CommentTargetsArgument =
    "Each box or line the comment is on: a box as system, external-system:<id>, component:<id>, build-unit:<component>/<id>, package:<name>@<version>, package-group:<id>, region:<id>, node:<owner>#<key> or \"<member> step <key>\"; a line as line:<pattern id>:<from box>-><to box>.";

  /// <summary>Describes <c>comment --message</c>.</summary>
  public const string CommentMessageOption = "The note's text, in Markdown. Required, and can't be blank.";

  /// <summary>Describes <c>comment add --inside</c>.</summary>
  public const string CommentInsideOption = "Comment inside the one box given, or inside the world view with no box given.";

  /// <summary>Says <c>comment add</c> was given no target and no <c>--inside</c>.</summary>
  public const string CommentNeedsATargetReason = "Name at least one box or line, or give --inside to comment inside the world view.";

  /// <summary>Says <c>comment add --inside</c> was given more than one target.</summary>
  public const string CommentInsideOneBoxReason = "--inside takes one box at most: the box to comment inside.";

  /// <summary>Explains a rule failure of a <c>comment</c> command.</summary>
  public const string NotesRuleFailureWhen =
    "No plan is open (give --plan), the message is blank, or a thread, note, box or line named isn't in the plan, or the note isn't yours. Nothing was written; the message says which.";

  /// <summary>Describes <c>comment show</c>.</summary>
  public const string CommentShowCommand = "Show one thread of the plan: where it is, and every note, comment first.";

  /// <summary>Describes a <c>comment</c> command's thread argument.</summary>
  public const string ThreadArgument = "The thread's ID, as comment list shows it (t-…).";

  /// <summary>The shape of <c>comment show</c>'s result.</summary>
  public const string CommentShowResult = "{ thread: { id, on: [target], inside?, insideWorld?, notes: [ { id, author: { name, isAgent }, writtenAt, editedAt?, text } ] } }";

  /// <summary>Describes a thread's <c>id</c> field.</summary>
  public const string ThreadIdField = "The thread's ID, which comment show, reply, edit and remove take.";

  /// <summary>Describes a thread's <c>on</c> field.</summary>
  public const string ThreadOnField = "Each box and line the comment is on that's in the plan now, written as comment add takes them; empty for an inside comment.";

  /// <summary>Describes a thread's <c>inside</c> field.</summary>
  public const string ThreadInsideField = "For a comment inside a box, the box; left out otherwise.";

  /// <summary>Describes a thread's <c>insideWorld</c> field.</summary>
  public const string ThreadInsideWorldField = "True for a comment inside the world view; left out otherwise.";

  /// <summary>Describes a thread's <c>notes</c> field.</summary>
  public const string ThreadNotesField = "Every note, comment first: id, author { name, isAgent }, writtenAt, editedAt (left out when never edited) and the Markdown text.";

  /// <summary>Describes <c>comment list</c>.</summary>
  public const string CommentListCommand =
    "List the plan's threads, oldest first: where each is, who commented, how many replies and who wrote the last. Threads whose boxes and lines are all gone from the plan are left out. No note text: read a thread with comment show.";

  /// <summary>Describes <c>comment list --on</c>.</summary>
  public const string CommentOnOption = "Only threads on this box or line, written as comment add takes it.";

  /// <summary>Describes <c>comment list --waiting</c>.</summary>
  public const string CommentWaitingOption = "Only threads waiting for an agent: whose last note wasn't written by an agent.";

  /// <summary>The shape of <c>comment list</c>'s result.</summary>
  public const string CommentListResult = "{ threads: [ { id, on: [target], inside?, insideWorld?, author: { name, isAgent }, replyCount, lastReplyBy? } ] }";

  /// <summary>Describes a listed thread's <c>author</c> field.</summary>
  public const string ThreadAuthorField = "Who wrote the comment: name (a git email or login name) and isAgent (written through the command line).";

  /// <summary>Describes a listed thread's <c>replyCount</c> field.</summary>
  public const string ThreadReplyCountField = "How many replies the thread has.";

  /// <summary>Describes a listed thread's <c>lastReplyBy</c> field.</summary>
  public const string ThreadLastReplyByField = "Who wrote the last reply; left out with none.";

  /// <summary>A progress log line for a stage with no member total: {0} how many of the run's build units are done, {1} the run's total, {2} the name of the build unit being read, {3} the stage.</summary>
  public const string ProgressStageLineFormat = "[{0}/{1}] {2} · {3}";

  /// <summary>A progress log line for a stage that goes member by member, as it starts: as <see cref="ProgressStageLineFormat"/>, then {4} the stage's member total.</summary>
  public const string ProgressStageTotalLineFormat = "[{0}/{1}] {2} · {3} ({4})";

  /// <summary>A progress log line for a member reached: as <see cref="ProgressStageLineFormat"/>, then {4} its number, {5} the stage's total, {6} its name.</summary>
  public const string ProgressMemberLineFormat = "[{0}/{1}] {2} · {3} · {4}/{5} {6}";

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
}
