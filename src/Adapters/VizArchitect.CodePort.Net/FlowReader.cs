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
  /// <param name="shownTypes">The project's shown types.</param>
  /// <param name="progress">Told each shown member as it's reached, with code or not.</param>
  public IReadOnlyList<CodeFlowInfo> FlowsOf(IEnumerable<INamedTypeSymbol> shownTypes, ReadProgress progress)
  {
    List<CodeFlowInfo> flows = new List<CodeFlowInfo>();
    foreach (INamedTypeSymbol type in shownTypes)
    {
      foreach (ISymbol member in SymbolReader.ShownMembersOf(type))
      {
        progress.Reached(member);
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

  // The code of a method, operator, or property or indexer with accessor bodies (as one flow); null
  // for constructors, fields, events, auto-properties and members with no code.
  private static SyntaxNode? BodyOf(ISymbol member)
  {
    bool hasFlow = member switch
    {
      IMethodSymbol method => method.MethodKind is MethodKind.Ordinary or MethodKind.UserDefinedOperator or MethodKind.Conversion,
      IPropertySymbol => true,
      _ => false,
    };

    if (!hasFlow)
    {
      return null;
    }

    return MemberCode.BodyOf(member);
  }
}
