namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// How a box is drawn.
/// </summary>
public enum BoxShape
{
  /// <summary>A rounded box: a system, component, build unit, package, namespace, folder or file.</summary>
  Item,

  /// <summary>A square-cornered box: a type.</summary>
  Type,

  /// <summary>A pill: a member.</summary>
  Member,
}
