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
internal sealed class StatementSteps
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

  private static CodeStepInfo Decision(SyntaxNode node, string text, IReadOnlyList<CodeBranchInfo> branches)
  {
    return new CodeStepInfo(string.Empty, FlowNodeKind.Decision, null, text, null, LineOf(node), branches);
  }

  // The code as written, on one line.
  private static string TextOf(SyntaxNode node)
  {
    return string.Join(" ", node.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
  }

  private void AddUse(SyntaxNode node, List<CodeStepInfo> into)
  {
    ISymbol? member = UsedMembers.Of(node, ModelOf(node));
    if (member is null)
    {
      return;
    }

    if (IsHiddenHere(member))
    {
      helpers.Inline(member, body => Walk(body, into));
      return;
    }

    CodeTargetInfo? target = targets.Locate(member);
    if (target is null)
    {
      return;
    }

    into.Add(new CodeStepInfo(string.Empty, FlowNodeKind.MemberUse, target, null, null, LineOf(node), NoBranches));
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
