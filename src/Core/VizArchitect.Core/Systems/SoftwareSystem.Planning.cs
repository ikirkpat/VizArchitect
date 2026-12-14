using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// The changes only a plan makes: code items, packages and code links that aren't written yet, and
/// moving a build unit to another component. They're only ever made on a plan's shown copy; in the
/// actual state, code still comes only from generating it. They follow the same rules as generated
/// code: the parent exists, the key is unique in its owner, the kind fits the parent, and code links
/// pair allowed points.
/// </summary>
public sealed partial class SoftwareSystem
{
  /// <summary>Why a code item can't go in a parent that isn't there: {0} is the parent's key.</summary>
  public const string NoCodeParentReasonFormat = "There's no \"{0}\" to put it in.";

  /// <summary>Why a code item can't take a key already used in its owner: {0} is the key.</summary>
  public const string CodeKeyTakenReasonFormat = "There's already a code item with the key \"{0}\" here.";

  /// <summary>Why a code item can't go where its kind doesn't fit: {0} is its kind, {1} where it'd go.</summary>
  public const string KindDoesNotFitReasonFormat = "A {0} can't go {1}.";

  /// <summary>Why a code item can't be changed when it isn't there: {0} is its key.</summary>
  public const string NoSuchCodeItemReasonFormat = "There's no code item with the key \"{0}\".";

  /// <summary>Why a package can't be added twice: {0} is its key.</summary>
  public const string PackageTakenReasonFormat = "There's already a package \"{0}\".";

  /// <summary>Why a package can't be changed when it isn't there: {0} is its key.</summary>
  public const string NoSuchPackageReasonFormat = "There's no package \"{0}\".";

  /// <summary>Why a package needs a name and a version.</summary>
  public const string BlankPackageReason = "A package needs a name and a version.";

  /// <summary>Why a code item can't be moved into itself or an item inside it.</summary>
  public const string MoveInsideItselfReason = "A code item can't go inside itself.";

  /// <summary>Why a code item needs a name.</summary>
  public const string BlankCodeNameReason = "A code item needs a name.";

  private const string AtTheTopText = "at the top";
  private const string InsideFormat = "in a {0}";

  /// <summary>
  /// Adds a code item that isn't written yet to a build unit's code or a package. A member starts
  /// with an empty method flow, for the plan to fill in.
  /// </summary>
  /// <param name="owner">The build unit or package.</param>
  /// <param name="parent">The item to put it in, or null for the top.</param>
  /// <param name="key">Its key, unique in its owner.</param>
  /// <param name="kind">Its kind.</param>
  /// <param name="kindLabel">Its language's label, such as «class».</param>
  /// <param name="name">Its name.</param>
  /// <param name="description">An optional description.</param>
  /// <param name="details">Its detail fields, by name.</param>
  /// <exception cref="DomainRuleException">
  /// There's no such owner or parent, the name is blank, the key is taken, or the kind doesn't fit
  /// the parent.
  /// </exception>
  public void AddPlannedCodeNode(
    CodeOwner owner,
    CodeKey? parent,
    CodeKey key,
    CodeNodeKind kind,
    string kindLabel,
    string name,
    string? description,
    IReadOnlyDictionary<string, string> details)
  {
    List<CodeNode> nodes = PlannableNodesOf(owner);
    RequireCodeName(name);
    if (nodes.Any(node => node.Key == key))
    {
      throw new DomainRuleException(string.Format(CodeKeyTakenReasonFormat, key));
    }

    CodeNode? parentNode = ParentNodeIn(nodes, parent);
    RequireKindFits(kind, parentNode);
    (CodeKey? namespaceParent, CodeKey? folderParent) = ParentsUnder(parentNode);
    MethodFlow? flow = kind == CodeNodeKind.Member ? new MethodFlow(Array.Empty<FlowStep>()) : null;
    nodes.Add(new CodeNode(key, kind, kindLabel, name.Trim(), namespaceParent, folderParent, null, description, details, flow));
    ReplaceNodes(owner, nodes);
  }

  /// <summary>
  /// Changes a code item's key, label, name, description and details. The items inside it and the
  /// code links touching it follow a new key.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such owner or item, the name is blank, or the new key is taken.
  /// </exception>
  public void EditPlannedCodeNode(
    CodeOwner owner,
    CodeKey currentKey,
    CodeKey key,
    string kindLabel,
    string name,
    string? description,
    IReadOnlyDictionary<string, string> details)
  {
    List<CodeNode> nodes = PlannableNodesOf(owner);
    RequireCodeName(name);
    int index = IndexOfNode(nodes, currentKey);
    if (key != currentKey && nodes.Any(node => node.Key == key))
    {
      throw new DomainRuleException(string.Format(CodeKeyTakenReasonFormat, key));
    }

    CodeNode node = nodes[index];
    nodes[index] = new CodeNode(key, node.Kind, kindLabel, name.Trim(), node.NamespaceParent, node.FolderParent, node.Spot, description, details, node.Flow);
    List<CodeNode> rePointed = nodes.Select(candidate => WithParentRenamed(candidate, currentKey, key)).ToList();
    ReplaceNodes(owner, rePointed);
    if (key != currentKey)
    {
      RePointCodeEnds(end => end.CodeOwner == owner && end.CodeKey == currentKey ? LinkEnd.ForCode(end.Kind, owner, key) : end);
    }
  }

  /// <summary>
  /// The keys of a code item and everything inside it, in either grouping: what moves with it.
  /// </summary>
  public IReadOnlySet<CodeKey> SubtreeOf(CodeOwner owner, CodeKey key)
  {
    ILookup<CodeKey, CodeKey> children = ChildrenByParent(CodeNodesOf(owner));
    HashSet<CodeKey> subtree = new HashSet<CodeKey> { key };
    Queue<CodeKey> waiting = new Queue<CodeKey>();
    waiting.Enqueue(key);
    while (waiting.Count > 0)
    {
      CodeKey current = waiting.Dequeue();
      foreach (CodeKey child in children[current])
      {
        if (subtree.Add(child))
        {
          waiting.Enqueue(child);
        }
      }
    }

    return subtree;
  }

  /// <summary>
  /// Adds a package the code doesn't use yet, with no code items.
  /// </summary>
  /// <exception cref="DomainRuleException">The name or version is blank, or there's already that package.</exception>
  public void AddPlannedPackage(string name, string version)
  {
    RequirePackageText(name, version);
    string key = ExternalPackage.KeyOf(name.Trim(), version.Trim());
    if (externalPackages.Any(package => package.Key == key))
    {
      throw new DomainRuleException(string.Format(PackageTakenReasonFormat, key));
    }

    ExternalPackage added = new ExternalPackage(name.Trim(), version.Trim(), false, Array.Empty<CodeNode>());
    AppendPackage(added);
  }

  /// <summary>
  /// Changes a package's name and version, keeping its code items. Links to them follow its new key.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such package, the name or version is blank, or there's already a package with the new key.
  /// </exception>
  public void EditPlannedPackage(string currentKey, string name, string version)
  {
    RequirePackageText(name, version);
    int index = IndexOfPackage(currentKey);
    string key = ExternalPackage.KeyOf(name.Trim(), version.Trim());
    if (key != currentKey && externalPackages.Any(package => package.Key == key))
    {
      throw new DomainRuleException(string.Format(PackageTakenReasonFormat, key));
    }

    ExternalPackage package = externalPackages[index];
    ExternalPackage changedPackage = new ExternalPackage(name.Trim(), version.Trim(), package.IsPlatform, package.Nodes, package.Links);
    PutPackage(index, changedPackage);
    CodeOwner before = CodeOwner.ForPackage(currentKey);
    CodeOwner after = CodeOwner.ForPackage(key);
    RePointCodeLinks(owner => owner == before ? after : owner);
  }

  /// <summary>
  /// Adds a code link that isn't in the code yet to its source's build unit or package, as if it
  /// were found there.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// An end isn't a type or member, an end isn't there, the points or pattern don't fit, or it's
  /// there already.
  /// </exception>
  public void AddPlannedCodeLink(Integration link)
  {
    if (!link.Source.IsCode || !link.Target.IsCode)
    {
      throw new DomainRuleException(CodeEndsReason);
    }

    RequireCodeEndExists(link.Source);
    RequireCodeEndExists(link.Target);
    RequireCodeLinkFits(link);
    if (AllLinks().Any(existing => existing.IsSameLinkAs(link)))
    {
      throw new DomainRuleException(AlreadyLinkedReason);
    }

    AddCodeLinkTo(link.Source.CodeOwner!, link);
  }

  // Keeps a code link with the build unit or package its source is in.
  private void AddCodeLinkTo(CodeOwner owner, Integration link)
  {
    if (owner.PackageKey is not null)
    {
      int index = IndexOfPackage(owner.PackageKey!);
      ExternalPackage package = externalPackages[index];
      List<Integration> packageLinks = package.Links.Append(link).ToList();
      ExternalPackage changedPackage = package.WithCode(package.Nodes, packageLinks);
      PutPackage(index, changedPackage);
      return;
    }

    BuildUnit buildUnit = BuildUnitAt(owner.ComponentId!, owner.BuildUnitId!);
    BuildUnitCode code = CodeOrEmpty(buildUnit);
    List<Integration> links = code.Links.Append(link).ToList();
    ReplaceBuildUnit(buildUnit.WithCode(new BuildUnitCode(code.LastGeneratedAt, code.CodeProblem, code.Nodes, links, code.HasFlows)));
  }

  /// <summary>
  /// What a code link a plan adds from a type or member could reach: the pairs it can go through,
  /// and a verdict for every other type and member of the build units and packages.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// The source isn't a type or member that's there, or the point isn't on its kind.
  /// </exception>
  public LinkTargets PlannedCodeLinkTargetsFor(LinkEnd source, ItemId sourcePointId)
  {
    RequireCodeEndExists(source);
    SourceIntegrationPoint sourcePoint = SourcePointOn(sourcePointId, source.Kind);
    IReadOnlyList<PatternPair> pairs = IntegrationCatalog.BuiltIn.PairsFrom(sourcePointId);
    HashSet<Integration> existing = AllLinks().Select(link => link.Identity).ToHashSet();

    Dictionary<LinkEnd, LinkVerdict> verdicts = new Dictionary<LinkEnd, LinkVerdict>();
    foreach (LinkEnd target in CodeEnds().Where(end => end != source))
    {
      verdicts[target] = PlannedCodeVerdictFor(source, sourcePoint, target, pairs, existing);
    }

    return new LinkTargets(pairs, new Dictionary<ItemId, LinkVerdict>(), verdicts);
  }

  /// <summary>
  /// Moves a build unit, with its code, to another component. Links to it and its code follow it.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such component or build unit, or the other component already has a build unit
  /// with its ID or name.
  /// </exception>
  public void MoveBuildUnit(ItemId componentId, ItemId id, ItemId toComponentId)
  {
    BuildUnit buildUnit = BuildUnitAt(componentId, id);
    int toIndex = IndexOfComponent(toComponentId);
    Component to = components[toIndex];
    RequireBuildUnitIsUnique(to, null, id, buildUnit.Name);

    int fromIndex = IndexOfComponent(componentId);
    Component from = components[fromIndex];
    Component withoutIt = from.WithBuildUnits(from.BuildUnits.Where(candidate => candidate.Id != id).ToList());
    PutComponent(fromIndex, withoutIt);
    BuildUnit moved = new BuildUnit(id, buildUnit.Name, buildUnit.Description, buildUnit.CodePath, toComponentId, buildUnit.LanguageAdapterId, buildUnit.Code);
    Component withIt = to.WithBuildUnits(to.BuildUnits.Append(moved).ToList());
    PutComponent(toIndex, withIt);

    LinkEnd before = LinkEnd.ForBuildUnit(componentId, id);
    LinkEnd after = LinkEnd.ForBuildUnit(toComponentId, id);
    RePointLinks(end => Replaced(end, before, after));

    CodeOwner ownerBefore = CodeOwner.ForBuildUnit(componentId, id);
    CodeOwner ownerAfter = CodeOwner.ForBuildUnit(toComponentId, id);
    RePointCodeLinks(owner => owner == ownerBefore ? ownerAfter : owner);
  }

  private static LinkVerdict PlannedCodeVerdictFor(
    LinkEnd source,
    SourceIntegrationPoint sourcePoint,
    LinkEnd target,
    IReadOnlyList<PatternPair> pairs,
    IReadOnlySet<Integration> existing)
  {
    PatternPair? pair = pairs.FirstOrDefault(candidate => IsAutomaticOn(candidate, target.Kind));
    if (pair is null)
    {
      return LinkVerdict.Refused(NoPairReason);
    }

    Integration link = new Integration(source, sourcePoint.Id, target, pair.Pair.TargetPointId, pair.Pattern.Id);
    if (existing.Contains(link.Identity))
    {
      return LinkVerdict.Refused(AlreadyLinkedReason);
    }

    return LinkVerdict.Allowed(pair);
  }

  // Every type and member of the build units' code and the packages, as link ends.
  private IEnumerable<LinkEnd> CodeEnds()
  {
    foreach (CodeOwner owner in CodeOwners())
    {
      foreach (CodeNode node in CodeNodesOf(owner).Where(node => node.Kind is CodeNodeKind.Type or CodeNodeKind.Member))
      {
        yield return LinkEnd.ForCode(ItemKindOf(node.Kind), owner, node.Key);
      }
    }
  }

  // A copy of the nodes of a build unit's code or a package, to change and put back.
  private List<CodeNode> PlannableNodesOf(CodeOwner owner)
  {
    if (owner.PackageKey is not null)
    {
      return externalPackages[IndexOfPackage(owner.PackageKey)].Nodes.ToList();
    }

    if (!owner.IsBuildUnit)
    {
      throw new DomainRuleException(string.Format(KindDoesNotFitReasonFormat, "code item", string.Format(InsideFormat, "component")));
    }

    BuildUnit buildUnit = BuildUnitAt(owner.ComponentId!, owner.BuildUnitId!);
    return CodeOrEmpty(buildUnit).Nodes.ToList();
  }

  private void ReplaceNodes(CodeOwner owner, IReadOnlyList<CodeNode> nodes)
  {
    if (owner.PackageKey is not null)
    {
      int index = IndexOfPackage(owner.PackageKey);
      ExternalPackage package = externalPackages[index];
      ExternalPackage changedPackage = package.WithCode(nodes, package.Links);
      PutPackage(index, changedPackage);
      return;
    }

    BuildUnit buildUnit = BuildUnitAt(owner.ComponentId!, owner.BuildUnitId!);
    BuildUnitCode code = CodeOrEmpty(buildUnit);
    ReplaceBuildUnit(buildUnit.WithCode(new BuildUnitCode(code.LastGeneratedAt, code.CodeProblem, nodes, code.Links, code.HasFlows)));
  }

  private static BuildUnitCode CodeOrEmpty(BuildUnit buildUnit)
  {
    return buildUnit.Code ?? new BuildUnitCode(null, null, Array.Empty<CodeNode>(), Array.Empty<Integration>());
  }

  private int IndexOfPackage(string key)
  {
    int index = externalPackages.FindIndex(package => package.Key == key);
    if (index < 0)
    {
      throw new DomainRuleException(string.Format(NoSuchPackageReasonFormat, key));
    }

    return index;
  }

  private static int IndexOfNode(List<CodeNode> nodes, CodeKey key)
  {
    int index = nodes.FindIndex(node => node.Key == key);
    if (index < 0)
    {
      throw new DomainRuleException(string.Format(NoSuchCodeItemReasonFormat, key));
    }

    return index;
  }

  private static CodeNode? ParentNodeIn(List<CodeNode> nodes, CodeKey? parent)
  {
    if (parent is null)
    {
      return null;
    }

    CodeNode? node = nodes.FirstOrDefault(candidate => candidate.Key == parent);
    if (node is null)
    {
      throw new DomainRuleException(string.Format(NoCodeParentReasonFormat, parent));
    }

    return node;
  }

  // Namespaces hold namespaces and types; folders hold folders and files; files and types hold
  // types; only types hold members.
  private static void RequireKindFits(CodeNodeKind kind, CodeNode? parent)
  {
    string? refusal = KindRefusalOf(kind, parent);
    if (refusal is not null)
    {
      throw new DomainRuleException(refusal);
    }
  }

  /// <summary>
  /// Why an item of this kind can't go in this parent, or at the top; null when it fits.
  /// </summary>
  internal static string? KindRefusalOf(CodeNodeKind kind, CodeNode? parent)
  {
    CodeNodeKind? parentKind = parent?.Kind;
    bool fits = kind switch
    {
      CodeNodeKind.Namespace => parentKind is null or CodeNodeKind.Namespace,
      CodeNodeKind.Folder => parentKind is null or CodeNodeKind.Folder,
      CodeNodeKind.File => parentKind is null or CodeNodeKind.Folder,
      CodeNodeKind.Member => parentKind is CodeNodeKind.Type,
      _ => parentKind is null or CodeNodeKind.Namespace or CodeNodeKind.File or CodeNodeKind.Type,
    };

    if (fits)
    {
      return null;
    }

    string where = parentKind is null ? AtTheTopText : string.Format(InsideFormat, KindName(parentKind.Value));
    return string.Format(KindDoesNotFitReasonFormat, KindName(kind), where);
  }

  /// <summary>
  /// A code node kind as a word in a reason, such as "type".
  /// </summary>
  internal static string KindName(CodeNodeKind kind) => kind.ToString().ToLowerInvariant();

  // A planned item's parent in each grouping: a namespace holds it by namespace, a folder or file
  // by folder, and a type in both.
  private static (CodeKey? NamespaceParent, CodeKey? FolderParent) ParentsUnder(CodeNode? parent)
  {
    if (parent is null)
    {
      return (null, null);
    }

    switch (parent.Kind)
    {
      case CodeNodeKind.Namespace:
        return (parent.Key, null);
      case CodeNodeKind.Folder:
      case CodeNodeKind.File:
        return (null, parent.Key);
      default:
        return (parent.Key, parent.Key);
    }
  }

  private static CodeNode WithParentRenamed(CodeNode node, CodeKey before, CodeKey after)
  {
    CodeKey? namespaceParent = node.NamespaceParent == before ? after : node.NamespaceParent;
    CodeKey? folderParent = node.FolderParent == before ? after : node.FolderParent;
    if (namespaceParent == node.NamespaceParent && folderParent == node.FolderParent)
    {
      return node;
    }

    return new CodeNode(node.Key, node.Kind, node.KindLabel, node.Name, namespaceParent, folderParent, node.Spot, node.Description, node.Details, node.Flow);
  }

  // Each node's key under each of its parents, in both groupings.
  private static ILookup<CodeKey, CodeKey> ChildrenByParent(IEnumerable<CodeNode> nodes)
  {
    IEnumerable<(CodeKey Parent, CodeKey Child)> byNamespace = nodes
      .Where(node => node.NamespaceParent is not null)
      .Select(node => (node.NamespaceParent!, node.Key));
    IEnumerable<(CodeKey Parent, CodeKey Child)> byFolder = nodes
      .Where(node => node.FolderParent is not null)
      .Select(node => (node.FolderParent!, node.Key));

    return byNamespace.Concat(byFolder).ToLookup(pair => pair.Parent, pair => pair.Child);
  }

  private void RequireCodeEndExists(LinkEnd end)
  {
    CodeNode? node = CodeNodeOf(end.CodeOwner!, end.CodeKey!);
    if (node is null || ItemKindOf(node.Kind) != end.Kind)
    {
      throw new DomainRuleException(string.Format(NoSuchCodeItemReasonFormat, end.CodeKey));
    }
  }

  private void RePointCodeEnds(Func<LinkEnd, LinkEnd> newEndOf)
  {
    for (int componentIndex = 0; componentIndex < components.Count; componentIndex++)
    {
      Component component = components[componentIndex];
      List<BuildUnit> buildUnits = component.BuildUnits
        .Select(buildUnit => WithCodeEndsRePointed(buildUnit, newEndOf))
        .ToList();

      Component changedComponent = component.WithBuildUnits(buildUnits);
      PutComponent(componentIndex, changedComponent);
    }

    for (int packageIndex = 0; packageIndex < externalPackages.Count; packageIndex++)
    {
      ExternalPackage package = externalPackages[packageIndex];
      List<Integration> links = package.Links
        .Select(link => link with { Source = newEndOf(link.Source), Target = newEndOf(link.Target) })
        .ToList();
      ExternalPackage changedPackage = package.WithCode(package.Nodes, links);
      PutPackage(packageIndex, changedPackage);
    }
  }

  private static BuildUnit WithCodeEndsRePointed(BuildUnit buildUnit, Func<LinkEnd, LinkEnd> newEndOf)
  {
    BuildUnitCode? code = buildUnit.Code;
    if (code is null)
    {
      return buildUnit;
    }

    List<Integration> links = code.Links
      .Select(link => link with { Source = newEndOf(link.Source), Target = newEndOf(link.Target) })
      .ToList();

    return buildUnit.WithCode(new BuildUnitCode(code.LastGeneratedAt, code.CodeProblem, code.Nodes, links, code.HasFlows));
  }

  private static void RequireCodeName(string name)
  {
    if (string.IsNullOrWhiteSpace(name))
    {
      throw new DomainRuleException(BlankCodeNameReason);
    }
  }

  private static void RequirePackageText(string name, string version)
  {
    if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(version))
    {
      throw new DomainRuleException(BlankPackageReason);
    }
  }
}
