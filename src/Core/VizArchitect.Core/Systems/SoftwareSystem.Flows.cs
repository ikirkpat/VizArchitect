using VizArchitect.Core.Planning;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// The method flows part of the system: what each member with code does, step by step, as read
/// from its code and saved on its code node. A plan can add, change, move and remove steps; those
/// changes are only ever made on a plan's shown copy, and a planned step has no line.
/// </summary>
public sealed partial class SoftwareSystem
{
  /// <summary>Why a flow step can't be found: {0} is its key.</summary>
  public const string NoSuchFlowStepReasonFormat = "There's no step \"{0}\" in this flow.";

  /// <summary>Why a step can't go in a branch a step doesn't have: {0} is the step's key, {1} the branch.</summary>
  public const string NoSuchFlowBranchReasonFormat = "The step \"{0}\" has no branch {1}.";

  /// <summary>Why a step can't take a key already used in its flow: {0} is the key.</summary>
  public const string FlowStepKeyTakenReasonFormat = "There's already a step \"{0}\" in this flow.";

  /// <summary>Why a step's kind can't change.</summary>
  public const string FlowStepKindFixedReason = "A step's kind can't change; remove it and add another.";

  /// <summary>Why a step can't be moved into itself or a step inside it.</summary>
  public const string MoveStepInsideItselfReason = "A step can't go inside itself.";

  /// <summary>The label of a planned decision's other branch.</summary>
  public const string ElseBranchLabel = "else";

  /// <summary>The label of a planned try block's normal path.</summary>
  public const string TryBranchLabel = "try";

  private static readonly IReadOnlyList<FlowStep> NoSteps = Array.Empty<FlowStep>();

  /// <summary>
  /// The method flow of a member of a build unit's code or a package; null when there's no such
  /// member, or it has no flow.
  /// </summary>
  public MethodFlow? FlowOf(CodeOwner owner, CodeKey member)
  {
    CodeNode? node = CodeNodeOf(owner, member);
    return node?.Flow;
  }

  /// <summary>
  /// The step with this key in a member's flow, at any depth; null when there's no such step.
  /// </summary>
  public FlowStep? FlowStepOf(CodeOwner owner, CodeKey member, string key)
  {
    MethodFlow? flow = FlowOf(owner, member);
    return flow is null ? null : FindStep(flow.Steps, key);
  }

  /// <summary>
  /// Where the step with this key is in a member's flow; null when there's no such step.
  /// </summary>
  public FlowStepPlace? PlaceOfFlowStep(CodeOwner owner, CodeKey member, string key)
  {
    MethodFlow? flow = FlowOf(owner, member);
    return flow is null ? null : PlaceIn(flow.Steps, null, 0, key);
  }

  /// <summary>
  /// Adds a step that isn't written yet to a member's flow. A member with no flow yet, such as one
  /// a plan adds, gets one. A decision gets a branch for its condition and an else branch; a loop,
  /// try block or inner function gets one empty branch.
  /// </summary>
  /// <param name="owner">The build unit or package holding the member.</param>
  /// <param name="member">The member's key.</param>
  /// <param name="key">The step's key, unique in the flow.</param>
  /// <param name="kind">What kind of step it is.</param>
  /// <param name="uses">For a member use, the member it uses; otherwise null.</param>
  /// <param name="text">A decision's or loop's condition, or an exit's keyword; otherwise null.</param>
  /// <param name="name">An inner function's name; otherwise null.</param>
  /// <param name="place">Where it goes.</param>
  /// <exception cref="DomainRuleException">
  /// There's no such member, the key is taken, the place's parent, branch or step before it is
  /// gone, or a member use has no member, or a decision no condition.
  /// </exception>
  public void AddPlannedFlowStep(
    CodeOwner owner,
    CodeKey member,
    string key,
    FlowNodeKind kind,
    LinkEnd? uses,
    string? text,
    string? name,
    FlowStepPlace place)
  {
    MethodFlow flow = PlannableFlowOf(owner, member);
    if (FindStep(flow.Steps, key) is not null)
    {
      throw new DomainRuleException(string.Format(FlowStepKeyTakenReasonFormat, key));
    }

    FlowStep step = new FlowStep(key, kind, uses, text, name, 0, NewBranchesOf(kind, text));
    PutFlow(owner, member, new MethodFlow(Inserted(flow.Steps, place, step)));
  }

  /// <summary>
  /// Changes what a step uses, its text and its name. Its place and the steps inside it stay.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such member or step, the kind would change, or a member use has no member, or a
  /// decision no condition.
  /// </exception>
  public void EditPlannedFlowStep(
    CodeOwner owner,
    CodeKey member,
    string key,
    FlowNodeKind kind,
    LinkEnd? uses,
    string? text,
    string? name)
  {
    MethodFlow flow = PlannableFlowOf(owner, member);
    FlowStep current = RequireStep(flow, key);
    if (current.Kind != kind)
    {
      throw new DomainRuleException(FlowStepKindFixedReason);
    }

    FlowStep edited = new FlowStep(key, kind, uses, text, name, current.Line, current.Branches);
    PutFlow(owner, member, new MethodFlow(Replaced(flow.Steps, key, edited)));
  }

  /// <summary>
  /// Moves a step, with the steps inside it, to another place in the same flow.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such member or step, the place is gone, or it's the step itself or inside it.
  /// </exception>
  public void MovePlannedFlowStep(CodeOwner owner, CodeKey member, string key, FlowStepPlace place)
  {
    MethodFlow flow = PlannableFlowOf(owner, member);
    FlowStep step = RequireStep(flow, key);
    bool intoItself = place.Parent is not null && FindStep(new[] { step }, place.Parent) is not null;
    if (intoItself || place.After == key)
    {
      throw new DomainRuleException(MoveStepInsideItselfReason);
    }

    IReadOnlyList<FlowStep> without = Without(flow.Steps, key);
    PutFlow(owner, member, new MethodFlow(Inserted(without, place, step)));
  }

  /// <summary>
  /// Marks a step removed by a plan. It stays in the flow, so it's still drawn.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such member or step.</exception>
  public void RemovePlannedFlowStep(CodeOwner owner, CodeKey member, string key)
  {
    MarkRemoved(PlanItemRef.ForFlowStep(owner, member, key));
  }

  // Throws unless the member's flow has the step.
  private void RequireFlowStep(CodeOwner owner, CodeKey member, string key)
  {
    MethodFlow flow = FlowOf(owner, member) ?? new MethodFlow(NoSteps);
    RequireStep(flow, key);
  }

  private MethodFlow PlannableFlowOf(CodeOwner owner, CodeKey member)
  {
    List<CodeNode> nodes = PlannableNodesOf(owner);
    CodeNode node = nodes[IndexOfNode(nodes, member)];
    return node.Flow ?? new MethodFlow(NoSteps);
  }

  private void PutFlow(CodeOwner owner, CodeKey member, MethodFlow flow)
  {
    List<CodeNode> nodes = PlannableNodesOf(owner);
    int index = IndexOfNode(nodes, member);
    CodeNode node = nodes[index];
    nodes[index] = new CodeNode(node.Key, node.Kind, node.KindLabel, node.Name, node.NamespaceParent, node.FolderParent, node.Spot, node.Description, node.Details, flow);
    ReplaceNodes(owner, nodes);
  }

  private static IReadOnlyList<FlowBranch>? NewBranchesOf(FlowNodeKind kind, string? text)
  {
    return kind switch
    {
      FlowNodeKind.Decision => new[] { new FlowBranch(text, NoSteps), new FlowBranch(ElseBranchLabel, NoSteps) },
      FlowNodeKind.TryBlock => new[] { new FlowBranch(TryBranchLabel, NoSteps) },
      FlowNodeKind.Loop or FlowNodeKind.InnerFunction => new[] { new FlowBranch(null, NoSteps) },
      _ => null,
    };
  }

  private static FlowStep RequireStep(MethodFlow flow, string key)
  {
    return FindStep(flow.Steps, key) ?? throw new DomainRuleException(string.Format(NoSuchFlowStepReasonFormat, key));
  }

  // The step with the key, at any depth.
  private static FlowStep? FindStep(IReadOnlyList<FlowStep> steps, string key)
  {
    foreach (FlowStep step in steps)
    {
      if (step.Key == key)
      {
        return step;
      }

      FlowStep? inside = step.Branches.Select(branch => FindStep(branch.Steps, key)).FirstOrDefault(found => found is not null);
      if (inside is not null)
      {
        return inside;
      }
    }

    return null;
  }

  // Where the step with the key is among these steps, which sit in the given branch of the given
  // parent, or in a branch of a step inside them.
  private static FlowStepPlace? PlaceIn(IReadOnlyList<FlowStep> steps, string? parent, int branch, string key)
  {
    for (int index = 0; index < steps.Count; index++)
    {
      FlowStep step = steps[index];
      if (step.Key == key)
      {
        return new FlowStepPlace(parent, branch, index == 0 ? null : steps[index - 1].Key);
      }

      for (int inner = 0; inner < step.Branches.Count; inner++)
      {
        FlowStepPlace? found = PlaceIn(step.Branches[inner].Steps, step.Key, inner, key);
        if (found is not null)
        {
          return found;
        }
      }
    }

    return null;
  }

  // The steps with the new step put at its place: in the flow's own steps, or in a branch of its
  // parent at any depth.
  private static IReadOnlyList<FlowStep> Inserted(IReadOnlyList<FlowStep> steps, FlowStepPlace place, FlowStep step)
  {
    if (place.Parent is null)
    {
      return InsertedAfter(steps, place.After, step);
    }

    FlowStep parent = FindStep(steps, place.Parent) ?? throw new DomainRuleException(string.Format(NoSuchFlowStepReasonFormat, place.Parent));
    if (place.Branch < 0 || place.Branch >= parent.Branches.Count)
    {
      throw new DomainRuleException(string.Format(NoSuchFlowBranchReasonFormat, parent.Key, place.Branch));
    }

    List<FlowBranch> branches = parent.Branches.ToList();
    FlowBranch branch = branches[place.Branch];
    branches[place.Branch] = branch with { Steps = InsertedAfter(branch.Steps, place.After, step) };
    return Replaced(steps, parent.Key, WithBranches(parent, branches));
  }

  private static IReadOnlyList<FlowStep> InsertedAfter(IReadOnlyList<FlowStep> steps, string? after, FlowStep step)
  {
    List<FlowStep> list = steps.ToList();
    if (after is null)
    {
      list.Insert(0, step);
      return list;
    }

    int index = list.FindIndex(candidate => candidate.Key == after);
    if (index < 0)
    {
      throw new DomainRuleException(string.Format(NoSuchFlowStepReasonFormat, after));
    }

    list.Insert(index + 1, step);
    return list;
  }

  // The steps with the step of that key swapped for another, at any depth.
  private static IReadOnlyList<FlowStep> Replaced(IReadOnlyList<FlowStep> steps, string key, FlowStep replacement)
  {
    return steps
      .Select(step => step.Key == key
        ? replacement
        : WithBranches(step, step.Branches.Select(branch => branch with { Steps = Replaced(branch.Steps, key, replacement) }).ToList()))
      .ToList();
  }

  // The steps with the step of that key taken out, at any depth.
  private static IReadOnlyList<FlowStep> Without(IReadOnlyList<FlowStep> steps, string key)
  {
    return steps
      .Where(step => step.Key != key)
      .Select(step => WithBranches(step, step.Branches.Select(branch => branch with { Steps = Without(branch.Steps, key) }).ToList()))
      .ToList();
  }

  private static FlowStep WithBranches(FlowStep step, IReadOnlyList<FlowBranch> branches)
  {
    if (step.Branches.Count == 0)
    {
      return step;
    }

    return new FlowStep(step.Key, step.Kind, step.Uses, step.Text, step.Name, step.Line, branches);
  }
}
