using Microsoft.CodeAnalysis;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Finds a project's public nodes: its types and members, the namespaces holding them, and the
/// folders and files they're written in. Each node gets both parents: its namespace (or holding
/// type) and its file (or holding type). A type split over several files is placed in the first.
/// </summary>
internal sealed class SymbolReader
{
  private readonly string projectFolder;
  private readonly ReadProgress progress;
  private readonly NodeCollector nodes = new NodeCollector();

  private SymbolReader(string projectFolder, ReadProgress progress)
  {
    this.projectFolder = projectFolder;
    this.progress = progress;
  }

  /// <summary>
  /// Every public node of the compilation's own code.
  /// </summary>
  /// <param name="compilation">The project's compilation.</param>
  /// <param name="projectFilePath">The project file's full path.</param>
  /// <param name="progress">Told each member as it's read.</param>
  public static IReadOnlyList<CodeNodeInfo> Read(Compilation compilation, string projectFilePath, ReadProgress progress)
  {
    string projectFolder = Path.GetDirectoryName(projectFilePath)!;
    SymbolReader reader = new SymbolReader(projectFolder, progress);
    foreach (INamedTypeSymbol type in ShownTypesOf(compilation))
    {
      reader.AddType(type);
    }

    return reader.nodes.Nodes;
  }

  /// <summary>
  /// Every shown type written in the compilation's own code, nested ones included.
  /// </summary>
  public static IEnumerable<INamedTypeSymbol> ShownTypesOf(Compilation compilation)
  {
    return TypesIn(compilation.Assembly.GlobalNamespace)
      .Where(type => type.Locations.Any(location => location.IsInSource))
      .Where(Visibility.IsShown);
  }

  /// <summary>
  /// A type's shown members, in the order they're written, without its nested types.
  /// </summary>
  public static IEnumerable<ISymbol> ShownMembersOf(INamedTypeSymbol type)
  {
    return type.GetMembers()
      .Where(member => member is not INamedTypeSymbol)
      .Where(Visibility.IsShown);
  }

  /// <summary>
  /// The node for a namespace, adding its outer namespaces too. Null for the global namespace.
  /// </summary>
  public static CodeKey? AddNamespaceChain(INamespaceSymbol? space, NodeCollector nodes)
  {
    if (space is null || space.IsGlobalNamespace)
    {
      return null;
    }

    CodeKey key = CodeKeys.Of(space);
    if (nodes.Has(key))
    {
      return key;
    }

    CodeKey? parent = AddNamespaceChain(space.ContainingNamespace, nodes);
    nodes.Add(new CodeNodeInfo(key, CodeNodeKind.Namespace, CSharpKindLabels.Namespace, space.Name, parent, null));
    return key;
  }

  /// <summary>
  /// The node for a member of a type that's already a node.
  /// </summary>
  /// <param name="member">The member.</param>
  /// <param name="typeKey">The key of the type holding it.</param>
  /// <param name="spot">Where it's written, for a member of the project read; null otherwise.</param>
  public static CodeNodeInfo MemberNode(ISymbol member, CodeKey typeKey, CodeSpotInfo? spot = null)
  {
    CodeKey key = CodeKeys.Of(member);
    string label = CSharpKindLabels.Of(member);
    string name = NodeNames.Of(member);
    IReadOnlyDictionary<string, string> details = MemberDetails.Of(member);
    return new CodeNodeInfo(key, CodeNodeKind.Member, label, name, typeKey, typeKey, spot, details);
  }

  private static IEnumerable<INamedTypeSymbol> TypesIn(INamespaceSymbol space)
  {
    foreach (INamedTypeSymbol type in space.GetTypeMembers())
    {
      foreach (INamedTypeSymbol inner in WithNestedTypes(type))
      {
        yield return inner;
      }
    }

    foreach (INamespaceSymbol inner in space.GetNamespaceMembers())
    {
      foreach (INamedTypeSymbol type in TypesIn(inner))
      {
        yield return type;
      }
    }
  }

  private static IEnumerable<INamedTypeSymbol> WithNestedTypes(INamedTypeSymbol type)
  {
    yield return type;
    foreach (INamedTypeSymbol nested in type.GetTypeMembers())
    {
      foreach (INamedTypeSymbol inner in WithNestedTypes(nested))
      {
        yield return inner;
      }
    }
  }

  private void AddType(INamedTypeSymbol type)
  {
    CodeKey key = CodeKeys.Of(type);
    CodeKey? namespaceParent = NamespaceParentOf(type);
    CodeKey? folderParent = FolderParentOf(type);
    string label = CSharpKindLabels.Of(type);
    string name = NodeNames.Of(type);
    CodeSpotInfo? spot = SpotOf(type);

    nodes.Add(new CodeNodeInfo(key, CodeNodeKind.Type, label, name, namespaceParent, folderParent, spot));
    AddMembers(type, key);
  }

  private void AddMembers(INamedTypeSymbol type, CodeKey typeKey)
  {
    foreach (ISymbol member in ShownMembersOf(type))
    {
      progress.Reached(member);
      CodeSpotInfo? spot = SpotOf(member);
      nodes.Add(MemberNode(member, typeKey, spot));
    }
  }

  private CodeKey? NamespaceParentOf(INamedTypeSymbol type)
  {
    if (type.ContainingType is not null)
    {
      return CodeKeys.Of(type.ContainingType);
    }

    return AddNamespaceChain(type.ContainingNamespace, nodes);
  }

  private CodeKey? FolderParentOf(INamedTypeSymbol type)
  {
    if (type.ContainingType is not null)
    {
      return CodeKeys.Of(type.ContainingType);
    }

    Location? firstLocation = FirstSourceLocationOf(type);
    if (firstLocation is null)
    {
      return null;
    }

    string firstFile = RelativePathOf(firstLocation.SourceTree!.FilePath);
    return AddFileChain(firstFile);
  }

  // Where a symbol is written: its first place in source by file path order, so a type split
  // over several files is written in the same file it's shown under.
  private CodeSpotInfo? SpotOf(ISymbol symbol)
  {
    Location? location = FirstSourceLocationOf(symbol);
    if (location is null)
    {
      return null;
    }

    string filePath = location.SourceTree!.FilePath;
    int line = location.GetLineSpan().StartLinePosition.Line + 1;
    return new CodeSpotInfo(filePath, line);
  }

  private Location? FirstSourceLocationOf(ISymbol symbol)
  {
    return symbol.Locations
      .Where(location => location.IsInSource)
      .OrderBy(location => RelativePathOf(location.SourceTree!.FilePath), StringComparer.Ordinal)
      .ThenBy(location => location.SourceSpan.Start)
      .FirstOrDefault();
  }

  private CodeKey AddFileChain(string relativePath)
  {
    CodeKey key = CodeKeys.OfFile(relativePath);
    if (nodes.Has(key))
    {
      return key;
    }

    CodeKey? folder = AddFolderChain(FolderOf(relativePath));
    string name = NameOf(relativePath);
    nodes.Add(new CodeNodeInfo(key, CodeNodeKind.File, CSharpKindLabels.File, name, null, folder));
    return key;
  }

  private CodeKey? AddFolderChain(string? relativePath)
  {
    if (relativePath is null)
    {
      return null;
    }

    CodeKey key = CodeKeys.OfFolder(relativePath);
    if (nodes.Has(key))
    {
      return key;
    }

    CodeKey? parent = AddFolderChain(FolderOf(relativePath));
    string name = NameOf(relativePath);
    nodes.Add(new CodeNodeInfo(key, CodeNodeKind.Folder, CSharpKindLabels.Folder, name, null, parent));
    return key;
  }

  private string RelativePathOf(string filePath)
  {
    return Path.GetRelativePath(projectFolder, filePath).Replace(Path.DirectorySeparatorChar, '/');
  }

  private static string? FolderOf(string relativePath)
  {
    int lastSlash = relativePath.LastIndexOf('/');
    if (lastSlash < 0)
    {
      return null;
    }

    return relativePath.Substring(0, lastSlash);
  }

  private static string NameOf(string relativePath)
  {
    int lastSlash = relativePath.LastIndexOf('/');
    return relativePath.Substring(lastSlash + 1);
  }
}
