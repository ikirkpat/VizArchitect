using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Finds the members each public member uses: methods, constructors, operators, properties,
/// fields and events. Uses of hidden members of the same project are followed through, so what a
/// hidden member uses is credited to every public member that reaches it.
/// </summary>
internal sealed class CallFinder
{
  private readonly Compilation compilation;
  private readonly TargetResolver targets;
  private readonly Dictionary<ISymbol, IReadOnlyList<ISymbol>> usesByMember =
    new Dictionary<ISymbol, IReadOnlyList<ISymbol>>(SymbolEqualityComparer.Default);

  public CallFinder(Compilation compilation, TargetResolver targets)
  {
    this.compilation = compilation;
    this.targets = targets;
  }

  /// <summary>
  /// The "calls" links that start at the shown members of these types.
  /// </summary>
  public IReadOnlyList<CodeLinkInfo> Find(IEnumerable<INamedTypeSymbol> shownTypes)
  {
    List<CodeLinkInfo> links = new List<CodeLinkInfo>();
    foreach (INamedTypeSymbol type in shownTypes)
    {
      IEnumerable<ISymbol> members = type.GetMembers()
        .Where(member => member is not INamedTypeSymbol)
        .Where(Visibility.IsShown);

      foreach (ISymbol member in members)
      {
        links.AddRange(LinksFrom(member));
      }
    }

    return links;
  }

  private IEnumerable<CodeLinkInfo> LinksFrom(ISymbol source)
  {
    HashSet<ISymbol> reached = ReachedFrom(source);
    foreach (ISymbol target in reached)
    {
      CodeTargetInfo? targetInfo = targets.Locate(target);
      if (targetInfo is not null)
      {
        yield return new CodeLinkInfo(CodeLinkKind.Calls, CodeKeys.Of(source), targetInfo);
      }
    }
  }

  // Everything the source uses, going through hidden members of this project instead of stopping
  // at them. Each hidden member is visited once, so hidden members calling each other end.
  private HashSet<ISymbol> ReachedFrom(ISymbol source)
  {
    HashSet<ISymbol> reached = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
    HashSet<ISymbol> visited = new HashSet<ISymbol>(SymbolEqualityComparer.Default) { source };
    Stack<ISymbol> toVisit = new Stack<ISymbol>();
    toVisit.Push(source);

    while (toVisit.Count > 0)
    {
      ISymbol member = toVisit.Pop();
      foreach (ISymbol used in UsesOf(member))
      {
        if (IsHiddenHere(used))
        {
          if (visited.Add(used))
          {
            toVisit.Push(used);
          }

          continue;
        }

        reached.Add(used);
      }
    }

    return reached;
  }

  private bool IsHiddenHere(ISymbol symbol)
  {
    return targets.IsInThisProject(symbol) && !Visibility.IsShown(symbol);
  }

  private IReadOnlyList<ISymbol> UsesOf(ISymbol member)
  {
    if (usesByMember.TryGetValue(member, out IReadOnlyList<ISymbol>? uses))
    {
      return uses;
    }

    List<ISymbol> found = new List<ISymbol>();
    foreach (SyntaxReference reference in member.DeclaringSyntaxReferences)
    {
      SyntaxNode declaration = reference.GetSyntax();
      SemanticModel model = compilation.GetSemanticModel(declaration.SyntaxTree);
      found.AddRange(UsesIn(declaration, model));
    }

    usesByMember[member] = found;
    return found;
  }

  private static IEnumerable<ISymbol> UsesIn(SyntaxNode declaration, SemanticModel model)
  {
    foreach (SyntaxNode node in declaration.DescendantNodes())
    {
      if (!CanUseAMember(node))
      {
        continue;
      }

      ISymbol? symbol = model.GetSymbolInfo(node).Symbol;
      ISymbol? member = AsMember(symbol);
      if (member is not null)
      {
        yield return member;
      }
    }
  }

  private static bool CanUseAMember(SyntaxNode node)
  {
    return node is SimpleNameSyntax
      or BaseObjectCreationExpressionSyntax
      or ElementAccessExpressionSyntax
      or ConstructorInitializerSyntax
      or BinaryExpressionSyntax
      or PrefixUnaryExpressionSyntax;
  }

  // The member a symbol names, as written where it's declared, or null when it isn't a member a
  // map can show (a local, a parameter, a type, a lambda, or something the compiler made).
  private static ISymbol? AsMember(ISymbol? symbol)
  {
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
