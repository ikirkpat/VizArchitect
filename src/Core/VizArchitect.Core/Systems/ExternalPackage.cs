using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// A package the system's code uses but doesn't own, at one version. It holds only the namespaces,
/// types and members the system's code touches.
/// </summary>
public sealed class ExternalPackage
{
  // Built on first use, since the nodes never change once given, and many copies are only ever
  // made to change links. Lazy's default mode makes it safe to read from any thread.
  private readonly Lazy<IReadOnlyDictionary<CodeKey, CodeNode>> nodesByKey;

  /// <summary>
  /// Creates an external package.
  /// </summary>
  /// <param name="name">The package's name, as written.</param>
  /// <param name="version">The package's version.</param>
  /// <param name="isPlatform">Whether it's one of the platform's own libraries.</param>
  /// <param name="nodes">The nodes the system's code touches.</param>
  public ExternalPackage(string name, string version, bool isPlatform, IReadOnlyList<CodeNode> nodes)
    : this(name, version, isPlatform, nodes, Array.Empty<Integration>())
  {
  }

  /// <summary>
  /// Creates an external package with code links from its nodes, which only a plan's move of code
  /// into it gives it.
  /// </summary>
  /// <param name="name">The package's name, as written.</param>
  /// <param name="version">The package's version.</param>
  /// <param name="isPlatform">Whether it's one of the platform's own libraries.</param>
  /// <param name="nodes">The nodes the system's code touches.</param>
  /// <param name="links">The code links that start at its nodes.</param>
  public ExternalPackage(string name, string version, bool isPlatform, IReadOnlyList<CodeNode> nodes, IReadOnlyList<Integration> links)
  {
    Name = name;
    Version = version;
    IsPlatform = isPlatform;
    Nodes = nodes;
    Links = links;
    Key = KeyOf(name, version);
    nodesByKey = new Lazy<IReadOnlyDictionary<CodeKey, CodeNode>>(() => CodeNodeLookup.FirstByKey(nodes));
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

  /// <summary>The node with this key, or null when there's none.</summary>
  public CodeNode? NodeOf(CodeKey key) => nodesByKey.Value.GetValueOrDefault(key);

  /// <summary>
  /// The code links that start at its nodes. Code read from a package has none; a plan's move of
  /// code into it brings the moved code's links along.
  /// </summary>
  public IReadOnlyList<Integration> Links { get; }

  /// <summary>The same package, with these nodes and links.</summary>
  public ExternalPackage WithCode(IReadOnlyList<CodeNode> nodes, IReadOnlyList<Integration> links)
  {
    return new ExternalPackage(Name, Version, IsPlatform, nodes, links);
  }

  /// <summary>The key of the package with this name and version.</summary>
  public static string KeyOf(string name, string version) => $"{name}@{version}".ToLowerInvariant();

  /// <summary>
  /// The package's name as its key gives it, in lower case. A text with no version is taken as the name.
  /// </summary>
  public static string NameInKey(string key)
  {
    int versionStart = key.LastIndexOf('@');
    return versionStart > 0 ? key.Substring(0, versionStart) : key;
  }
}
