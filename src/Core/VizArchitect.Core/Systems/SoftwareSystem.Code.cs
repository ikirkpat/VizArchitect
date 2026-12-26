using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// The code part of the system: each build unit's generated contents and the links found in them,
/// the external packages the code uses, and the "source reference" links found between build
/// units. Every rule about code links is checked here.
/// </summary>
public sealed partial class SoftwareSystem
{
  /// <summary>Why a link touching a type or member can't be made by hand.</summary>
  public const string FromCodeOnlyReason = "Links between code come only from the code.";

  /// <summary>Why a link found in code can't be removed by hand.</summary>
  public const string FoundInCodeReason = "This link was found in the code. Change the code and refresh it instead.";

  /// <summary>Why a code link has to start at a type or member and end at one.</summary>
  public const string CodeEndsReason = "A link found in code joins a type or member to a type or member.";

  private readonly List<ExternalPackage> externalPackages = new List<ExternalPackage>();

  /// <summary>
  /// The packages the system's code uses, one per name and version, each with only the nodes the
  /// code touches.
  /// </summary>
  public IReadOnlyList<ExternalPackage> ExternalPackages => externalPackages;

  /// <summary>
  /// Every link: the ones in <see cref="Integrations"/>, then the ones found in each build unit's
  /// code.
  /// </summary>
  public IEnumerable<Integration> AllLinks()
  {
    IEnumerable<Integration> codeLinks = components
      .SelectMany(component => component.BuildUnits)
      .Where(buildUnit => buildUnit.Code is not null)
      .SelectMany(buildUnit => buildUnit.Code!.Links);
    IEnumerable<Integration> packageLinks = externalPackages.SelectMany(package => package.Links);

    return integrations.Concat(codeLinks).Concat(packageLinks);
  }

  /// <summary>
  /// The keys of every type in the system's code: its build units' and its outside packages'.
  /// </summary>
  public IReadOnlyCollection<CodeKey> TypeKeys()
  {
    IEnumerable<CodeNode> buildUnitNodes = components
      .SelectMany(component => component.BuildUnits)
      .SelectMany(buildUnit => buildUnit.Code?.Nodes ?? Array.Empty<CodeNode>());
    IEnumerable<CodeNode> packageNodes = ExternalPackages.SelectMany(package => package.Nodes);

    return buildUnitNodes
      .Concat(packageNodes)
      .Where(node => node.Kind == CodeNodeKind.Type)
      .Select(node => node.Key)
      .ToHashSet();
  }

  /// <summary>
  /// Replaces a build unit's generated contents.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such build unit, or a link breaks a code link rule: it doesn't start at a type or
  /// member of this build unit, its points or pattern don't fit, or it's there twice.
  /// </exception>
  public void SetBuildUnitCode(ItemId componentId, ItemId id, BuildUnitCode code)
  {
    BuildUnit buildUnit = BuildUnitAt(componentId, id);
    RequireCodeLinksAreAllowed(buildUnit, code);

    ReplaceBuildUnit(buildUnit.WithCode(code));
  }

  /// <summary>
  /// Records why a build unit's code couldn't be read, keeping its earlier contents.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such build unit.</exception>
  public void SetBuildUnitCodeProblem(ItemId componentId, ItemId id, string problem)
  {
    BuildUnit buildUnit = BuildUnitAt(componentId, id);
    BuildUnitCode? earlier = buildUnit.Code;
    IReadOnlyList<CodeNode> nodes = earlier?.Nodes ?? Array.Empty<CodeNode>();
    IReadOnlyList<Integration> links = earlier?.Links ?? Array.Empty<Integration>();
    BuildUnitCode code = new BuildUnitCode(earlier?.LastGeneratedAt, problem, nodes, links, earlier?.HasFlows ?? false);

    ReplaceBuildUnit(buildUnit.WithCode(code));
  }

  /// <summary>
  /// Replaces the external packages.
  /// </summary>
  public void SetExternalPackages(IEnumerable<ExternalPackage> packages)
  {
    ReplacePackages(packages);
  }

  /// <summary>
  /// Replaces the "source reference" links found in a build unit's code with links to these build
  /// units. A pair the user already linked by hand is left as it is. These links may join build
  /// units in different components; one a rule refuses is left out.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such build unit.</exception>
  public void ReplaceCodeSourceReferences(LinkEnd source, IEnumerable<LinkEnd> targets)
  {
    RequireEndExists(source);
    integrations.RemoveAll(integration => integration.IsFromCode && integration.Source == source);

    foreach (LinkEnd target in targets)
    {
      Integration link = new Integration(
        source,
        IntegrationCatalog.SourceReferenceId,
        target,
        IntegrationCatalog.SourceCodeId,
        IntegrationCatalog.PackageReferenceId,
        true);

      if (CanAddFoundLink(link))
      {
        integrations.Add(link);
      }
    }
  }

  /// <summary>
  /// The code node with this key in a build unit's code or a package, or null when there's none.
  /// </summary>
  public CodeNode? CodeNodeOf(CodeOwner owner, CodeKey key) => ownerCode.Value.NodeOf(owner, key);

  /// <summary>
  /// Every code node of a build unit's code or a package; empty when there's no such owner, or it
  /// has no code.
  /// </summary>
  public IReadOnlyList<CodeNode> CodeNodesOf(CodeOwner owner) => ownerCode.Value.NodesOf(owner);

  /// <summary>
  /// The build unit with this code path, in any component, or null.
  /// </summary>
  public BuildUnit? BuildUnitWithCodePath(CodePath codePath)
  {
    return components
      .SelectMany(component => component.BuildUnits)
      .FirstOrDefault(buildUnit => buildUnit.CodePath == codePath);
  }

  private bool CanAddFoundLink(Integration link)
  {
    try
    {
      RequireLinkIsAllowed(link);
      return true;
    }
    catch (DomainRuleException)
    {
      return false;
    }
  }

  private void PutPackage(int index, ExternalPackage package)
  {
    externalPackages[index] = package;
    ownerCode = NewOwnerCode();
  }

  private void AppendPackage(ExternalPackage package)
  {
    externalPackages.Add(package);
    ownerCode = NewOwnerCode();
  }

  private void ReplacePackages(IEnumerable<ExternalPackage> packages)
  {
    externalPackages.Clear();
    externalPackages.AddRange(packages);
    ownerCode = NewOwnerCode();
  }

  private BuildUnit BuildUnitAt(ItemId componentId, ItemId id)
  {
    Component component = components[IndexOfComponent(componentId)];
    return component.BuildUnits[IndexOfBuildUnit(component, id)];
  }

  private void ReplaceBuildUnit(BuildUnit buildUnit)
  {
    int componentIndex = IndexOfComponent(buildUnit.ComponentId);
    Component component = components[componentIndex];
    List<BuildUnit> buildUnits = component.BuildUnits.ToList();
    buildUnits[IndexOfBuildUnit(component, buildUnit.Id)] = buildUnit;
    Component changedComponent = component.WithBuildUnits(buildUnits);
    PutComponent(componentIndex, changedComponent);
  }

  private static void RequireCodeLinksAreAllowed(BuildUnit buildUnit, BuildUnitCode code)
  {
    CodeOwner owner = CodeOwner.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id);
    Dictionary<CodeKey, CodeNode> nodes = code.Nodes.ToDictionary(node => node.Key);
    HashSet<Integration> checkedLinks = new HashSet<Integration>();

    foreach (Integration link in code.Links)
    {
      RequireCodeLinkStartsHere(link, owner, nodes, buildUnit.Name);
      RequireCodeLinkFits(link);
      if (!checkedLinks.Add(link))
      {
        throw new DomainRuleException(AlreadyLinkedReason);
      }
    }
  }

  private static void RequireCodeLinkStartsHere(
    Integration link,
    CodeOwner owner,
    Dictionary<CodeKey, CodeNode> nodes,
    string buildUnitName)
  {
    if (!link.Source.IsCode || !link.Target.IsCode)
    {
      throw new DomainRuleException(CodeEndsReason);
    }

    if (!IsOwnNode(link.Source, owner, nodes))
    {
      throw new DomainRuleException($"A link found in code starts at \"{link.Source.CodeKey}\", which isn't a {KindText(link.Source.Kind)} of \"{buildUnitName}\".");
    }
  }

  private static bool IsOwnNode(LinkEnd end, CodeOwner owner, Dictionary<CodeKey, CodeNode> nodes)
  {
    if (end.CodeOwner != owner)
    {
      return false;
    }

    if (!nodes.TryGetValue(end.CodeKey!, out CodeNode? node))
    {
      return false;
    }

    return ItemKindOf(node.Kind) == end.Kind;
  }

  private static void RequireCodeLinkFits(Integration link)
  {
    SourceIntegrationPoint sourcePoint = SourcePointOn(link.SourcePointId, link.Source.Kind);
    TargetIntegrationPoint targetPoint = TargetPointOn(link.TargetPointId, link.Target.Kind);
    IntegrationPattern pattern = IntegrationCatalog.BuiltIn.Pattern(link.PatternId);
    RequireNotRollUpOnly(pattern);
    if (!pattern.HasPair(sourcePoint.Id, targetPoint.Id))
    {
      throw new DomainRuleException($"\"{pattern.Name}\" doesn't link \"{sourcePoint.Name}\" to \"{targetPoint.Name}\".");
    }
  }

  /// <summary>
  /// The kind of map item a code node of this kind is, for its integration points.
  /// </summary>
  public static ItemKind ItemKindOf(CodeNodeKind kind)
  {
    switch (kind)
    {
      case CodeNodeKind.Namespace:
        return ItemKind.Namespace;
      case CodeNodeKind.Folder:
        return ItemKind.CodeFolder;
      case CodeNodeKind.File:
        return ItemKind.CodeFile;
      case CodeNodeKind.Member:
        return ItemKind.Member;
      default:
        return ItemKind.Type;
    }
  }

  /// <summary>
  /// The kind of code node a map item of this kind is: the reverse of <see cref="ItemKindOf"/>.
  /// </summary>
  public static CodeNodeKind CodeNodeKindOf(ItemKind kind)
  {
    switch (kind)
    {
      case ItemKind.Namespace:
        return CodeNodeKind.Namespace;
      case ItemKind.CodeFolder:
        return CodeNodeKind.Folder;
      case ItemKind.CodeFile:
        return CodeNodeKind.File;
      case ItemKind.Member:
        return CodeNodeKind.Member;
      default:
        return CodeNodeKind.Type;
    }
  }

  private static CodeOwner CodeOwnerMovedToComponent(CodeOwner owner, ItemId fromComponentId, ItemId toComponentId)
  {
    if (owner.ComponentId != fromComponentId)
    {
      return owner;
    }

    return owner.BuildUnitId is ItemId buildUnitId ? CodeOwner.ForBuildUnit(toComponentId, buildUnitId) : CodeOwner.ForComponent(toComponentId);
  }

  // Gives every code link end a new owner where the rule says so: links found in each build unit's
  // code follow a build unit or component that gets a new ID.
  private void RePointCodeLinks(Func<CodeOwner, CodeOwner> newOwnerOf)
  {
    for (int componentIndex = 0; componentIndex < components.Count; componentIndex++)
    {
      Component component = components[componentIndex];
      List<BuildUnit> buildUnits = component.BuildUnits
        .Select(buildUnit => WithCodeLinksRePointed(buildUnit, newOwnerOf))
        .ToList();

      Component changedComponent = component.WithBuildUnits(buildUnits);
      PutComponent(componentIndex, changedComponent);
    }

    for (int packageIndex = 0; packageIndex < externalPackages.Count; packageIndex++)
    {
      ExternalPackage package = externalPackages[packageIndex];
      List<Integration> links = package.Links.Select(link => LinkRePointed(link, newOwnerOf)).ToList();
      ExternalPackage changedPackage = package.WithCode(package.Nodes, links);
      PutPackage(packageIndex, changedPackage);
    }
  }

  private static BuildUnit WithCodeLinksRePointed(BuildUnit buildUnit, Func<CodeOwner, CodeOwner> newOwnerOf)
  {
    BuildUnitCode? code = buildUnit.Code;
    if (code is null)
    {
      return buildUnit;
    }

    List<Integration> links = code.Links
      .Select(link => LinkRePointed(link, newOwnerOf))
      .ToList();

    BuildUnitCode rePointed = new BuildUnitCode(code.LastGeneratedAt, code.CodeProblem, code.Nodes, links, code.HasFlows);
    return buildUnit.WithCode(rePointed);
  }

  private static Integration LinkRePointed(Integration link, Func<CodeOwner, CodeOwner> newOwnerOf)
  {
    LinkEnd source = CodeEndRePointed(link.Source, newOwnerOf);
    LinkEnd target = CodeEndRePointed(link.Target, newOwnerOf);
    return link with { Source = source, Target = target };
  }

  private static LinkEnd CodeEndRePointed(LinkEnd end, Func<CodeOwner, CodeOwner> newOwnerOf)
  {
    CodeOwner owner = newOwnerOf(end.CodeOwner!);
    return LinkEnd.ForCode(end.Kind, owner, end.CodeKey!);
  }
}
