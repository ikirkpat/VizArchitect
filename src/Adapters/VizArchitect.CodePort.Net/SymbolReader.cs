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
  private readonly NodeCollector nodes = new NodeCollector();

  private SymbolReader(string projectFolder)
  {
    this.projectFolder = projectFolder;
  }

  /// <summary>
  /// Every public node of the compilation's own code.
  /// </summary>
  public static IReadOnlyList<CodeNodeInfo> Read(Compilation compilation, string projectFilePath)
  {
    string projectFolder = Path.GetDirectoryName(projectFilePath)!;
    SymbolReader reader = new SymbolReader(projectFolder);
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
  public static CodeNodeInfo MemberNode(ISymbol member, CodeKey typeKey)
  {
    CodeKey key = CodeKeys.Of(member);
    string label = CSharpKindLabels.Of(member);
    string name = NodeNames.Of(member);
    return new CodeNodeInfo(key, CodeNodeKind.Member, label, name, typeKey, typeKey);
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

    nodes.Add(new CodeNodeInfo(key, CodeNodeKind.Type, label, name, namespaceParent, folderParent));
    AddMembers(type, key);
  }

  private void AddMembers(INamedTypeSymbol type, CodeKey typeKey)
  {
    IEnumerable<ISymbol> members = type.GetMembers()
      .Where(member => member is not INamedTypeSymbol)
      .Where(Visibility.IsShown);

    foreach (ISymbol member in members)
    {
      nodes.Add(MemberNode(member, typeKey));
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

    string? firstFile = type.Locations
      .Where(location => location.IsInSource)
      .Select(location => RelativePathOf(location.SourceTree!.FilePath))
      .OrderBy(path => path, StringComparer.Ordinal)
      .FirstOrDefault();

    if (firstFile is null)
    {
      return null;
    }

    return AddFileChain(firstFile);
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
