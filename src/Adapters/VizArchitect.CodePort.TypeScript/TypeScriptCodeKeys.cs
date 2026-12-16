using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.TypeScript;

/// <summary>
/// The keys of a TypeScript project's nodes, the same ones the Node reader makes
/// (<c>reader/src/codeKeys.ts</c>), so a planned item gets the key it will have once it's written.
/// Paths are relative to the project's folder and use <c>/</c>.
/// </summary>
internal static class TypeScriptCodeKeys
{
  public const string FolderPrefix = "folder:";
  public const string FilePrefix = "file:";
  public const string NamespaceFolderPrefix = "ns-folder:";
  public const string NamespaceFilePrefix = "ns-file:";
  public const string ModulePrefix = "module:";
  public const string TypePrefix = "type:";
  public const string MemberPrefix = "member:";

  private const char OwnerSeparator = '#';
  private const char NameSeparator = '.';

  /// <summary>A folder: <c>folder:src/ui</c>.</summary>
  public static CodeKey Folder(string path) => CodeKey.Parse(FolderPrefix + path);

  /// <summary>A file: <c>file:src/ui/List.tsx</c>.</summary>
  public static CodeKey File(string path) => CodeKey.Parse(FilePrefix + path);

  /// <summary>A file's module: <c>module:src/ui/List.tsx</c>.</summary>
  public static CodeKey Module(string filePath) => CodeKey.Parse(ModulePrefix + filePath);

  /// <summary>
  /// A type in a file's module, by its name inside the module: <c>type:src/shapes.ts#Shapes.Circle</c>.
  /// </summary>
  public static CodeKey Type(string filePath, string qualifiedName)
  {
    return CodeKey.Parse(TypePrefix + filePath + OwnerSeparator + qualifiedName);
  }

  /// <summary>
  /// A member: <c>member:src/a.ts#Store.save(Item, number)</c> in a type,
  /// <c>member:src/a.ts#listStudents()</c> in the module itself (an empty owner). A function, method
  /// or constructor carries its parameter types; anything else passes null.
  /// </summary>
  public static CodeKey Member(string filePath, string ownerName, string name, IReadOnlyList<string>? parameterTypes)
  {
    string key = MemberPrefix + filePath + OwnerSeparator;
    if (ownerName.Length > 0)
    {
      key += ownerName + NameSeparator;
    }

    key += name;
    if (parameterTypes is not null)
    {
      key += "(" + string.Join(", ", parameterTypes) + ")";
    }

    return CodeKey.Parse(key);
  }

  /// <summary>
  /// The file and the name inside the module of a module or type key: (<c>src/a.ts</c>, empty) for
  /// a module, (<c>src/a.ts</c>, <c>Store</c>) for a type; null for any other key.
  /// </summary>
  public static (string FilePath, string OwnerName)? OwnerOf(CodeKey key)
  {
    string value = key.Value;
    if (value.StartsWith(ModulePrefix, StringComparison.Ordinal))
    {
      return (value.Substring(ModulePrefix.Length), string.Empty);
    }

    if (!value.StartsWith(TypePrefix, StringComparison.Ordinal))
    {
      return null;
    }

    string rest = value.Substring(TypePrefix.Length);
    int separator = rest.IndexOf(OwnerSeparator);
    if (separator < 0)
    {
      return null;
    }

    return (rest.Substring(0, separator), rest.Substring(separator + 1));
  }
}
