using System.Text.Json.Serialization;

namespace VizArchitect.Core.Storage;

/// <summary>
/// One node or line a comment is on, as a plan file holds it: a node as <see cref="Item"/>, or a
/// line as its two ends and pattern.
/// </summary>
/// <param name="Item">The node; left out for a line.</param>
/// <param name="From">The box a line starts at; left out for a node.</param>
/// <param name="To">The box a line ends at; left out for a node.</param>
/// <param name="PatternId">A line's pattern; left out for a node or a plain rolled-up line.</param>
public sealed record NoteTargetFileDocument(
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PlanItemFileDocument? Item = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PlanItemFileDocument? From = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PlanItemFileDocument? To = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? PatternId = null);
