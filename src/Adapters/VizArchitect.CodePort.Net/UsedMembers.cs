using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Which spots in code use a member, and which member: a method, constructor, operator, property,
/// field or event, as written where it's declared. Shared by the "calls" links and method flows,
/// so both count the same uses.
/// </summary>
internal static class UsedMembers
{
  /// <summary>Whether this syntax can name a member it uses.</summary>
  public static bool CanUseAMember(SyntaxNode node)
  {
    return node is SimpleNameSyntax
      or BaseObjectCreationExpressionSyntax
      or ElementAccessExpressionSyntax
      or ConstructorInitializerSyntax
      or BinaryExpressionSyntax
      or PrefixUnaryExpressionSyntax;
  }

  /// <summary>
  /// The member this syntax uses, as written where it's declared, or null when it uses no member a
  /// map can show (a local, a parameter, a type, a lambda, or something the compiler made).
  /// </summary>
  public static ISymbol? Of(SyntaxNode node, SemanticModel model)
  {
    ISymbol? symbol = model.GetSymbolInfo(node).Symbol;
    switch (symbol)
    {
      case IMethodSymbol method:
        return AsShowableMethod(method);
      case IPropertySymbol:
      case IFieldSymbol:
      case IEventSymbol:
        return IsShowable(symbol) ? symbol.OriginalDefinition : null;
      default:
        return null;
    }
  }

  private static ISymbol? AsShowableMethod(IMethodSymbol method)
  {
    IMethodSymbol definition = (method.ReducedFrom ?? method).OriginalDefinition;
    switch (definition.MethodKind)
    {
      case MethodKind.Ordinary:
      case MethodKind.Constructor:
      case MethodKind.UserDefinedOperator:
      case MethodKind.Conversion:
        return IsShowable(definition) ? definition : null;
      default:
        return null;
    }
  }

  private static bool IsShowable(ISymbol symbol)
  {
    return symbol.ContainingType is not null && !symbol.IsImplicitlyDeclared;
  }
}
