namespace VizArchitect.App.Cli.Output;

/// <summary>
/// A box on a method flow for one use of a type: the member uses inside it name its ID.
/// </summary>
/// <param name="Id">The box's ID.</param>
/// <param name="Label">The type's name with where it lives, such as <c>Orders API › Shop.Store</c>.</param>
/// <param name="Type">The type, written as code boxes are.</param>
/// <param name="PlanStatus">Its statuses under the plan the command ran under, in lower case; left out with no plan.</param>
public sealed record FlowClassBoxOutput(string Id, string Label, string Type, IReadOnlyList<string>? PlanStatus = null);
