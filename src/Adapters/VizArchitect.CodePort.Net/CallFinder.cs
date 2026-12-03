using Microsoft.CodeAnalysis;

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
      if (!UsedMembers.CanUseAMember(node))
      {
        continue;
      }

      ISymbol? member = UsedMembers.Of(node, model);
      if (member is not null)
      {
        yield return member;
      }
    }
  }
}
