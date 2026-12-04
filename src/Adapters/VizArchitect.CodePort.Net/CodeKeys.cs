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
  private const string NamespacePrefix = "N:";
  private const string TypePrefix = "T:";
  private const string MethodPrefix = "M:";
  private const string PropertyPrefix = "P:";
  private const string FieldPrefix = "F:";
  private const string EventPrefix = "E:";
  private const string ConstructorName = "#ctor";
  private const string IndexerName = "Item";
  private const int PrefixLength = 2;
  private const string TypeArityMark = "`";
  private const string MethodArityMark = "``";
  private const string ByReferenceMark = "@";
  private const string ConversionReturnMark = "~";

  private static readonly string[] NoTypeParameters = Array.Empty<string>();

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

  /// <summary>
  /// The key a planned item will have once it's written: its documentation comment ID, or its
  /// path for a folder or file. A namespace's or type's comes from the node it's in, with a generic
  /// type's arity (<c>Box`1</c>). A member's prefix comes from its label, and a method's,
  /// constructor's, indexer's or operator's parameter list from <paramref name="parameters"/>, with
  /// <c>@</c> after a <c>ref</c>, <c>out</c> or <c>in</c> parameter and the method's own type
  /// parameters as <c>``0</c>, <c>``1</c>…; a conversion operator adds <c>~</c> and its return type.
  /// </summary>
  /// <param name="parent">The key of the node it's in, or null for the top of its project.</param>
  /// <param name="kind">Its kind.</param>
  /// <param name="kindLabel">Its label, such as «class» or «method».</param>
  /// <param name="name">Its name as typed, or as the map shows it.</param>
  /// <param name="parameters">A method's, constructor's, indexer's or operator's parameters.</param>
  /// <param name="returnType">A member's return type as written, or null.</param>
  /// <param name="knownTypes">The types the system already has, where parameter types are looked up first.</param>
  public static CodeKey For(
    CodeKey? parent,
    CodeNodeKind kind,
    string kindLabel,
    string name,
    IReadOnlyList<PlannedParameter> parameters,
    string? returnType,
    KnownTypeNames knownTypes)
  {
    switch (kind)
    {
      case CodeNodeKind.Folder:
        return OfFolder(PathUnder(parent, name));
      case CodeNodeKind.File:
        return OfFile(PathUnder(parent, name));
      case CodeNodeKind.Namespace:
        return CodeKey.Parse(NamespacePrefix + DottedUnder(parent, name));
      case CodeNodeKind.Type:
        return CodeKey.Parse(TypePrefix + DottedUnder(parent, GenericNameOf(name, TypeArityMark)));
      default:
        return MemberKey(parent, kindLabel, PlannedNames.BaseOf(name), parameters, returnType, knownTypes);
    }
  }

  private static CodeKey MemberKey(
    CodeKey? parent,
    string kindLabel,
    string name,
    IReadOnlyList<PlannedParameter> parameters,
    string? returnType,
    KnownTypeNames knownTypes)
  {
    PlannedTypeScope scope = new PlannedTypeScope(NamespaceOfType(parent), knownTypes);
    switch (kindLabel)
    {
      case CSharpKindLabels.Property:
        return CodeKey.Parse(PropertyPrefix + DottedUnder(parent, name));
      case CSharpKindLabels.Indexer:
        return CodeKey.Parse(PropertyPrefix + DottedUnder(parent, IndexerName) + ParameterList(parameters, scope, NoTypeParameters));
      case CSharpKindLabels.Field:
      case CSharpKindLabels.Constant:
      case CSharpKindLabels.EnumValue:
        return CodeKey.Parse(FieldPrefix + DottedUnder(parent, name));
      case CSharpKindLabels.Event:
        return CodeKey.Parse(EventPrefix + DottedUnder(parent, name));
      case CSharpKindLabels.Constructor:
        return CodeKey.Parse(MethodPrefix + DottedUnder(parent, ConstructorName) + ParameterList(parameters, scope, NoTypeParameters));
      case CSharpKindLabels.Operator:
        return OperatorKey(parent, name, parameters, returnType, scope);
      default:
        return MethodKey(parent, name, parameters, scope);
    }
  }

  private static CodeKey MethodKey(CodeKey? parent, string name, IReadOnlyList<PlannedParameter> parameters, PlannedTypeScope scope)
  {
    IReadOnlyList<string> typeParameters = PlannedTypes.ArgumentsOf(name);
    string methodName = GenericNameOf(name, MethodArityMark);
    string parameterList = ParameterList(parameters, scope, typeParameters);
    return CodeKey.Parse(MethodPrefix + DottedUnder(parent, methodName) + parameterList);
  }

  private static CodeKey OperatorKey(
    CodeKey? parent,
    string name,
    IReadOnlyList<PlannedParameter> parameters,
    string? returnType,
    PlannedTypeScope scope)
  {
    PlannedOperator planned = PlannedOperator.Of(name, parameters.Count);
    string key = MethodPrefix + DottedUnder(parent, planned.MetadataName) + ParameterList(parameters, scope, NoTypeParameters);
    if (planned.IsConversion && returnType is not null)
    {
      key += ConversionReturnMark + PlannedTypes.DocIdOf(returnType, scope, NoTypeParameters);
    }

    return CodeKey.Parse(key);
  }

  // A generic name with its arity in place of its type parameters: Box<T> is Box`1 for a type and
  // Map<T> is Map``1 for a method.
  private static string GenericNameOf(string name, string arityMark)
  {
    IReadOnlyList<string> typeParameters = PlannedTypes.ArgumentsOf(name);
    string plainName = PlannedTypes.NameWithoutArgumentsOf(name);
    return typeParameters.Count == 0 ? plainName : plainName + arityMark + typeParameters.Count;
  }

  // The namespace of the type a member is in: the type's dotted name without its own last part.
  private static string? NamespaceOfType(CodeKey? parent)
  {
    if (parent is null || !parent.Value.StartsWith(TypePrefix, StringComparison.Ordinal))
    {
      return null;
    }

    string typeName = parent.Value.Substring(PrefixLength);
    int lastDot = typeName.LastIndexOf('.');
    return lastDot < 0 ? null : typeName.Substring(0, lastDot);
  }

  // A namespace's, type's or member's dotted name: its parent's name (without its prefix), then its own.
  private static string DottedUnder(CodeKey? parent, string name)
  {
    if (parent is null || !IsSymbolKey(parent))
    {
      return name;
    }

    return parent.Value.Substring(PrefixLength) + "." + name;
  }

  private static bool IsSymbolKey(CodeKey key)
  {
    return key.Value.StartsWith(NamespacePrefix, StringComparison.Ordinal) || key.Value.StartsWith(TypePrefix, StringComparison.Ordinal);
  }

  // A folder's or file's path: its parent folder's path, then its own name.
  private static string PathUnder(CodeKey? parent, string name)
  {
    if (parent is null || !parent.Value.StartsWith(FolderPrefix, StringComparison.Ordinal))
    {
      return name;
    }

    return parent.Value.Substring(FolderPrefix.Length) + "/" + name;
  }

  // No parameters gives no parentheses, as documentation comment IDs write it.
  private static string ParameterList(IReadOnlyList<PlannedParameter> parameters, PlannedTypeScope scope, IReadOnlyList<string> typeParameters)
  {
    if (parameters.Count == 0)
    {
      return string.Empty;
    }

    IEnumerable<string> types = parameters.Select(parameter => ParameterTypeOf(parameter, scope, typeParameters));
    return "(" + string.Join(",", types) + ")";
  }

  private static string ParameterTypeOf(PlannedParameter parameter, PlannedTypeScope scope, IReadOnlyList<string> typeParameters)
  {
    string type = PlannedTypes.DocIdOf(parameter.Type, scope, typeParameters);
    return parameter.IsByReference ? type + ByReferenceMark : type;
  }
}
