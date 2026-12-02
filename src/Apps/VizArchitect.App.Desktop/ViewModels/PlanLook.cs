namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// How the map colors an item under the open plan.
/// </summary>
public enum PlanLook
{
  /// <summary>No plan is open, or the plan doesn't touch it: the usual colors.</summary>
  None,

  /// <summary>The plan adds it: green.</summary>
  New,

  /// <summary>The plan removes it: red.</summary>
  Removed,

  /// <summary>The plan renames, moves or otherwise changes it: yellow.</summary>
  Changed,
}
