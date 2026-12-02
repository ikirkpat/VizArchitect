namespace VizArchitect.Core.Api;

/// <summary>
/// One detail field a planned code item can have, such as a method's return type.
/// </summary>
/// <param name="Name">The field's name, its key in the item's details.</param>
/// <param name="Label">The label the user sees.</param>
/// <param name="IsList">Whether it holds a list (one value per line), such as parameters.</param>
public readonly record struct PlanningDetailDto(string Name, string Label, bool IsList);
