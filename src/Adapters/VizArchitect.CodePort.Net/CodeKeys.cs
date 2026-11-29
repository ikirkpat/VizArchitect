using Microsoft.CodeAnalysis;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// The keys the C# adapter gives nodes: Roslyn's documentation comment IDs for namespaces, types and
/// members, and the path inside the project (with <c>/</c>) for folders and files.
/// </summary>
internal static class CodeKeys
{
  private const string FolderPrefix = "folder:";
  private const string FilePrefix = "file:";

  /// <summary>The key of a namespace, type or member.</summary>
  public static CodeKey Of(ISymbol symbol)
  {
    string id = symbol.OriginalDefinition.GetDocumentationCommentId() ?? symbol.ToDisplayString();
    return CodeKey.Parse(id);
  }

  /// <summary>The key of a folder, by its path inside the project.</summary>
  public static CodeKey OfFolder(string relativePath) => CodeKey.Parse(FolderPrefix + relativePath);

  /// <summary>The key of a file, by its path inside the project.</summary>
  public static CodeKey OfFile(string relativePath) => CodeKey.Parse(FilePrefix + relativePath);
}
