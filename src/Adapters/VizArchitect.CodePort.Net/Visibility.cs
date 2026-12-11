using Microsoft.CodeAnalysis;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Which symbols the map shows: public or internal ones whose holding types are public or internal
/// too, written in the code rather than made by the compiler. Internal code is shown just as public
/// code is for now; the two are named apart so internal code can be told apart later.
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

    return IsShownAllTheWayOut(symbol);
  }

  // Whether the symbol and every type holding it are public or internal.
  private static bool IsShownAllTheWayOut(ISymbol symbol)
  {
    ISymbol? current = symbol;
    while (current is not null && current is not INamespaceSymbol)
    {
      if (!IsShownAccessibility(current.DeclaredAccessibility))
      {
        return false;
      }

      current = current.ContainingType;
    }

    return true;
  }

  private static bool IsShownAccessibility(Accessibility accessibility)
  {
    switch (accessibility)
    {
      case Accessibility.Public:
        return true;
      case Accessibility.Internal:
        return true;
      default:
        return false;
    }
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
