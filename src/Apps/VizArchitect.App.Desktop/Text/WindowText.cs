namespace VizArchitect.App.Desktop.Text;

/// <summary>
/// Text shown in the main window: its title and menus.
/// </summary>
public static class WindowText
{
  /// <summary>The app's name, shown in the title bar.</summary>
  public const string AppName = "VizArchitect";

  /// <summary>Put before the system's name in the title while there's unsaved work.</summary>
  public const string UnsavedMark = "* ";

  /// <summary>Goes between the system's name and the app's name in the title.</summary>
  public const string TitleSeparator = " — ";

  /// <summary>Shown over the window while a system opens; <c>{0}</c> is the system's name.</summary>
  public const string OpeningSystemFormat = "Opening {0}…";

  /// <summary>Starts the message shown when a save fails.</summary>
  public const string SaveFailedPrefix = "The system couldn't be saved. ";

  /// <summary>The File menu.</summary>
  public const string File = "_File";

  /// <summary>File → New system.</summary>
  public const string NewSystem = "_New system";

  /// <summary>File → Open…: opens a system file or a plan file.</summary>
  public const string Open = "_Open…";

  /// <summary>File → Save.</summary>
  public const string Save = "_Save";

  /// <summary>File → Save As…, shown while a plan is open.</summary>
  public const string SavePlanAs = "Save _As…";

  /// <summary>File → Exit.</summary>
  public const string Exit = "E_xit";

  /// <summary>The Edit menu.</summary>
  public const string Edit = "_Edit";

  /// <summary>Edit → Edit System Code Location: sets where the open system's code is.</summary>
  public const string EditSystemCodeLocation = "Edit System _Code Location";

  /// <summary>The Plan menu.</summary>
  public const string Plan = "_Plan";

  /// <summary>View → Add New Window: opens the place shown in a new window.</summary>
  public const string AddNewWindow = "Add New _Window";

  /// <summary>A tab's menu: Close Tab closes that tab.</summary>
  public const string CloseTab = "Close Tab";

  /// <summary>A tab's menu: Close Other Tabs closes every tab but that one.</summary>
  public const string CloseOtherTabs = "Close Other Tabs";

  /// <summary>Plan → New Plan…: starts a plan and opens it.</summary>
  public const string NewPlan = "_New Plan…";

  /// <summary>Plan → Open Plan…: picks a plan and shows the system as planned.</summary>
  public const string OpenPlan = "_Open Plan…";

  /// <summary>Plan → Close Plan: shows the actual state again.</summary>
  public const string ClosePlan = "_Close Plan";

  /// <summary>Plan → Edit Plan…: changes the open plan's details.</summary>
  public const string EditPlan = "_Edit Plan…";

  /// <summary>Plan → Delete Plan…: deletes the open plan, after asking.</summary>
  public const string DeletePlan = "_Delete Plan…";

  /// <summary>The View menu.</summary>
  public const string View = "_View";

  /// <summary>View → Fit to View: zooms and pans so every box on the level shown is in view.</summary>
  public const string FitToView = "_Fit to View";

  /// <summary>View → Reset Layout: lays every box on the level shown out again, then fits them in view.</summary>
  public const string ResetLayout = "_Reset Layout";

  /// <summary>Edit → Edit System…: edits the system's ID, name and description.</summary>
  public const string EditSystem = "Edit _System…";

  /// <summary>Edit menu: generates or refreshes every build unit that has a language adapter and a code path.</summary>
  public const string RefreshAllCode = "_Refresh All Code";

  /// <summary>Edit → Code Editor…, which picks the editor Open in Editor uses on this machine.</summary>
  public const string CodeEditor = "Code E_ditor…";

  /// <summary>Edit menu: lists the code artifacts folders this machine keeps, and deletes the ones picked.</summary>
  public const string CodeArtifacts = "Code _Artifacts on This Machine…";

  /// <summary>View menu: shows the packages the code uses (platform libraries included) on code levels.</summary>
  public const string ShowExternalPackages = "Show _External Packages";

  /// <summary>
  /// View menu: shows other build units, and the links to and from them, on a build unit's code
  /// levels.
  /// </summary>
  public const string ShowOtherBuildUnits = "Show _Other Build Units";

  /// <summary>View menu: shows regions on every level, with the nodes placed in them.</summary>
  public const string ArchitecturalShapeView = "_Architectural Shape View";

  /// <summary>View menu: a submenu of ways to look at only what the open plan changes. Shown only while a plan is open.</summary>
  public const string Diffs = "_Diffs";

  /// <summary>
  /// View → Diffs: hides, on every level, the boxes the open plan doesn't change, join by a line to a
  /// change, or hold one.
  /// </summary>
  public const string ShowOnlyDiffs = "Show _Only Diffs";

  /// <summary>
  /// View → Diffs: Show Only Diffs also hides the unchanged boxes a changed line from a change ends
  /// at, with that line.
  /// </summary>
  public const string PrimarilyNodes = "_Primarily Nodes";

  /// <summary>
  /// View → Diffs: shows the boxes and lines the open plan removes; off, hides them, with or
  /// without Show Only Diffs.
  /// </summary>
  public const string ShowRemoved = "Show _Removed";

  /// <summary>
  /// View → Diffs: opens every shown box the open plan changes that has a shown box inside it, at
  /// every depth down to members, then fits the level in view.
  /// </summary>
  public const string ExpandDiffs = "_Expand Diffs";

  /// <summary>View menu: a submenu with one entry per pattern, each showing or hiding its lines' labels.</summary>
  public const string LineLabels = "_Line Labels";

  /// <summary>View → Line Labels: hides every pattern's labels.</summary>
  public const string HideAllLineLabels = "_Hide All";

  /// <summary>View → Line Labels: shows every pattern's labels.</summary>
  public const string ShowAllLineLabels = "_Show All";

  /// <summary>View menu: shows the platform's own libraries, such as System.Console, on code levels.</summary>
  public const string ShowPlatformLibraries = "Show _Platform Libraries";

  /// <summary>View menu: groups every build unit's code by folder instead of by namespace.</summary>
  public const string GroupCodeByFolder = "_Group Code by Folder";

  /// <summary>View menu: a submenu choosing which way boxes are laid out.</summary>
  public const string Layout = "La_yout";

  /// <summary>View → Layout: groups of boxes go down the map in rows, and the boxes looked at go at the top.</summary>
  public const string LayoutTopToBottom = "_Top to Bottom";

  /// <summary>View → Layout: groups of boxes go across the map in columns, and the boxes looked at go on the left.</summary>
  public const string LayoutLeftToRight = "_Left to Right";

  /// <summary>View menu: opens a dialog to find any item by part of its name and go to it.</summary>
  public const string Find = "_Find…";

  /// <summary>View menu: opens a dialog to find and show boxes hidden on the level shown.</summary>
  public const string ShowHidden = "Show _Hidden…";

  /// <summary>View menu: shows every box hidden on the level shown.</summary>
  public const string ShowAllHidden = "Show _All Hidden";

  /// <summary>View menu: takes every line off the level shown, until Show All Connections.</summary>
  public const string HideAllConnections = "Hide All _Connections";

  /// <summary>View menu: shows every line on the level shown again.</summary>
  public const string ShowAllConnections = "Show All Co_nnections";

  /// <summary>
  /// The banner shown while another app holds the system's edit lock: {0} names the app, {1} is
  /// when it took the lock.
  /// </summary>
  public const string ReadOnlyBannerFormat = "Read only: {0} is editing this system (since {1:HH:mm}).";

  /// <summary>How the banner names the command-line app, in a session or running one change.</summary>
  public const string CommandLineAppName = "the command-line app";

  /// <summary>How the banner names another desktop app.</summary>
  public const string DesktopAppName = "the desktop app";

  /// <summary>The banner's button that ends a command-line session so this app can edit.</summary>
  public const string TakeOver = "Take Over";
}
