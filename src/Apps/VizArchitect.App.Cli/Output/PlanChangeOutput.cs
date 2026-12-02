namespace VizArchitect.App.Cli.Output;

/// <summary>
/// One entry in a plan's change tree, as <c>system show</c> prints it.
/// </summary>
/// <param name="Item">The item in its group's form, such as <c>component:orders</c> or <c>link:system-&gt;external-system:bank</c>.</param>
/// <param name="Kind">Its kind label, such as <c>«component»</c>.</param>
/// <param name="Name">Its name as planned.</param>
/// <param name="PlanStatus">Its statuses, in lower case.</param>
/// <param name="What">What a rename or move was from, if any.</param>
/// <param name="PlanProblem">Why its change can't be applied as planned, if so.</param>
/// <param name="Level">The scope to show to see it, written as <c>map show</c> takes it; left out for the system's level.</param>
/// <param name="Children">The entries inside it.</param>
public sealed record PlanChangeOutput(
  string Item,
  string Kind,
  string Name,
  IReadOnlyList<string> PlanStatus,
  string? What,
  string? PlanProblem,
  string? Level,
  IReadOnlyList<PlanChangeOutput> Children);
