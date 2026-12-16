using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// One code node, in a build unit's code file or an external package's file. <c>File</c> and
/// <c>Line</c> say where a type or member is written (a path inside the code location); they're
/// null for other nodes and missing from files saved before they were noted. <c>Details</c> are a
/// member's details read from the code (such as its parameters and return type); null for a node
/// with none, and missing from files saved before members kept them. A member's method flow isn't
/// here: it's a file of its own (<see cref="FlowFileDocument"/>).
/// </summary>
public sealed record CodeNodeFileDocument(
  string Key,
  CodeNodeKind Kind,
  string KindLabel,
  string Name,
  string? NamespaceParent,
  string? FolderParent,
  string? File = null,
  int? Line = null,
  IReadOnlyDictionary<string, string>? Details = null);
