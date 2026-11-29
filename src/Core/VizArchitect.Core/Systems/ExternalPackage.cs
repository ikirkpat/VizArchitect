namespace VizArchitect.Core.Systems;

/// <summary>
/// A package the system's code uses but doesn't own, at one version. It holds only the namespaces,
/// types and members the system's code touches.
/// </summary>
public sealed class ExternalPackage
{
  /// <summary>
  /// Creates an external package.
  /// </summary>
  /// <param name="name">The package's name, as written.</param>
  /// <param name="version">The package's version.</param>
  /// <param name="isPlatform">Whether it's one of the platform's own libraries.</param>
  /// <param name="nodes">The nodes the system's code touches.</param>
  public ExternalPackage(string name, string version, bool isPlatform, IReadOnlyList<CodeNode> nodes)
  {
    Name = name;
    Version = version;
    IsPlatform = isPlatform;
    Nodes = nodes;
    Key = KeyOf(name, version);
  }

  /// <summary>Its key: its name and version in lower case, as <c>name@version</c>.</summary>
  public string Key { get; }

  /// <summary>The package's name, as written.</summary>
  public string Name { get; }

  /// <summary>The package's version.</summary>
  public string Version { get; }

  /// <summary>Whether it's one of the platform's own libraries.</summary>
  public bool IsPlatform { get; }

  /// <summary>The nodes the system's code touches.</summary>
  public IReadOnlyList<CodeNode> Nodes { get; }

  /// <summary>The key of the package with this name and version.</summary>
  public static string KeyOf(string name, string version) => $"{name}@{version}".ToLowerInvariant();
}
