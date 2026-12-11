using Microsoft.CodeAnalysis;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// The names the map shows for C# symbols: a type's own name, and a member's name with its
/// parameter types so overloads can be told apart.
/// </summary>
internal static class NodeNames
{
  private static readonly SymbolDisplayFormat MemberFormat = new SymbolDisplayFormat(
    typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameOnly,
    genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
    memberOptions: SymbolDisplayMemberOptions.IncludeParameters,
    parameterOptions: SymbolDisplayParameterOptions.IncludeType,
    miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes);

  private static readonly SymbolDisplayFormat TypeFormat = new SymbolDisplayFormat(
    typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameOnly,
    genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters);

  private static readonly SymbolDisplayFormat ProgressMemberFormat = new SymbolDisplayFormat(
    typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameOnly,
    genericsOptions: SymbolDisplayGenericsOptions.None,
    memberOptions: SymbolDisplayMemberOptions.None);

  /// <summary>The name shown for a type or member.</summary>
  public static string Of(ISymbol symbol)
  {
    if (symbol is INamedTypeSymbol type)
    {
      return type.ToDisplayString(TypeFormat);
    }

    if (symbol is IMethodSymbol || (symbol is IPropertySymbol property && property.IsIndexer))
    {
      return symbol.ToDisplayString(MemberFormat);
    }

    return symbol.Name;
  }

  /// <summary>
  /// The name progress shows for a member: its type's name and its own, with no namespace or
  /// parameters, such as <c>Service.Place</c>.
  /// </summary>
  public static string ProgressNameOf(ISymbol member)
  {
    string typeName = member.ContainingType.ToDisplayString(TypeFormat);
    string memberName = member.ToDisplayString(ProgressMemberFormat);
    return $"{typeName}.{memberName}";
  }
}
