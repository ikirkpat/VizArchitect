using Microsoft.CodeAnalysis;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Reads the method flow of every shown member with code: what it does, step by step in the order
/// it's written.
/// </summary>
internal sealed class FlowReader
{
  private readonly StatementSteps steps;

  public FlowReader(Compilation compilation, TargetResolver targets)
  {
    steps = new StatementSteps(compilation, targets);
  }

  /// <summary>The flows of the shown members of these types that have code.</summary>
  public IReadOnlyList<CodeFlowInfo> FlowsOf(IEnumerable<INamedTypeSymbol> shownTypes)
  {
    List<CodeFlowInfo> flows = new List<CodeFlowInfo>();
    foreach (INamedTypeSymbol type in shownTypes)
    {
      IEnumerable<ISymbol> members = type.GetMembers()
        .Where(member => member is not INamedTypeSymbol)
        .Where(Visibility.IsShown);

      foreach (ISymbol member in members)
      {
        SyntaxNode? body = BodyOf(member);
        if (body is not null)
        {
          IReadOnlyList<CodeStepInfo> found = steps.StepsOf(body);
          flows.Add(new CodeFlowInfo(CodeKeys.Of(member), FlowStepKeys.Assign(found)));
        }
      }
    }

    return flows;
  }

  // The code of a method, or null when it has none.
  private static SyntaxNode? BodyOf(ISymbol member)
  {
    if (member is not IMethodSymbol { MethodKind: MethodKind.Ordinary })
    {
      return null;
    }

    return MemberCode.BodyOf(member);
  }
}
