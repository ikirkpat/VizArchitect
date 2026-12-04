using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Decisions: if chains, switches, <c>?:</c>, <c>?.</c>, <c>??</c> and <c>??=</c>.
/// </summary>
internal sealed partial class StatementSteps
{
  // One decision for a whole if … else if … else chain. The conditions are read before it, since
  // they're worked out to pick a branch.
  private void AddIfChain(IfStatementSyntax first, List<CodeStepInfo> into)
  {
    List<CodeBranchInfo> branches = new List<CodeBranchInfo>();
    IfStatementSyntax? current = first;
    while (current is not null)
    {
      Walk(current.Condition, into);
      branches.Add(new CodeBranchInfo(TextOf(current.Condition), StepsIn(current.Statement)));

      StatementSyntax? elseStatement = current.Else?.Statement;
      current = elseStatement as IfStatementSyntax;
      if (current is null && elseStatement is not null)
      {
        branches.Add(new CodeBranchInfo(FlowLabels.Else, StepsIn(elseStatement)));
      }
    }

    into.Add(Decision(first, TextOf(first.Condition), branches));
  }

  private void AddSwitch(SwitchStatementSyntax switchStatement, List<CodeStepInfo> into)
  {
    Walk(switchStatement.Expression, into);
    List<CodeBranchInfo> branches = switchStatement.Sections
      .Select(section => new CodeBranchInfo(LabelOf(section), StepsIn(StatementsOf(section))))
      .ToList();

    into.Add(Decision(switchStatement, TextOf(switchStatement.Expression), branches));
  }

  private void AddSwitch(SwitchExpressionSyntax switchExpression, List<CodeStepInfo> into)
  {
    Walk(switchExpression.GoverningExpression, into);
    List<CodeBranchInfo> branches = new List<CodeBranchInfo>();
    foreach (SwitchExpressionArmSyntax arm in switchExpression.Arms)
    {
      List<CodeStepInfo> steps = StepsIn(arm.WhenClause);
      Walk(arm.Expression, steps);
      branches.Add(new CodeBranchInfo(LabelOf(arm), steps));
    }

    into.Add(Decision(switchExpression, TextOf(switchExpression.GoverningExpression), branches));
  }

  private void AddConditional(ConditionalExpressionSyntax conditional, List<CodeStepInfo> into)
  {
    Walk(conditional.Condition, into);
    string condition = TextOf(conditional.Condition);
    CodeBranchInfo whenTrue = new CodeBranchInfo(condition, StepsIn(conditional.WhenTrue));
    CodeBranchInfo whenFalse = new CodeBranchInfo(FlowLabels.Else, StepsIn(conditional.WhenFalse));
    into.Add(Decision(conditional, condition, new[] { whenTrue, whenFalse }));
  }

  // A ?. , ?? or ??= : the value is read first, then the rest runs only when it's (not) null.
  private void AddNullCheck(SyntaxNode node, SyntaxNode value, SyntaxNode rest, string suffix, List<CodeStepInfo> into)
  {
    Walk(value, into);
    string condition = TextOf(value) + suffix;
    CodeBranchInfo branch = new CodeBranchInfo(condition, StepsIn(rest));
    into.Add(Decision(node, condition, new[] { branch }));
  }

  // A section's statements, without the break that ends it: that break only leaves the switch.
  private static IEnumerable<StatementSyntax> StatementsOf(SwitchSectionSyntax section)
  {
    SyntaxList<StatementSyntax> statements = section.Statements;
    if (statements.Count > 0 && statements[^1] is BreakStatementSyntax)
    {
      return statements.Take(statements.Count - 1);
    }

    return statements;
  }

  private static string LabelOf(SwitchSectionSyntax section)
  {
    IEnumerable<string> labels = section.Labels.Select(label => TextOf(label).TrimEnd(FlowLabels.LabelEnd).TrimEnd());
    return string.Join(FlowLabels.LabelSeparator, labels);
  }

  private static string LabelOf(SwitchExpressionArmSyntax arm)
  {
    if (arm.Pattern is DiscardPatternSyntax && arm.WhenClause is null)
    {
      return FlowLabels.Default;
    }

    string label = FlowLabels.CasePrefix + TextOf(arm.Pattern);
    return arm.WhenClause is null ? label : label + " " + TextOf(arm.WhenClause);
  }

  private static CodeStepInfo Decision(SyntaxNode node, string text, IReadOnlyList<CodeBranchInfo> branches)
  {
    return new CodeStepInfo(string.Empty, FlowNodeKind.Decision, null, text, null, LineOf(node), branches);
  }
}
