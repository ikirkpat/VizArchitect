using Microsoft.CodeAnalysis;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Places the far end of a link: in the project read, in another project of the solution, or in a
/// package. For a package, it also keeps the nodes touched (the member, its types and namespaces),
/// so each package holds only what the project uses.
/// </summary>
internal sealed class TargetResolver
{
  private readonly Compilation compilation;
  private readonly Project project;
  private readonly Dictionary<string, PackageIdentity> packages = new Dictionary<string, PackageIdentity>();
  private readonly Dictionary<string, NodeCollector> packageNodes = new Dictionary<string, NodeCollector>();

  public TargetResolver(Compilation compilation, Project project)
  {
    this.compilation = compilation;
    this.project = project;
  }

  /// <summary>Whether the symbol is written in the project read.</summary>
  public bool IsInThisProject(ISymbol symbol)
  {
    return SymbolEqualityComparer.Default.Equals(symbol.ContainingAssembly, compilation.Assembly);
  }

  /// <summary>
  /// Where a type or member is, or null when it can't be placed (an assembly with no file).
  /// </summary>
  public CodeTargetInfo? Locate(ISymbol symbol)
  {
    CodeKey key = CodeKeys.Of(symbol);
    CodeNodeKind kind = symbol is INamedTypeSymbol ? CodeNodeKind.Type : CodeNodeKind.Member;
    if (IsInThisProject(symbol))
    {
      return new CodeTargetInfo(key, kind, null, null);
    }

    string? projectPath = OtherProjectPathOf(symbol.ContainingAssembly);
    if (projectPath is not null)
    {
      return new CodeTargetInfo(key, kind, projectPath, null);
    }

    PackageIdentity? package = PackageOf(symbol.ContainingAssembly);
    if (package is null)
    {
      return null;
    }

    AddPackageNode(package, symbol);
    return new CodeTargetInfo(key, kind, null, package.Key);
  }

  /// <summary>
  /// Every package touched so far, with its touched nodes.
  /// </summary>
  public IReadOnlyList<CodePackageInfo> Packages()
  {
    return packages.Values
      .Select(package => new CodePackageInfo(
        package.Key,
        package.Name,
        package.Version,
        package.IsPlatform,
        packageNodes[package.Key].Nodes))
      .ToList();
  }

  /// <summary>
  /// The full paths of the projects the project read references.
  /// </summary>
  public IReadOnlyList<string> ProjectReferences() => ProjectReferencesOf(project);

  /// <summary>
  /// The full paths of the projects a loaded project references.
  /// </summary>
  public static IReadOnlyList<string> ProjectReferencesOf(Project project)
  {
    return project.ProjectReferences
      .Select(reference => project.Solution.GetProject(reference.ProjectId)?.FilePath)
      .OfType<string>()
      .ToList();
  }

  private string? OtherProjectPathOf(IAssemblySymbol assembly)
  {
    Project? other = project.Solution.Projects.FirstOrDefault(
      candidate => candidate.Id != project.Id && candidate.AssemblyName == assembly.Name);

    return other?.FilePath;
  }

  private PackageIdentity? PackageOf(IAssemblySymbol assembly)
  {
    if (compilation.GetMetadataReference(assembly) is not PortableExecutableReference reference || reference.FilePath is null)
    {
      return null;
    }

    string version = assembly.Identity.Version.ToString();
    PackageIdentity package = PackageLocation.Of(reference.FilePath, assembly.Name, version);
    if (packages.TryAdd(package.Key, package))
    {
      packageNodes[package.Key] = new NodeCollector();
    }

    return packages[package.Key];
  }

  private void AddPackageNode(PackageIdentity package, ISymbol symbol)
  {
    NodeCollector nodes = packageNodes[package.Key];
    if (symbol is INamedTypeSymbol type)
    {
      AddPackageType(type, nodes);
      return;
    }

    CodeKey typeKey = AddPackageType(symbol.ContainingType, nodes);
    nodes.Add(SymbolReader.MemberNode(symbol, typeKey));
  }

  private static CodeKey AddPackageType(INamedTypeSymbol type, NodeCollector nodes)
  {
    INamedTypeSymbol definition = type.OriginalDefinition;
    CodeKey key = CodeKeys.Of(definition);
    if (nodes.Has(key))
    {
      return key;
    }

    CodeKey? parent;
    if (definition.ContainingType is not null)
    {
      parent = AddPackageType(definition.ContainingType, nodes);
    }
    else
    {
      parent = SymbolReader.AddNamespaceChain(definition.ContainingNamespace, nodes);
    }

    CodeKey? folderParent = definition.ContainingType is null ? null : parent;
    string label = CSharpKindLabels.Of(definition);
    string name = NodeNames.Of(definition);
    nodes.Add(new CodeNodeInfo(key, CodeNodeKind.Type, label, name, parent, folderParent));
    return key;
  }
}
