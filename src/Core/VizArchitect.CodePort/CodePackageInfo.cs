namespace VizArchitect.CodePort;

/// <summary>
/// A package the project read uses, with only the nodes it touches.
/// </summary>
/// <param name="Key">Its key, <c>name@version</c> in lower case.</param>
/// <param name="Name">The package's name, as written.</param>
/// <param name="Version">The package's version.</param>
/// <param name="IsPlatform">Whether it's one of the platform's own libraries.</param>
/// <param name="Nodes">The namespaces, types and members the project touches.</param>
public sealed record CodePackageInfo(
  string Key,
  string Name,
  string Version,
  bool IsPlatform,
  IReadOnlyList<CodeNodeInfo> Nodes);
