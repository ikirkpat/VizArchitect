namespace VizArchitect.App.Cli.Commands;

/// <summary>
/// The verbs more than one command group uses.
/// </summary>
public static class CommandNames
{
  /// <summary>Lists a group's items.</summary>
  public const string List = "list";

  /// <summary>Shows one thing.</summary>
  public const string Show = "show";

  /// <summary>Adds an item.</summary>
  public const string Add = "add";

  /// <summary>Changes an item.</summary>
  public const string Edit = "edit";

  /// <summary>Moves an item.</summary>
  public const string Move = "move";

  /// <summary>Removes an item.</summary>
  public const string Remove = "remove";

  /// <summary>Reverts the open plan's change to an item, and every change inside it.</summary>
  public const string Revert = "revert";

  /// <summary>Moves items into a group.</summary>
  public const string Join = "join";

  /// <summary>Takes items out of their group.</summary>
  public const string Leave = "leave";
}
