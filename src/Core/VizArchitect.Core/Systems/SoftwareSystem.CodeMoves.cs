using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// The rules for a plan's move of a code item, to another parent in its own build unit or package,
/// or to another one. One function judges every move, so the move itself and every check before it
/// agree.
/// </summary>
public sealed partial class SoftwareSystem
{
  /// <summary>Why a code item can't go where an item of its kind has its name: {0} is the kind, {1} the name.</summary>
  public const string SameNameTakenReasonFormat = "There's already a {0} named \"{1}\" there.";

  /// <summary>Why a move that makes build units depend on each other in a loop is refused: {0} names the loop.</summary>
  public const string BuildUnitLoopReasonFormat = "This would make a loop: {0}.";

  private const string LoopArrow = " → ";

  private static readonly CodeMoveVerdict AllowedWithNoLinks = CodeMoveVerdict.Allowed(Array.Empty<Integration>(), Array.Empty<Integration>());

  /// <summary>
  /// Why moving a code item to a parent is refused by the rules that don't need the build units'
  /// dependencies: the item and parent are there, the kind fits the parent, the parent isn't the
  /// item or inside it, and the new place has no item of the same kind and name, nor (in another
  /// owner) a node with the key of anything that moves. Null when none refuses it.
  /// </summary>
  /// <param name="owner">The build unit or package holding the item.</param>
  /// <param name="key">The item's key.</param>
  /// <param name="toOwner">The build unit or package it goes to.</param>
  /// <param name="toParent">The node it goes in, or null for the top.</param>
  public string? CodeMoveRefusalOf(CodeOwner owner, CodeKey key, CodeOwner toOwner, CodeKey? toParent)
  {
    IReadOnlySet<CodeKey> subtree = SubtreeOf(owner, key);
    return CodeMoveRefusalOf(owner, key, toOwner, toParent, subtree);
  }

  /// <summary>
  /// The verdict on moving a code item to a parent: <see cref="CodeMoveRefusalOf(CodeOwner, CodeKey, CodeOwner, CodeKey?)"/>,
  /// then, for a move to another owner, whether the build units would depend on each other in a
  /// loop, and the "package reference" links it adds and leaves unused.
  /// </summary>
  public CodeMoveVerdict CodeMoveVerdictFor(CodeOwner owner, CodeKey key, CodeOwner toOwner, CodeKey? toParent)
  {
    BuildUnitDependencies dependencies = BuildUnitDependencies.Of(this);
    CodeMoveLinks moved = CodeMoveLinks.Of(this, owner, key);
    return CodeMoveVerdictFor(owner, key, toOwner, toParent, dependencies, moved);
  }

  /// <summary>
  /// The verdict on moving a code item to a parent, with the system's dependencies and what the
  /// item takes along already worked out.
  /// </summary>
  public CodeMoveVerdict CodeMoveVerdictFor(
    CodeOwner owner,
    CodeKey key,
    CodeOwner toOwner,
    CodeKey? toParent,
    BuildUnitDependencies dependencies,
    CodeMoveLinks moved)
  {
    string? refusal = CodeMoveRefusalOf(owner, key, toOwner, toParent, moved.Subtree);
    if (refusal is not null)
    {
      return CodeMoveVerdict.Refused(refusal);
    }

    return OwnerVerdictFor(owner, toOwner, dependencies, moved);
  }

  /// <summary>
  /// Where a code item may move: the verdict for every node of every build unit and package, and
  /// each one's top, judged by the same rules as <see cref="CodeMoveVerdictFor(CodeOwner, CodeKey, CodeOwner, CodeKey?)"/>.
  /// The build units' dependencies and what the item takes along are worked out once, and each
  /// owner's loop once.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such item.</exception>
  public CodeMoveTargets PlannedCodeMoveTargetsFor(CodeOwner owner, CodeKey key)
  {
    CodeNode node = CodeNodeOf(owner, key) ?? throw new DomainRuleException(string.Format(NoSuchCodeItemReasonFormat, key));
    BuildUnitDependencies dependencies = BuildUnitDependencies.Of(this);
    CodeMoveLinks moved = CodeMoveLinks.Of(this, owner, key);

    Dictionary<CodeMoveTarget, string?> reasons = new Dictionary<CodeMoveTarget, string?>();
    foreach (CodeOwner toOwner in CodeOwners())
    {
      IReadOnlyList<CodeNode> toNodes = CodeNodesOf(toOwner);
      CodeMovePlaces places = new CodeMovePlaces(node, toOwner == owner, moved.Subtree, toNodes);
      Lazy<string?> ownerRefusal = new Lazy<string?>(() => OwnerVerdictFor(owner, toOwner, dependencies, moved).RefusedReason);

      reasons[new CodeMoveTarget(toOwner, null)] = places.RefusalFor(null) ?? ownerRefusal.Value;
      foreach (CodeNode parent in toNodes)
      {
        reasons[new CodeMoveTarget(toOwner, parent.Key)] = places.RefusalFor(parent.Key) ?? ownerRefusal.Value;
      }
    }

    return new CodeMoveTargets(reasons);
  }

  /// <summary>
  /// Moves a code item, with everything inside it, into another item of its own owner or of
  /// another build unit or package, or to an owner's top. In another owner, every link end and
  /// every flow step's use of a moved item follows it, and the links that start in it go with it.
  /// Judged by <see cref="CodeMoveVerdictFor(CodeOwner, CodeKey, CodeOwner, CodeKey?)"/> first, so a refused
  /// move changes nothing.
  /// </summary>
  /// <exception cref="DomainRuleException">The verdict refuses the move: its reason.</exception>
  public void MovePlannedCodeNode(CodeOwner owner, CodeKey key, CodeOwner toOwner, CodeKey? toParent)
  {
    string? refusal = toOwner == owner
      ? CodeMoveRefusalOf(owner, key, toOwner, toParent)
      : CodeMoveVerdictFor(owner, key, toOwner, toParent).RefusedReason;
    if (refusal is not null)
    {
      throw new DomainRuleException(refusal);
    }

    DropPlacementsBeforeMove(new[] { new RegionItem(owner, key) }, new RegionItem(toOwner, toParent));
    if (toOwner == owner)
    {
      MoveInsideOwner(owner, key, toParent);
      return;
    }

    IReadOnlySet<CodeKey> subtree = SubtreeOf(owner, key);
    MoveNodesToOwner(owner, key, subtree, toOwner, toParent);
    Func<LinkEnd, LinkEnd> newEndOf = end => IsMoved(end, owner, subtree) ? LinkEnd.ForCode(end.Kind, toOwner, end.CodeKey!) : end;
    RePointCodeEnds(newEndOf);
    ReHomeCodeLinks(owner, toOwner);
    RePointMemberUses(newEndOf);
    RePointRegions(item => item.Owner == owner && item.Key is not null && subtree.Contains(item.Key) ? item with { Owner = toOwner } : item);
  }

  private string? CodeMoveRefusalOf(CodeOwner owner, CodeKey key, CodeOwner toOwner, CodeKey? toParent, IReadOnlySet<CodeKey> subtree)
  {
    CodeNode? node = CodeNodeOf(owner, key);
    if (node is null)
    {
      return string.Format(NoSuchCodeItemReasonFormat, key);
    }

    (List<CodeNode>? toNodes, string? ownerRefusal) = MoveTargetNodesOf(toOwner);
    if (toNodes is null)
    {
      return ownerRefusal;
    }

    CodeMovePlaces places = new CodeMovePlaces(node, toOwner == owner, subtree, toNodes);
    return places.RefusalFor(toParent);
  }

  // The part of the verdict that depends only on the owner a move goes to: a loop between build
  // units, or the links the move adds and leaves unused.
  private static CodeMoveVerdict OwnerVerdictFor(CodeOwner owner, CodeOwner toOwner, BuildUnitDependencies dependencies, CodeMoveLinks moved)
  {
    if (toOwner == owner)
    {
      return AllowedWithNoLinks;
    }

    BuildUnitDependencies after = dependencies.WithMove(moved.Links, toOwner);
    IReadOnlyList<BuildUnitKey>? loop = after.Loop();
    if (loop is not null)
    {
      string names = string.Join(LoopArrow, loop.Select(after.NameOf));
      return CodeMoveVerdict.Refused(string.Format(BuildUnitLoopReasonFormat, names));
    }

    return CodeMoveVerdict.Allowed(after.LinksNeeded(), after.LinksUnused());
  }

  // The nodes of the owner a move goes to, or why a code item can't go there.
  private (List<CodeNode>? Nodes, string? Refusal) MoveTargetNodesOf(CodeOwner toOwner)
  {
    try
    {
      return (PlannableNodesOf(toOwner), null);
    }
    catch (DomainRuleException exception)
    {
      return (null, exception.Message);
    }
  }

  private void MoveInsideOwner(CodeOwner owner, CodeKey key, CodeKey? toParent)
  {
    List<CodeNode> nodes = PlannableNodesOf(owner);
    int index = IndexOfNode(nodes, key);
    CodeNode? parentNode = ParentNodeIn(nodes, toParent);
    (CodeKey? namespaceParent, CodeKey? folderParent) = ParentsUnder(parentNode);
    nodes[index] = WithParents(nodes[index], namespaceParent, folderParent);
    ReplaceNodes(owner, nodes);
  }

  // Takes the subtree's nodes out of the old owner and puts them in the new one. The moved item
  // goes under its new parent; inside it, a parent that doesn't move along is gone, so a node sits
  // at the top in that grouping.
  private void MoveNodesToOwner(CodeOwner owner, CodeKey key, IReadOnlySet<CodeKey> subtree, CodeOwner toOwner, CodeKey? toParent)
  {
    List<CodeNode> fromNodes = PlannableNodesOf(owner);
    List<CodeNode> toNodes = PlannableNodesOf(toOwner);
    CodeNode? parentNode = ParentNodeIn(toNodes, toParent);
    (CodeKey? namespaceParent, CodeKey? folderParent) = ParentsUnder(parentNode);

    IEnumerable<CodeNode> moving = fromNodes
      .Where(node => subtree.Contains(node.Key))
      .Select(node => node.Key == key
        ? WithParents(node, namespaceParent, folderParent)
        : WithParents(node, KeptParent(node.NamespaceParent, subtree), KeptParent(node.FolderParent, subtree)));
    List<CodeNode> staying = fromNodes.Where(node => !subtree.Contains(node.Key)).ToList();
    List<CodeNode> arrived = toNodes.Concat(moving).ToList();

    ReplaceNodes(owner, staying);
    ReplaceNodes(toOwner, arrived);
  }

  private static CodeKey? KeptParent(CodeKey? parent, IReadOnlySet<CodeKey> subtree)
  {
    return parent is not null && subtree.Contains(parent) ? parent : null;
  }

  private static CodeNode WithParents(CodeNode node, CodeKey? namespaceParent, CodeKey? folderParent)
  {
    return new CodeNode(node.Key, node.Kind, node.KindLabel, node.Name, namespaceParent, folderParent, node.Spot, node.Description, node.Details, node.Flow);
  }

  private static bool IsMoved(LinkEnd end, CodeOwner owner, IReadOnlySet<CodeKey> subtree)
  {
    return end.IsCode && end.CodeOwner == owner && subtree.Contains(end.CodeKey!);
  }

  // The links in the old owner's list that now start in the new owner go to the new owner's list.
  private void ReHomeCodeLinks(CodeOwner owner, CodeOwner toOwner)
  {
    List<Integration> links = CodeLinksOf(owner);
    List<Integration> leaving = links.Where(link => link.Source.CodeOwner == toOwner).ToList();
    if (leaving.Count == 0)
    {
      return;
    }

    List<Integration> staying = links.Where(link => link.Source.CodeOwner != toOwner).ToList();
    List<Integration> arrived = CodeLinksOf(toOwner).Concat(leaving).ToList();
    ReplaceCodeLinks(owner, staying);
    ReplaceCodeLinks(toOwner, arrived);
  }

  private List<Integration> CodeLinksOf(CodeOwner owner)
  {
    if (owner.PackageKey is not null)
    {
      return externalPackages[IndexOfPackage(owner.PackageKey)].Links.ToList();
    }

    BuildUnit buildUnit = BuildUnitAt(owner.ComponentId!, owner.BuildUnitId!);
    return CodeOrEmpty(buildUnit).Links.ToList();
  }

  private void ReplaceCodeLinks(CodeOwner owner, IReadOnlyList<Integration> links)
  {
    if (owner.PackageKey is not null)
    {
      int index = IndexOfPackage(owner.PackageKey);
      ExternalPackage package = externalPackages[index];
      ExternalPackage changedPackage = package.WithCode(package.Nodes, links);
      PutPackage(index, changedPackage);
      return;
    }

    BuildUnit buildUnit = BuildUnitAt(owner.ComponentId!, owner.BuildUnitId!);
    BuildUnitCode code = CodeOrEmpty(buildUnit);
    ReplaceBuildUnit(buildUnit.WithCode(new BuildUnitCode(code.LastGeneratedAt, code.CodeProblem, code.Nodes, links, code.HasFlows)));
  }

  // Every flow step that uses a moved member uses it in its new place.
  private void RePointMemberUses(Func<LinkEnd, LinkEnd> newEndOf)
  {
    foreach (CodeOwner owner in CodeOwners().ToList())
    {
      List<CodeNode> nodes = CodeNodesOf(owner).ToList();
      bool isChanged = false;
      for (int index = 0; index < nodes.Count; index++)
      {
        CodeNode node = nodes[index];
        if (node.Flow is null)
        {
          continue;
        }

        IReadOnlyList<FlowStep> steps = UsesRePointed(node.Flow.Steps, newEndOf);
        if (steps.SequenceEqual(node.Flow.Steps))
        {
          continue;
        }

        MethodFlow flow = new MethodFlow(steps);
        nodes[index] = new CodeNode(node.Key, node.Kind, node.KindLabel, node.Name, node.NamespaceParent, node.FolderParent, node.Spot, node.Description, node.Details, flow);
        isChanged = true;
      }

      if (isChanged)
      {
        ReplaceNodes(owner, nodes);
      }
    }
  }

  // The steps with each use re-pointed, at any depth; an unchanged step is the same object.
  private static IReadOnlyList<FlowStep> UsesRePointed(IReadOnlyList<FlowStep> steps, Func<LinkEnd, LinkEnd> newEndOf)
  {
    return steps.Select(step => UsesRePointed(step, newEndOf)).ToList();
  }

  private static FlowStep UsesRePointed(FlowStep step, Func<LinkEnd, LinkEnd> newEndOf)
  {
    LinkEnd? uses = step.Uses is null ? null : newEndOf(step.Uses);
    List<FlowBranch> branches = step.Branches
      .Select(branch => branch with { Steps = UsesRePointed(branch.Steps, newEndOf) })
      .ToList();
    bool isSameBranches = branches.Zip(step.Branches).All(pair => pair.First.Steps.SequenceEqual(pair.Second.Steps));
    if (uses == step.Uses && isSameBranches)
    {
      return step;
    }

    return new FlowStep(step.Key, step.Kind, uses, step.Text, step.Name, step.Line, branches);
  }

  // Every build unit and package: what can hold code.
  private IEnumerable<CodeOwner> CodeOwners()
  {
    IEnumerable<CodeOwner> buildUnits = components
      .SelectMany(component => component.BuildUnits)
      .Select(buildUnit => CodeOwner.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id));
    IEnumerable<CodeOwner> packages = externalPackages.Select(package => CodeOwner.ForPackage(package.Key));
    return buildUnits.Concat(packages);
  }
}
