using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Finds what each public type is built on, as written in its base list: a class's base class and
/// an interface's base interfaces "inherit"; a class's or struct's interfaces "implement".
/// </summary>
internal sealed class InheritanceFinder
{
  private readonly Compilation compilation;
  private readonly TargetResolver targets;

  public InheritanceFinder(Compilation compilation, TargetResolver targets)
  {
    this.compilation = compilation;
    this.targets = targets;
  }

  /// <summary>
  /// The "inherits" and "implements" links that start at these types.
  /// </summary>
  public IReadOnlyList<CodeLinkInfo> Find(IEnumerable<INamedTypeSymbol> shownTypes)
  {
    List<CodeLinkInfo> links = new List<CodeLinkInfo>();
    foreach (INamedTypeSymbol type in shownTypes.Where(HasBaseList))
    {
      foreach (INamedTypeSymbol baseType in BaseTypesWritten(type))
      {
        CodeLinkInfo? link = LinkTo(type, baseType);
        if (link is not null)
        {
          links.Add(link);
        }
      }
    }

    return links.Distinct().ToList();
  }

  private static bool HasBaseList(INamedTypeSymbol type)
  {
    return type.TypeKind is TypeKind.Class or TypeKind.Struct or TypeKind.Interface;
  }

  private CodeLinkInfo? LinkTo(INamedTypeSymbol type, INamedTypeSymbol baseType)
  {
    if (targets.IsInThisProject(baseType) && !Visibility.IsShown(baseType))
    {
      return null;
    }

    CodeTargetInfo? target = targets.Locate(baseType);
    if (target is null)
    {
      return null;
    }

    CodeLinkKind kind = KindOf(type, baseType);
    return new CodeLinkInfo(kind, CodeKeys.Of(type), target);
  }

  private static CodeLinkKind KindOf(INamedTypeSymbol type, INamedTypeSymbol baseType)
  {
    if (type.TypeKind != TypeKind.Interface && baseType.TypeKind == TypeKind.Interface)
    {
      return CodeLinkKind.Implements;
    }

    return CodeLinkKind.Inherits;
  }

  private IEnumerable<INamedTypeSymbol> BaseTypesWritten(INamedTypeSymbol type)
  {
    foreach (SyntaxReference reference in type.DeclaringSyntaxReferences)
    {
      if (reference.GetSyntax() is not TypeDeclarationSyntax declaration || declaration.BaseList is null)
      {
        continue;
      }

      SemanticModel model = compilation.GetSemanticModel(declaration.SyntaxTree);
      foreach (BaseTypeSyntax baseType in declaration.BaseList.Types)
      {
        if (model.GetTypeInfo(baseType.Type).Type is INamedTypeSymbol named)
        {
          yield return named.OriginalDefinition;
        }
      }
    }
  }
}
