using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using VizArchitect.Domain.Common;

namespace VizArchitect.CodePort.Net;

/// <summary>
/// Member uses, calls with the lambdas passed to them, and local functions.
/// </summary>
internal sealed partial class StatementSteps
{
  // A call: what it's called on, the member it calls, then its arguments. Lambdas passed to it are
  // placed under it.
  private void AddCall(InvocationExpressionSyntax invocation, List<CodeStepInfo> into)
  {
    int callIndex = -1;
    switch (invocation.Expression)
    {
      case MemberAccessExpressionSyntax access:
        Walk(access.Expression, into);
        callIndex = AddUse(access.Name, into);
        break;
      case MemberBindingExpressionSyntax binding:
        callIndex = AddUse(binding.Name, into);
        break;
      case SimpleNameSyntax name:
        callIndex = AddUse(name, into);
        break;
      default:
        Walk(invocation.Expression, into);
        break;
    }

    AddArguments(invocation.ArgumentList, callIndex, into);
  }

  private void AddCreation(BaseObjectCreationExpressionSyntax creation, List<CodeStepInfo> into)
  {
    int callIndex = AddUse(creation, into);
    AddArguments(creation.ArgumentList, callIndex, into);
    if (creation.Initializer is not null)
    {
      Walk(creation.Initializer, into);
    }
  }

  private void AddArguments(ArgumentListSyntax? arguments, int callIndex, List<CodeStepInfo> into)
  {
    if (arguments is null)
    {
      return;
    }

    List<CodeStepInfo> passed = new List<CodeStepInfo>();
    foreach (ArgumentSyntax argument in arguments.Arguments)
    {
      if (argument.Expression is AnonymousFunctionExpressionSyntax lambda)
      {
        Walk(lambda, passed);
      }
      else
      {
        Walk(argument, into);
      }
    }

    if (passed.Count == 0)
    {
      return;
    }

    if (callIndex < 0 || into[callIndex].Kind != FlowNodeKind.MemberUse)
    {
      into.AddRange(passed);
      return;
    }

    into[callIndex] = into[callIndex] with { Branches = new[] { new CodeBranchInfo(null, passed) } };
  }

  // Notes the use of a member and gives its place in the list, or -1 when no step was added for it
  // (a hidden helper's steps are put in line instead).
  private int AddUse(SyntaxNode node, List<CodeStepInfo> into)
  {
    SemanticModel model = ModelOf(node);
    if (model.GetSymbolInfo(node).Symbol is IMethodSymbol { MethodKind: MethodKind.LocalFunction } localFunction)
    {
      return AddLocalFunction(node, localFunction, into);
    }

    ISymbol? member = UsedMembers.Of(node, model);
    if (member is null)
    {
      return -1;
    }

    if (IsHiddenHere(member))
    {
      helpers.Inline(member, body => Walk(body, into));
      return -1;
    }

    CodeTargetInfo? target = targets.Locate(member);
    if (target is null)
    {
      return -1;
    }

    into.Add(new CodeStepInfo(string.Empty, FlowNodeKind.MemberUse, target, null, null, LineOf(node), NoBranches));
    return into.Count - 1;
  }

  // A local function is read where it's called, as an inner function holding its steps.
  private int AddLocalFunction(SyntaxNode call, IMethodSymbol localFunction, List<CodeStepInfo> into)
  {
    List<CodeStepInfo> steps = new List<CodeStepInfo>();
    bool entered = false;
    helpers.Inline(localFunction.OriginalDefinition, body =>
    {
      entered = true;
      Walk(body, steps);
    });

    if (!entered)
    {
      return -1;
    }

    into.Add(InnerFunction(call, InnerFunctions.NameOf(localFunction), steps));
    return into.Count - 1;
  }

  private static CodeStepInfo InnerFunction(SyntaxNode node, string name, IReadOnlyList<CodeStepInfo> steps)
  {
    CodeBranchInfo body = new CodeBranchInfo(null, steps);
    return new CodeStepInfo(string.Empty, FlowNodeKind.InnerFunction, null, null, name, LineOf(node), new[] { body });
  }
}
