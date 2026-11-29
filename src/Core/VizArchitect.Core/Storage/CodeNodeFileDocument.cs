using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// One code node, in a build unit's code file or an external package's file.
/// </summary>
public sealed record CodeNodeFileDocument(
  string Key,
  CodeNodeKind Kind,
  string KindLabel,
  string Name,
  string? NamespaceParent,
  string? FolderParent);
