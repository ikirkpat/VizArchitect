using System.Text.Json.Serialization;

namespace VizArchitect.Core.Storage;

/// <summary>
/// A thread as a plan file holds it: where its comment was made, and its notes, comment first.
/// </summary>
/// <param name="Id">The thread's ID.</param>
/// <param name="Targets">The nodes and lines an on-node comment is on; left out for an inside comment.</param>
/// <param name="Inside">The scope an inside comment is about; left out otherwise.</param>
/// <param name="InsideWorld">Whether it's an inside comment on the world view; left out when false.</param>
/// <param name="Notes">The comment, then each reply in the order written.</param>
public sealed record ThreadFileDocument(
  string Id,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<NoteTargetFileDocument>? Targets,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PlanItemFileDocument? Inside,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool InsideWorld,
  IReadOnlyList<NoteFileDocument> Notes);
