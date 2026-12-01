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
    "VizArchitect's command-line app: look at and change a system folder. Every answer is JSON unless --text is given.";

  /// <summary>Describes the <c>--folder</c> option.</summary>
  public const string FolderOption = "The system folder to work on. Defaults to the current folder.";

  /// <summary>Describes the <c>--text</c> option.</summary>
  public const string TextOption = "Print readable text instead of JSON.";

  /// <summary>Describes <c>describe</c>.</summary>
  public const string DescribeCommand =
    "List every command, with its arguments, its options and the result it prints. Needs no system folder.";

  /// <summary>The shape of <c>describe</c>'s result.</summary>
  public const string DescribeResult =
    "{ commands: [{ path, description, arguments: [{ name, isRequired, description }], options: [...], result }] }";

  /// <summary>Describes the <c>system</c> command group.</summary>
  public const string SystemGroup = "The system's own details.";

  /// <summary>Describes <c>system show</c>.</summary>
  public const string SystemShowCommand = "Show the system's details.";

  /// <summary>Describes <c>system create</c>.</summary>
  public const string SystemCreateCommand =
    "Create a system and save it straight into a folder that's empty or doesn't exist yet.";

  /// <summary>The shape of a system's details.</summary>
  public const string SystemResult = "{ id, name, description?, codeGrouping, lastRefreshedAt?, codeLocation? }";

  /// <summary>Describes the folder argument of <c>system create</c>.</summary>
  public const string NewSystemFolderArgument = "The folder to save the new system in: empty, or not there yet.";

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
    "{ scope, path: [{ name, scope }], boxes: [{ key, kind, name, ownership, canOpen, isOpen, children: [...] }], lines: [{ from, to, pattern?, count, isRollUp, breakdown: [{ pattern, count, below: [...] }], mismatch?, isMissingReference }] }";

  /// <summary>Describes <c>map show --scope</c>.</summary>
  public const string MapScopeOption = "The level to show: " + ScopeForms;

  /// <summary>Describes <c>map show --open</c>.</summary>
  public const string OpenOption = "Boxes to show open, as expanding them on the map does. Give it once per box.";

  /// <summary>Describes <c>map show --packages</c>.</summary>
  public const string PackagesOption = "Show external packages.";

  /// <summary>Describes <c>map show --platform-libraries</c>.</summary>
  public const string PlatformLibrariesOption = "Show platform libraries among the packages.";

  /// <summary>Describes <c>map show --no-other-build-units</c>.</summary>
  public const string NoOtherBuildUnitsOption = "Below a build unit, leave out other build units and their links.";

  /// <summary>Describes <c>find</c>.</summary>
  public const string FindCommand =
    "Find components, build units and code by part of their name, best match first, as View > Find does.";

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
    "system, component:<id>, build-unit:<component>/<id>, package:<name>@<version> or node:<build-unit or package>#<code key>.";

  /// <summary>How a link end is written.</summary>
  public const string LinkEndForms = "system, external-system:<id> or build-unit:<component>/<id>.";

  /// <summary>Describes <c>system edit</c>.</summary>
  public const string SystemEditCommand = "Change the system's ID, name or description, and save. Options left out keep what's there.";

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

  /// <summary>The shape of <c>build-unit add</c> and <c>edit</c>'s result.</summary>
  public const string BuildUnitResult =
    "{ buildUnit: { componentId, id, name, description?, codePath?, languageAdapter?, lastGeneratedAt?, codeProblem? } }";

  /// <summary>Describes a build unit's component argument.</summary>
  public const string ComponentArgument = "The ID of the component holding the build unit.";

  /// <summary>Describes <c>--code-path</c>.</summary>
  public const string CodePathOption =
    "Where the build unit's code is: a full path inside the code location, or one relative to it. Empty for none.";

  /// <summary>Describes <c>--adapter</c>.</summary>
  public const string AdapterOption = "The ID of the language adapter that reads its code, such as csharp. Empty for none.";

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
    "Link two build units in one component, or two systems, through a pattern that pairs the points, and save.";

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
  public const string CodeGroup = "Reading build units' code.";

  /// <summary>Describes <c>code generate</c>.</summary>
  public const string CodeGenerateCommand =
    "Generate (or refresh) build units' code, and every build unit it uses that was never generated, and save.";

  /// <summary>Describes <c>code generate</c>'s argument.</summary>
  public const string BuildUnitsArgument = "The build units to generate, each written build-unit:<component>/<id>.";

  /// <summary>Describes <c>code refresh-all</c>.</summary>
  public const string CodeRefreshAllCommand =
    "Generate (or refresh) every build unit with a language adapter and a code path, and save.";

  /// <summary>Describes <c>code grouping</c>.</summary>
  public const string CodeGroupingCommand = "Set how code is grouped on the map, and save.";

  /// <summary>Describes <c>code grouping</c>'s argument.</summary>
  public const string GroupingArgument = "namespace or folder.";

  /// <summary>The shape of <c>code grouping</c>'s result.</summary>
  public const string CodeGroupingResult = "{ codeGrouping }";

  /// <summary>Describes <c>code-location set</c>.</summary>
  public const string CodeLocationSetCommand =
    "Set the code location: kept on this machine only (--machine, written right away, no lock), or shared with the system (--shared, saved).";

  /// <summary>Describes <c>code-location set</c>'s argument.</summary>
  public const string CodeLocationPathArgument = "The code location's folder.";

  /// <summary>Describes <c>--machine</c>.</summary>
  public const string MachineOption = "Keep it on this machine only.";

  /// <summary>Describes <c>--shared</c>.</summary>
  public const string SharedOption = "Share it with the system, relative to its folder.";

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
}
