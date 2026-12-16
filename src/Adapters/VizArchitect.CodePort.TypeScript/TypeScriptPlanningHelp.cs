using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.TypeScript;

/// <summary>
/// What TypeScript offers when planning code that isn't written yet: its kinds of code item with the
/// labels the map shows for them, a member's parameters and return type (the details C#'s matching
/// kinds take), and the key a planned item will have once it's written, the same the reader gives
/// it. The namespace kind isn't offered: in TypeScript it only mirrors folders and files.
/// </summary>
public sealed class TypeScriptPlanningHelp : ICodePlanningHelp
{
  /// <summary>
  /// The detail holding a member's parameters, one per line, as written, such as
  /// <c>page: number = 1</c>. The reader's <c>memberDetails.ts</c> writes the same name.
  /// </summary>
  public const string ParametersField = "parameters";

  /// <summary>
  /// The detail holding a member's return type, or a property's, field's or constant's type, as
  /// written. The reader's <c>memberDetails.ts</c> writes the same name.
  /// </summary>
  public const string ReturnTypeField = "returnType";

  private const string ParametersLabel = "Parameters";
  private const string ReturnTypeLabel = "Return type";
  private const char PathSeparator = '/';
  private const char NameSeparator = '.';

  private static readonly CodeDetailField[] NoDetails = Array.Empty<CodeDetailField>();

  private static readonly CodeDetailField[] MemberDetails =
  {
    new CodeDetailField(ParametersField, ParametersLabel, true, IsSignature: true),
    new CodeDetailField(ReturnTypeField, ReturnTypeLabel, false, IsSignature: true),
  };

  private static readonly string[] TypeLabels =
  {
    TypeScriptKindLabels.Module,
    TypeScriptKindLabels.Class,
    TypeScriptKindLabels.AbstractClass,
    TypeScriptKindLabels.Interface,
    TypeScriptKindLabels.Enum,
    TypeScriptKindLabels.TypeAlias,
    TypeScriptKindLabels.Namespace,
  };

  private static readonly string[] MemberLabels =
  {
    TypeScriptKindLabels.Function,
    TypeScriptKindLabels.Constant,
    TypeScriptKindLabels.Method,
    TypeScriptKindLabels.Property,
    TypeScriptKindLabels.Field,
    TypeScriptKindLabels.Constructor,
    TypeScriptKindLabels.EnumValue,
  };

  private static readonly HashSet<string> FunctionLikeLabels = new HashSet<string>
  {
    TypeScriptKindLabels.Function,
    TypeScriptKindLabels.Method,
    TypeScriptKindLabels.Constructor,
  };

  /// <inheritdoc />
  public ItemId AdapterId => TypeScriptCodeAdapter.AdapterId;

  /// <inheritdoc />
  public CodePlanningInfo Help { get; } = new CodePlanningInfo(new[]
  {
    new CodeKindHelp(CodeNodeKind.Folder, new[] { TypeScriptKindLabels.Folder }, NoDetails),
    new CodeKindHelp(CodeNodeKind.File, new[] { TypeScriptKindLabels.File }, NoDetails),
    new CodeKindHelp(CodeNodeKind.Type, TypeLabels, NoDetails),
    new CodeKindHelp(CodeNodeKind.Member, MemberLabels, MemberDetails),
  });

  /// <inheritdoc />
  public CodeKey KeyFor(
    CodeKey? parent,
    CodeNodeKind kind,
    string kindLabel,
    string name,
    IReadOnlyDictionary<string, string> details,
    IReadOnlyCollection<CodeKey> knownTypes)
  {
    string plainName = name.Trim();
    switch (kind)
    {
      case CodeNodeKind.Folder:
        return TypeScriptCodeKeys.Folder(PathIn(parent, plainName));
      case CodeNodeKind.File:
        return TypeScriptCodeKeys.File(PathIn(parent, plainName));
      case CodeNodeKind.Type:
        return TypeKeyFor(parent, kindLabel, plainName);
      case CodeNodeKind.Member:
        return MemberKeyFor(parent, kindLabel, plainName, details);
      default:
        return TypeScriptCodeKeys.Folder(plainName);
    }
  }

  /// <inheritdoc />
  public string NameFor(CodeNodeKind kind, string kindLabel, string name, IReadOnlyDictionary<string, string> details)
  {
    string plainName = name.Trim();
    if (kind != CodeNodeKind.Member || !FunctionLikeLabels.Contains(kindLabel))
    {
      return plainName;
    }

    return plainName + "(" + string.Join(", ", ParameterTypesOf(details)) + ")";
  }

  // A module is its file's; any other type sits in a module, or in a type or namespace inside one.
  private static CodeKey TypeKeyFor(CodeKey? parent, string kindLabel, string name)
  {
    if (kindLabel == TypeScriptKindLabels.Module)
    {
      return TypeScriptCodeKeys.Module(PathAfter(parent, TypeScriptCodeKeys.FilePrefix) ?? name);
    }

    (string FilePath, string OwnerName) owner = OwnerOf(parent);
    return TypeScriptCodeKeys.Type(owner.FilePath, Qualified(owner.OwnerName, name));
  }

  private static CodeKey MemberKeyFor(CodeKey? parent, string kindLabel, string name, IReadOnlyDictionary<string, string> details)
  {
    (string FilePath, string OwnerName) owner = OwnerOf(parent);
    IReadOnlyList<string>? parameterTypes = null;
    if (FunctionLikeLabels.Contains(kindLabel))
    {
      parameterTypes = ParameterTypesOf(details);
    }

    return TypeScriptCodeKeys.Member(owner.FilePath, owner.OwnerName, name, parameterTypes);
  }

  private static IReadOnlyList<string> ParameterTypesOf(IReadOnlyDictionary<string, string> details)
  {
    string parametersText = details.GetValueOrDefault(ParametersField, string.Empty);
    return TypeScriptParameters.TypesOf(parametersText);
  }

  // The path of an item inside its parent folder, or at the top.
  private static string PathIn(CodeKey? parent, string name)
  {
    string? folderPath = PathAfter(parent, TypeScriptCodeKeys.FolderPrefix);
    if (folderPath is null)
    {
      return name;
    }

    return folderPath + PathSeparator + name;
  }

  private static string? PathAfter(CodeKey? key, string prefix)
  {
    if (key is null || !key.Value.StartsWith(prefix, StringComparison.Ordinal))
    {
      return null;
    }

    return key.Value.Substring(prefix.Length);
  }

  // The module or type a type or member is planned in; an empty one when the parent is neither.
  private static (string FilePath, string OwnerName) OwnerOf(CodeKey? parent)
  {
    if (parent is null)
    {
      return (string.Empty, string.Empty);
    }

    return TypeScriptCodeKeys.OwnerOf(parent) ?? (string.Empty, string.Empty);
  }

  private static string Qualified(string ownerName, string name)
  {
    if (ownerName.Length == 0)
    {
      return name;
    }

    return ownerName + NameSeparator + name;
  }
}
