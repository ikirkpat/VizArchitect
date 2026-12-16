using Microsoft.CodeAnalysis;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// A C# member's planning details as written in the code, in the form a planner types them, so a
/// member read from the code can be planned from them: its parameters
/// (<see cref="CSharpPlanningHelp.ParametersField"/>), one per line, such as <c>out string value</c>
/// or <c>params int[] amounts</c>, and its return type or type
/// (<see cref="CSharpPlanningHelp.ReturnTypeField"/>), such as <c>bool</c>. Types are shown as
/// <see cref="NodeNames"/> shows them. A member with no parameters has no parameters detail, and a
/// constructor, a method returning nothing and an enum value have no return type.
/// </summary>
internal static class MemberDetails
{
  private const string LineSeparator = "\n";

  private static readonly SymbolDisplayFormat ParameterFormat = new SymbolDisplayFormat(
    typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameOnly,
    genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
    parameterOptions: SymbolDisplayParameterOptions.IncludeType
      | SymbolDisplayParameterOptions.IncludeName
      | SymbolDisplayParameterOptions.IncludeParamsRefOut
      | SymbolDisplayParameterOptions.IncludeDefaultValue
      | SymbolDisplayParameterOptions.IncludeExtensionThis,
    miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes);

  private static readonly SymbolDisplayFormat TypeFormat = new SymbolDisplayFormat(
    typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameOnly,
    genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
    miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes);

  /// <summary>The member's details; empty for a member with neither parameters nor a type.</summary>
  public static IReadOnlyDictionary<string, string> Of(ISymbol member)
  {
    Dictionary<string, string> details = new Dictionary<string, string>();

    IReadOnlyList<IParameterSymbol> parameters = ParametersOf(member);
    if (parameters.Count > 0)
    {
      IEnumerable<string> lines = parameters.Select(parameter => parameter.ToDisplayString(ParameterFormat));
      details[CSharpPlanningHelp.ParametersField] = string.Join(LineSeparator, lines);
    }

    ITypeSymbol? returnType = ReturnTypeOf(member);
    if (returnType is not null)
    {
      details[CSharpPlanningHelp.ReturnTypeField] = returnType.ToDisplayString(TypeFormat);
    }

    return details;
  }

  private static IReadOnlyList<IParameterSymbol> ParametersOf(ISymbol member)
  {
    if (member is IMethodSymbol method)
    {
      return method.Parameters;
    }

    if (member is IPropertySymbol property)
    {
      return property.Parameters;
    }

    return Array.Empty<IParameterSymbol>();
  }

  private static ITypeSymbol? ReturnTypeOf(ISymbol member)
  {
    switch (member)
    {
      case IMethodSymbol method:
        return HasReturnType(method) ? method.ReturnType : null;
      case IPropertySymbol property:
        return property.Type;
      case IFieldSymbol field:
        return field.ContainingType.TypeKind == TypeKind.Enum ? null : field.Type;
      case IEventSymbol eventSymbol:
        return eventSymbol.Type;
      default:
        return null;
    }
  }

  private static bool HasReturnType(IMethodSymbol method)
  {
    bool isConstructor = method.MethodKind is MethodKind.Constructor or MethodKind.StaticConstructor;
    return !isConstructor && !method.ReturnsVoid;
  }
}
