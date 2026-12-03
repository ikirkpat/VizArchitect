using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Names the inner functions of a method flow (lambdas, local functions and query expressions)
/// after the member that declares them: <c>Place › lambda 1</c>, <c>Place › Measure</c>,
/// <c>Place › query 1</c>. Lambdas and queries are counted in the order they're written in that
/// member, so the same code gives the same names.
/// </summary>
internal static class InnerFunctions
{
  /// <summary>Joins the declaring member's name and the inner function's own.</summary>
  public const string Separator = " › ";

  /// <summary>What a lambda or anonymous method is called, before its number.</summary>
  public const string Lambda = "lambda";

  /// <summary>What a query expression is called, before its number.</summary>
  public const string Query = "query";

  /// <summary>The name of a lambda or anonymous method.</summary>
  public static string NameOf(AnonymousFunctionExpressionSyntax lambda, SemanticModel model)
  {
    return Numbered(lambda, Lambda, model);
  }

  /// <summary>The name of a query expression.</summary>
  public static string NameOf(QueryExpressionSyntax query, SemanticModel model)
  {
    return Numbered(query, Query, model);
  }

  /// <summary>The name of a local function.</summary>
  public static string NameOf(IMethodSymbol localFunction)
  {
    ISymbol declaring = DeclaringMemberOf(localFunction);
    return MemberNameOf(declaring) + Separator + localFunction.Name;
  }

  private static string Numbered<T>(T node, string kind, SemanticModel model)
    where T : SyntaxNode
  {
    ISymbol? enclosing = model.GetEnclosingSymbol(node.SpanStart);
    if (enclosing is null)
    {
      return kind;
    }

    ISymbol declaring = DeclaringMemberOf(enclosing);
    int number = NumberOf(node, declaring);
    return MemberNameOf(declaring) + Separator + kind + " " + number.ToString(CultureInfo.InvariantCulture);
  }

  // The 1-based place of the node among the nodes of its kind in the declaring member's code.
  private static int NumberOf<T>(T node, ISymbol declaring)
    where T : SyntaxNode
  {
    foreach (SyntaxReference reference in declaring.DeclaringSyntaxReferences)
    {
      SyntaxNode declaration = reference.GetSyntax();
      if (declaration.SyntaxTree != node.SyntaxTree || !declaration.Span.Contains(node.Span))
      {
        continue;
      }

      List<T> written = declaration.DescendantNodes().OfType<T>().ToList();
      return written.IndexOf(node) + 1;
    }

    return 1;
  }

  // The member an inner function is written in, past any lambdas or local functions holding it.
  private static ISymbol DeclaringMemberOf(ISymbol symbol)
  {
    ISymbol current = symbol;
    while (current is IMethodSymbol { MethodKind: MethodKind.AnonymousFunction or MethodKind.LocalFunction }
      && current.ContainingSymbol is not null)
    {
      current = current.ContainingSymbol;
    }

    return current;
  }

  private static string MemberNameOf(ISymbol member)
  {
    switch (member)
    {
      case IMethodSymbol { AssociatedSymbol: not null } accessor:
        return accessor.AssociatedSymbol.Name;
      case IMethodSymbol { MethodKind: MethodKind.Constructor or MethodKind.StaticConstructor } constructor:
        return constructor.ContainingType.Name;
      case IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator or MethodKind.Conversion } method:
        return NodeNames.Of(method);
      default:
        return member.Name;
    }
  }
}
