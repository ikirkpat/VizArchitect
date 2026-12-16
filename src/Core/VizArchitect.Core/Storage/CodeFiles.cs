using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Maps generated code between Core's types and the code, flow and external package file shapes. A
/// bad key, ID or kind becomes a <see cref="SystemFolderException"/> naming the file. Empty lists
/// are written as null, so compact JSON leaves them out; reading treats a missing list as empty.
/// </summary>
internal static class CodeFiles
{
  /// <summary>
  /// A build unit's generated contents, as its code file holds them: without its members' method
  /// flows, which <see cref="FlowDocumentsOf"/> gives as files of their own.
  /// </summary>
  public static BuildUnitCodeFileDocument ToDocument(BuildUnit buildUnit, BuildUnitCode code)
  {
    List<CodeNodeFileDocument> nodes = code.Nodes.Select(ToDocument).ToList();
    List<CodeLinkFileDocument> links = code.Links.Select(ToDocument).ToList();

    return new BuildUnitCodeFileDocument(
      buildUnit.ComponentId.Value,
      buildUnit.Id.Value,
      code.LastGeneratedAt,
      code.CodeProblem,
      NullIfEmpty(nodes),
      NullIfEmpty(links),
      code.HasFlows);
  }

  /// <summary>One flow file per member of the build unit that has a method flow.</summary>
  public static List<FlowFileDocument> FlowDocumentsOf(BuildUnitCode code)
  {
    return code.Nodes
      .Where(node => node.Flow is not null)
      .Select(node => FlowDocumentOf(node.Key, node.Flow!))
      .ToList();
  }

  private static FlowFileDocument FlowDocumentOf(CodeKey member, MethodFlow flow)
  {
    List<FlowStepFileDocument> steps = StepDocumentsOf(flow.Steps);
    return new FlowFileDocument(member.Value, NullIfEmpty(steps));
  }

  /// <summary>An external package, as its file holds it.</summary>
  public static ExternalPackageFileDocument ToDocument(ExternalPackage package)
  {
    List<CodeNodeFileDocument> nodes = package.Nodes.Select(ToDocument).ToList();
    return new ExternalPackageFileDocument(package.Name, package.Version, package.IsPlatform, NullIfEmpty(nodes));
  }

  /// <summary>
  /// The generated contents a code file holds, each member given its method flow from
  /// <paramref name="flowsByMember"/> (by member key). Its build unit has flows only when the code
  /// file says they were written to files of their own.
  /// </summary>
  public static BuildUnitCode FromDocument(
    BuildUnitCodeFileDocument document,
    IReadOnlyDictionary<string, MethodFlow> flowsByMember,
    CodeOwner owner,
    string filePath)
  {
    IReadOnlyList<CodeNodeFileDocument> savedNodes = document.Nodes ?? Array.Empty<CodeNodeFileDocument>();
    IReadOnlyList<CodeLinkFileDocument> savedLinks = document.Links ?? Array.Empty<CodeLinkFileDocument>();
    List<CodeNode> nodes = savedNodes.Select(node => NodeWithFlowFrom(node, flowsByMember, filePath)).ToList();
    List<Integration> links = savedLinks.Select(link => FromDocument(link, owner, filePath)).ToList();

    return new BuildUnitCode(document.LastGeneratedAt, document.CodeProblem, nodes, links, document.HasFlowFiles);
  }

  /// <summary>The method flow a flow file holds.</summary>
  public static MethodFlow FlowOf(FlowFileDocument document, string filePath)
  {
    return new MethodFlow(StepsOf(document.Steps, filePath));
  }

  /// <summary>The external package a package file holds.</summary>
  public static ExternalPackage FromDocument(ExternalPackageFileDocument document, string filePath)
  {
    IReadOnlyList<CodeNodeFileDocument> savedNodes = document.Nodes ?? Array.Empty<CodeNodeFileDocument>();
    List<CodeNode> nodes = savedNodes.Select(node => FromDocument(node, null, filePath)).ToList();
    return new ExternalPackage(document.Name, document.Version, document.IsPlatform, nodes);
  }

  private static CodeNode NodeWithFlowFrom(CodeNodeFileDocument node, IReadOnlyDictionary<string, MethodFlow> flowsByMember, string filePath)
  {
    flowsByMember.TryGetValue(node.Key, out MethodFlow? flow);
    return FromDocument(node, flow, filePath);
  }

  private static List<T>? NullIfEmpty<T>(List<T> items)
  {
    if (items.Count == 0)
    {
      return null;
    }

    return items;
  }

  private static IReadOnlyDictionary<string, string>? NullIfEmpty(IReadOnlyDictionary<string, string> details)
  {
    if (details.Count == 0)
    {
      return null;
    }

    return details;
  }

  private static CodeNodeFileDocument ToDocument(CodeNode node)
  {
    IReadOnlyDictionary<string, string>? details = NullIfEmpty(node.Details);

    return new CodeNodeFileDocument(
      node.Key.Value,
      node.Kind,
      node.KindLabel,
      node.Name,
      node.NamespaceParent?.Value,
      node.FolderParent?.Value,
      node.Spot?.File.Value,
      node.Spot?.Line,
      details);
  }

  private static List<FlowStepFileDocument> StepDocumentsOf(IReadOnlyList<FlowStep> steps)
  {
    return steps.Select(ToDocument).ToList();
  }

  private static FlowStepFileDocument ToDocument(FlowStep step)
  {
    CodeOwner? usesOwner = step.Uses?.CodeOwner;
    List<FlowBranchFileDocument> branches = step.Branches
      .Select(branch => new FlowBranchFileDocument(branch.Label, NullIfEmpty(StepDocumentsOf(branch.Steps))))
      .ToList();

    return new FlowStepFileDocument(
      step.Key,
      step.Kind,
      usesOwner?.ComponentId?.Value,
      usesOwner?.BuildUnitId?.Value,
      usesOwner?.PackageKey,
      step.Uses?.CodeKey?.Value,
      step.Uses?.Kind,
      step.Text,
      step.Name,
      step.Line,
      NullIfEmpty(branches));
  }

  private static CodeLinkFileDocument ToDocument(Integration link)
  {
    CodeOwner targetOwner = link.Target.CodeOwner!;

    return new CodeLinkFileDocument(
      link.Source.CodeKey!.Value,
      link.Source.Kind,
      link.SourcePointId.Value,
      targetOwner.ComponentId?.Value,
      targetOwner.BuildUnitId?.Value,
      targetOwner.PackageKey,
      link.Target.CodeKey!.Value,
      link.Target.Kind,
      link.TargetPointId.Value,
      link.PatternId.Value);
  }

  private static CodeNode FromDocument(CodeNodeFileDocument node, MethodFlow? flow, string filePath)
  {
    CodeKey key = ParseKey(node.Key, filePath);
    CodeKey? namespaceParent = ParseOptionalKey(node.NamespaceParent, filePath);
    CodeKey? folderParent = ParseOptionalKey(node.FolderParent, filePath);
    CodeSpot? spot = SpotOf(node, filePath);
    return new CodeNode(key, node.Kind, node.KindLabel, node.Name, namespaceParent, folderParent, spot, details: node.Details, flow: flow);
  }

  private static List<FlowStep> StepsOf(IReadOnlyList<FlowStepFileDocument>? steps, string filePath)
  {
    IReadOnlyList<FlowStepFileDocument> saved = steps ?? Array.Empty<FlowStepFileDocument>();
    return saved.Select(step => FromDocument(step, filePath)).ToList();
  }

  private static FlowStep FromDocument(FlowStepFileDocument step, string filePath)
  {
    LinkEnd? uses = UsesOf(step, filePath);
    IReadOnlyList<FlowBranchFileDocument> savedBranches = step.Branches ?? Array.Empty<FlowBranchFileDocument>();
    List<FlowBranch> branches = savedBranches
      .Select(branch => new FlowBranch(branch.Label, StepsOf(branch.Steps, filePath)))
      .ToList();

    try
    {
      return new FlowStep(step.Key, step.Kind, uses, step.Text, step.Name, step.Line, branches);
    }
    catch (DomainRuleException exception)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} has a bad flow step: {exception.Message}", exception);
    }
  }

  // The member a member use uses, named by its owner as a link's target is; null for other steps.
  private static LinkEnd? UsesOf(FlowStepFileDocument step, string filePath)
  {
    if (step.Uses is null)
    {
      return null;
    }

    CodeOwner owner = OwnerOf(step.UsesPackage, step.UsesComponentId, step.UsesBuildUnitId, filePath);
    return CodeEnd(step.UsesKind ?? ItemKind.Member, owner, step.Uses, filePath);
  }

  // A node has a spot only when both its file and its line were saved.
  private static CodeSpot? SpotOf(CodeNodeFileDocument node, string filePath)
  {
    if (node.File is null || node.Line is null)
    {
      return null;
    }

    try
    {
      CodePath file = CodePath.Parse(node.File);
      return new CodeSpot(file, node.Line.Value);
    }
    catch (DomainRuleException exception)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} has a bad code file path: {exception.Message}", exception);
    }
  }

  private static Integration FromDocument(CodeLinkFileDocument link, CodeOwner owner, string filePath)
  {
    LinkEnd source = CodeEnd(link.SourceKind, owner, link.Source, filePath);
    CodeOwner targetOwner = TargetOwnerOf(link, filePath);
    LinkEnd target = CodeEnd(link.TargetKind, targetOwner, link.Target, filePath);
    ItemId sourcePoint = ParseId(link.SourcePoint, filePath);
    ItemId targetPoint = ParseId(link.TargetPoint, filePath);
    ItemId pattern = ParseId(link.Pattern, filePath);

    return new Integration(source, sourcePoint, target, targetPoint, pattern);
  }

  private static CodeOwner TargetOwnerOf(CodeLinkFileDocument link, string filePath)
  {
    return OwnerOf(link.TargetPackage, link.TargetComponentId, link.TargetBuildUnitId, filePath);
  }

  // The package or build unit holding a link's target or a member use's member.
  private static CodeOwner OwnerOf(string? package, string? componentIdText, string? buildUnitIdText, string filePath)
  {
    if (package is not null)
    {
      return CodeOwner.ForPackage(package);
    }

    if (componentIdText is null || buildUnitIdText is null)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} has a link or member use with no target build unit or package.");
    }

    ItemId componentId = ParseId(componentIdText, filePath);
    ItemId buildUnitId = ParseId(buildUnitIdText, filePath);
    return CodeOwner.ForBuildUnit(componentId, buildUnitId);
  }

  private static LinkEnd CodeEnd(ItemKind kind, CodeOwner owner, string keyText, string filePath)
  {
    CodeKey key = ParseKey(keyText, filePath);
    try
    {
      return LinkEnd.ForCode(kind, owner, key);
    }
    catch (ArgumentException exception)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} has a link end that isn't a type or member.", exception);
    }
  }

  /// <summary>A code key read from <paramref name="filePath"/>; a blank one is refused naming the file.</summary>
  public static CodeKey ParseKey(string text, string filePath)
  {
    try
    {
      return CodeKey.Parse(text);
    }
    catch (DomainRuleException exception)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} has a bad code key: {exception.Message}", exception);
    }
  }

  private static CodeKey? ParseOptionalKey(string? text, string filePath)
  {
    if (text is null)
    {
      return null;
    }

    return ParseKey(text, filePath);
  }

  private static ItemId ParseId(string text, string filePath)
  {
    try
    {
      return ItemId.Parse(text);
    }
    catch (DomainRuleException exception)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} has a bad ID: {exception.Message}", exception);
    }
  }
}
