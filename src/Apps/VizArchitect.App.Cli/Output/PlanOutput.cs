namespace VizArchitect.App.Cli.Output;

/// <summary>
/// A plan's details, as <c>system show</c> under the plan and <c>system edit</c> print them.
/// </summary>
/// <param name="Id">Its ID.</param>
/// <param name="Title">Its title.</param>
/// <param name="Description">Its description, if any.</param>
/// <param name="Links">Its links to related work.</param>
/// <param name="CreatedAt">When it was started.</param>
/// <param name="UpdatedAt">When it was last changed.</param>
public sealed record PlanOutput(
  string Id,
  string Title,
  string? Description,
  IReadOnlyList<string> Links,
  DateTimeOffset CreatedAt,
  DateTimeOffset UpdatedAt);
