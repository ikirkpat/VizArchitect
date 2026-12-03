using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Finds the code written for a member: a method's, constructor's, operator's or local function's
/// body, or a property's or indexer's accessor bodies.
/// </summary>
internal static class MemberCode
{
  /// <summary>The member's code, or null when it has none (an abstract member or an auto-property).</summary>
  public static SyntaxNode? BodyOf(ISymbol member)
  {
    foreach (SyntaxReference reference in member.DeclaringSyntaxReferences)
    {
      SyntaxNode? body = BodyOf(reference.GetSyntax());
      if (body is not null)
      {
        return body;
      }
    }

    return null;
  }

  private static SyntaxNode? BodyOf(SyntaxNode declaration)
  {
    switch (declaration)
    {
      case BaseMethodDeclarationSyntax method:
        return (SyntaxNode?)method.Body ?? method.ExpressionBody;
      case LocalFunctionStatementSyntax localFunction:
        return (SyntaxNode?)localFunction.Body ?? localFunction.ExpressionBody;
      case BasePropertyDeclarationSyntax property:
        return AccessorCodeOf(property);
      default:
        return null;
    }
  }

  // A property's expression body, or its accessors when at least one has a body.
  private static SyntaxNode? AccessorCodeOf(BasePropertyDeclarationSyntax property)
  {
    if (property is PropertyDeclarationSyntax { ExpressionBody: not null } expressionProperty)
    {
      return expressionProperty.ExpressionBody;
    }

    if (property is IndexerDeclarationSyntax { ExpressionBody: not null } expressionIndexer)
    {
      return expressionIndexer.ExpressionBody;
    }

    AccessorListSyntax? accessors = property.AccessorList;
    bool hasCode = accessors is not null
      && accessors.Accessors.Any(accessor => accessor.Body is not null || accessor.ExpressionBody is not null);

    return hasCode ? accessors : null;
  }
}
