using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// One code node, in a build unit's code file or an external package's file. <c>File</c> and
/// <c>Line</c> say where a type or member is written (a path inside the code location); they're
/// null for other nodes and missing from files saved before they were noted. <c>Flow</c> is a
/// member's method flow, null for other nodes and missing from files saved before flows were read.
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
  FlowFileDocument? Flow = null);
