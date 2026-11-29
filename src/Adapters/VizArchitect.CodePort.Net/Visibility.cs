using Microsoft.CodeAnalysis;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Which symbols the map shows: public ones whose holding types are public too, written in the code
/// rather than made by the compiler.
/// </summary>
internal static class Visibility
{
  /// <summary>Whether the symbol is shown on the map.</summary>
  public static bool IsShown(ISymbol symbol)
  {
    if (symbol.IsImplicitlyDeclared)
    {
      return false;
    }

    if (symbol is IMethodSymbol method && IsAccessor(method))
    {
      return false;
    }

    return IsPublicAllTheWayOut(symbol);
  }

  /// <summary>Whether the symbol and every type holding it are public.</summary>
  public static bool IsPublicAllTheWayOut(ISymbol symbol)
  {
    ISymbol? current = symbol;
    while (current is not null && current is not INamespaceSymbol)
    {
      if (current.DeclaredAccessibility != Accessibility.Public)
      {
        return false;
      }

      current = current.ContainingType;
    }

    return true;
  }

  private static bool IsAccessor(IMethodSymbol method)
  {
    switch (method.MethodKind)
    {
      case MethodKind.PropertyGet:
      case MethodKind.PropertySet:
      case MethodKind.EventAdd:
      case MethodKind.EventRemove:
      case MethodKind.EventRaise:
        return true;
      default:
        return false;
    }
  }
}
