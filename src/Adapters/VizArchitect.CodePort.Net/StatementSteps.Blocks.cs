using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Loops, try blocks and exits.
/// </summary>
internal sealed partial class StatementSteps
{
  // The set-up runs once, before the loop; the condition, body and step run each time round.
  private void AddFor(ForStatementSyntax forLoop, List<CodeStepInfo> into)
  {
    if (forLoop.Declaration is not null)
    {
      Walk(forLoop.Declaration, into);
    }

    foreach (ExpressionSyntax initializer in forLoop.Initializers)
    {
      Walk(initializer, into);
    }

    List<SyntaxNode> repeated = new List<SyntaxNode>();
    if (forLoop.Condition is not null)
    {
      repeated.Add(forLoop.Condition);
    }

    repeated.Add(forLoop.Statement);
    repeated.AddRange(forLoop.Incrementors);
    string text = forLoop.Condition is null ? FlowLabels.Forever : TextOf(forLoop.Condition);
    into.Add(Loop(forLoop, text, StepsIn(repeated)));
  }

  // One try block, with the normal path, each catch and the finally as its branches.
  private void AddTry(TryStatementSyntax tryStatement, List<CodeStepInfo> into)
  {
    List<CodeBranchInfo> branches = new List<CodeBranchInfo>
    {
      new CodeBranchInfo(FlowLabels.Try, StepsIn(tryStatement.Block)),
    };

    foreach (CatchClauseSyntax catchClause in tryStatement.Catches)
    {
      List<CodeStepInfo> steps = StepsIn(catchClause.Filter);
      Walk(catchClause.Block, steps);
      branches.Add(new CodeBranchInfo(LabelOf(catchClause), steps));
    }

    if (tryStatement.Finally is not null)
    {
      branches.Add(new CodeBranchInfo(FlowLabels.Finally, StepsIn(tryStatement.Finally.Block)));
    }

    into.Add(new CodeStepInfo(string.Empty, FlowNodeKind.TryBlock, null, FlowLabels.Try, null, LineOf(tryStatement), branches));
  }

  // What's handed back or thrown is worked out before the member leaves.
  private void AddExit(SyntaxNode node, SyntaxNode? value, string keyword, List<CodeStepInfo> into)
  {
    if (value is not null)
    {
      Walk(value, into);
    }

    into.Add(new CodeStepInfo(string.Empty, FlowNodeKind.Exit, null, keyword, null, LineOf(node), NoBranches));
  }

  private static string LabelOf(CatchClauseSyntax catchClause)
  {
    string label = FlowLabels.Catch;
    if (catchClause.Declaration is not null)
    {
      label += " " + TextOf(catchClause.Declaration);
    }

    if (catchClause.Filter is not null)
    {
      label += " " + TextOf(catchClause.Filter);
    }

    return label;
  }

  // A foreach's header as written, such as "string sku in skus".
  private static string HeaderOf(CommonForEachStatementSyntax forEachLoop)
  {
    string variable = forEachLoop switch
    {
      ForEachStatementSyntax single => TextOf(single.Type) + " " + single.Identifier.Text,
      ForEachVariableStatementSyntax several => TextOf(several.Variable),
      _ => string.Empty,
    };

    return variable + FlowLabels.InSeparator + TextOf(forEachLoop.Expression);
  }

  private static CodeStepInfo Loop(SyntaxNode node, string text, IReadOnlyList<CodeStepInfo> body)
  {
    CodeBranchInfo branch = new CodeBranchInfo(null, body);
    return new CodeStepInfo(string.Empty, FlowNodeKind.Loop, null, text, null, LineOf(node), new[] { branch });
  }
}
