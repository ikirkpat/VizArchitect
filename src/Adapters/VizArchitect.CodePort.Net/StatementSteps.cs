using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Walks a member's code in the order it's written and notes its steps: each use of a member the
/// map shows, or of a member in another project or a package, and its decisions, loops, try blocks
/// and exits. A hidden helper's steps are put in line where it's called. Steps are made without keys;
/// <see cref="FlowStepKeys"/> fills them in.
/// </summary>
internal sealed partial class StatementSteps
{
  private static readonly IReadOnlyList<CodeBranchInfo> NoBranches = Array.Empty<CodeBranchInfo>();

  private readonly Compilation compilation;
  private readonly TargetResolver targets;
  private readonly Dictionary<SyntaxTree, SemanticModel> models = new Dictionary<SyntaxTree, SemanticModel>();
  private readonly HelperInliner helpers = new HelperInliner();

  public StatementSteps(Compilation compilation, TargetResolver targets)
  {
    this.compilation = compilation;
    this.targets = targets;
  }

  /// <summary>The steps of a member's code, in the order they're written.</summary>
  public IReadOnlyList<CodeStepInfo> StepsOf(SyntaxNode body)
  {
    List<CodeStepInfo> steps = new List<CodeStepInfo>();
    Walk(body, steps);
    return steps;
  }

  private void Walk(SyntaxNode node, List<CodeStepInfo> into)
  {
    switch (node)
    {
      case IfStatementSyntax ifStatement:
        AddIfChain(ifStatement, into);
        return;
      case SwitchStatementSyntax switchStatement:
        AddSwitch(switchStatement, into);
        return;
      case SwitchExpressionSyntax switchExpression:
        AddSwitch(switchExpression, into);
        return;
      case ConditionalExpressionSyntax conditional:
        AddConditional(conditional, into);
        return;
      case ConditionalAccessExpressionSyntax access:
        AddNullCheck(access, access.Expression, access.WhenNotNull, FlowLabels.NotNullSuffix, into);
        return;
      case BinaryExpressionSyntax coalesce when coalesce.IsKind(SyntaxKind.CoalesceExpression):
        AddNullCheck(coalesce, coalesce.Left, coalesce.Right, FlowLabels.NullSuffix, into);
        return;
      case AssignmentExpressionSyntax coalesce when coalesce.IsKind(SyntaxKind.CoalesceAssignmentExpression):
        AddNullCheck(coalesce, coalesce.Left, coalesce.Right, FlowLabels.NullSuffix, into);
        return;
      case ForStatementSyntax forLoop:
        AddFor(forLoop, into);
        return;
      case CommonForEachStatementSyntax forEachLoop:
        Walk(forEachLoop.Expression, into);
        into.Add(Loop(forEachLoop, HeaderOf(forEachLoop), StepsIn(forEachLoop.Statement)));
        return;
      case WhileStatementSyntax whileLoop:
        into.Add(Loop(whileLoop, TextOf(whileLoop.Condition), StepsIn(new SyntaxNode[] { whileLoop.Condition, whileLoop.Statement })));
        return;
      case DoStatementSyntax doLoop:
        into.Add(Loop(doLoop, TextOf(doLoop.Condition), StepsIn(new SyntaxNode[] { doLoop.Statement, doLoop.Condition })));
        return;
      case TryStatementSyntax tryStatement:
        AddTry(tryStatement, into);
        return;
      case ReturnStatementSyntax returnStatement:
        AddExit(returnStatement, returnStatement.Expression, FlowLabels.Return, into);
        return;
      case ThrowStatementSyntax throwStatement:
        AddExit(throwStatement, throwStatement.Expression, FlowLabels.Throw, into);
        return;
      case ThrowExpressionSyntax throwExpression:
        AddExit(throwExpression, throwExpression.Expression, FlowLabels.Throw, into);
        return;
      case BreakStatementSyntax breakStatement:
        AddExit(breakStatement, null, FlowLabels.Break, into);
        return;
      case InvocationExpressionSyntax invocation:
        AddCall(invocation, into);
        return;
      case BaseObjectCreationExpressionSyntax creation:
        AddCreation(creation, into);
        return;
      case AnonymousFunctionExpressionSyntax lambda:
        into.Add(InnerFunction(lambda, InnerFunctions.NameOf(lambda, ModelOf(lambda)), StepsIn(lambda.Body)));
        return;
      case QueryExpressionSyntax query:
        into.Add(InnerFunction(query, InnerFunctions.NameOf(query, ModelOf(query)), StepsIn(query.ChildNodes())));
        return;
      case LocalFunctionStatementSyntax:
        // Read where it's called, not where it's written.
        return;
    }

    if (UsedMembers.CanUseAMember(node))
    {
      AddUse(node, into);
    }

    foreach (SyntaxNode child in node.ChildNodes())
    {
      Walk(child, into);
    }
  }

  private List<CodeStepInfo> StepsIn(SyntaxNode? node)
  {
    List<CodeStepInfo> steps = new List<CodeStepInfo>();
    if (node is not null)
    {
      Walk(node, steps);
    }

    return steps;
  }

  private List<CodeStepInfo> StepsIn(IEnumerable<SyntaxNode> nodes)
  {
    List<CodeStepInfo> steps = new List<CodeStepInfo>();
    foreach (SyntaxNode node in nodes)
    {
      Walk(node, steps);
    }

    return steps;
  }

  // The code as written, on one line.
  private static string TextOf(SyntaxNode node)
  {
    return string.Join(" ", node.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
  }

  private bool IsHiddenHere(ISymbol symbol)
  {
    return targets.IsInThisProject(symbol) && !Visibility.IsShown(symbol);
  }

  private SemanticModel ModelOf(SyntaxNode node)
  {
    if (!models.TryGetValue(node.SyntaxTree, out SemanticModel? model))
    {
      model = compilation.GetSemanticModel(node.SyntaxTree);
      models[node.SyntaxTree] = model;
    }

    return model;
  }

  private static int LineOf(SyntaxNode node)
  {
    return node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
  }
}
