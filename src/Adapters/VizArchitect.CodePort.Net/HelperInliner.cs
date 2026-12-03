using Microsoft.CodeAnalysis;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Puts what a hidden helper of the project does in line, where it's called, as if written there.
/// A helper already being put in line further up the same path is skipped, so helpers calling
/// themselves or each other end.
/// </summary>
internal sealed class HelperInliner
{
  private readonly HashSet<ISymbol> onPath = new HashSet<ISymbol>(SymbolEqualityComparer.Default);

  /// <summary>
  /// Walks the helper's code with <paramref name="walk"/>, unless it has none or is already on the
  /// path.
  /// </summary>
  public void Inline(ISymbol helper, Action<SyntaxNode> walk)
  {
    SyntaxNode? body = MemberCode.BodyOf(helper);
    if (body is null || !onPath.Add(helper))
    {
      return;
    }

    try
    {
      walk(body);
    }
    finally
    {
      onPath.Remove(helper);
    }
  }
}
