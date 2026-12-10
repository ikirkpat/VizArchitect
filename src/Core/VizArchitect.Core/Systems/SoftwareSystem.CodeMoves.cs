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
