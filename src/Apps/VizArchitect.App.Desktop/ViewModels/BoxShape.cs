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

  /// <summary>A diamond: a decision in a method flow.</summary>
  Decision,

  /// <summary>A hexagon: a loop in a method flow.</summary>
  Loop,

  /// <summary>A box with a doubled border: a try block in a method flow.</summary>
  TryBlock,

  /// <summary>A circle: a return, throw or break in a method flow.</summary>
  Exit,

  /// <summary>A frame around a method flow's nodes for members of one type, labeled in its header.</summary>
  ClassBox,
}
