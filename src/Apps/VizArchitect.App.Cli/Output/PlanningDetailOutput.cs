namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One detail field a planned code item can have, given with <c>--detail name=value</c>.
/// </summary>
/// <param name="Name">The name to give it with <c>--detail</c>.</param>
/// <param name="Label">What it is, as the user sees it.</param>
/// <param name="IsList">Whether it holds a list: repeat <c>--detail</c> once per value.</param>
public sealed record PlanningDetailOutput(string Name, string Label, bool IsList);
