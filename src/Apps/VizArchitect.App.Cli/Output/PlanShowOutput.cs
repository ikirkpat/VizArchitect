namespace VizArchitect.App.Cli.Output;

/// <summary>
/// A plan's details and change tree, as <c>plan show</c> prints them, and as the <c>plan</c>
/// commands that change a plan answer with it.
/// </summary>
/// <param name="Id">Its ID.</param>
/// <param name="Title">Its title.</param>
/// <param name="Description">Its description, if any.</param>
/// <param name="Links">Its links to related work.</param>
/// <param name="CreatedAt">When it was started.</param>
/// <param name="UpdatedAt">When it was last changed.</param>
/// <param name="File">The full path of its file; left out before the system's first save.</param>
/// <param name="Recent">Whether its file is outside the plans folder, on this machine's recent list.</param>
/// <param name="Changes">Its change tree.</param>
public sealed record PlanShowOutput(
  string Id,
  string Title,
  string? Description,
  IReadOnlyList<string> Links,
  DateTimeOffset CreatedAt,
  DateTimeOffset UpdatedAt,
  string? File,
  bool Recent,
  IReadOnlyList<PlanChangeOutput> Changes);
