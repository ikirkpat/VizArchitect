using VizArchitect.CodePort;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Generating;

/// <summary>
/// The packages one run's reads use, one per key, with the nodes they touch merged.
/// </summary>
internal sealed class RunPackages
{
  private const string LocalProjectVersion = "local";

  private readonly Dictionary<string, PackageShape> packages = new Dictionary<string, PackageShape>();

  /// <summary>
  /// Adds what one read found in its packages.
  /// </summary>
  public void AddAll(IEnumerable<CodePackageInfo> found)
  {
    foreach (CodePackageInfo package in found)
    {
      PackageShape shape = ShapeOf(package.Key, package.Name, package.Version, package.IsPlatform);
      foreach (CodeNodeInfo node in package.Nodes)
      {
        shape.Nodes[node.Key] = ReadMapping.NodeOf(node);
      }
    }
  }

  /// <summary>
  /// Adds a package standing for a project outside the code location, and gives its key.
  /// </summary>
  public string AddLocalProject(string projectPath)
  {
    string name = Path.GetFileNameWithoutExtension(projectPath);
    string key = ExternalPackage.KeyOf(name, LocalProjectVersion);
    ShapeOf(key, name, LocalProjectVersion, false);
    return key;
  }

  /// <summary>
  /// Adds a node for a link target in a package the adapter gave no nodes for, unless it has one.
  /// </summary>
  public void AddTargetIfMissing(string packageKey, CodeKey key, CodeNodeKind kind)
  {
    if (!packages.TryGetValue(packageKey, out PackageShape? shape) || shape.Nodes.ContainsKey(key))
    {
      return;
    }

    shape.Nodes[key] = new CodeNode(key, kind, string.Empty, key.Value, null, null);
  }

  /// <summary>
  /// Every package, with its nodes.
  /// </summary>
  public IReadOnlyList<ExternalPackage> All()
  {
    return packages.Values
      .Select(shape => new ExternalPackage(shape.Name, shape.Version, shape.IsPlatform, shape.Nodes.Values.ToList()))
      .ToList();
  }

  private PackageShape ShapeOf(string key, string name, string version, bool isPlatform)
  {
    if (!packages.TryGetValue(key, out PackageShape? shape))
    {
      shape = new PackageShape(name, version, isPlatform);
      packages[key] = shape;
    }

    return shape;
  }

  private sealed class PackageShape
  {
    public PackageShape(string name, string version, bool isPlatform)
    {
      Name = name;
      Version = version;
      IsPlatform = isPlatform;
    }

    public string Name { get; }

    public string Version { get; }

    public bool IsPlatform { get; }

    public Dictionary<CodeKey, CodeNode> Nodes { get; } = new Dictionary<CodeKey, CodeNode>();
  }
}
