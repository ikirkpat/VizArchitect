namespace VizArchitect.Core.Storage;

/// <summary>
/// What an external package's file, <c>external-packages/&lt;name&gt;@&lt;version&gt;.json</c> (a scoped name's <c>/</c> as <c>+</c>), holds:
/// the package and only the nodes the system's code touches.
/// </summary>
public sealed record ExternalPackageFileDocument(
  string Name,
  string Version,
  bool IsPlatform,
  IReadOnlyList<CodeNodeFileDocument>? Nodes);
