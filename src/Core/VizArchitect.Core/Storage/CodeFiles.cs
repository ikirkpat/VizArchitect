using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Maps generated code between Core's types and the code and external package file shapes. A bad
/// key, ID or kind becomes a <see cref="SystemFolderException"/> naming the file.
/// </summary>
internal static class CodeFiles
{
  /// <summary>A build unit's generated contents, as its code file holds them.</summary>
  public static BuildUnitCodeFileDocument ToDocument(BuildUnit buildUnit, BuildUnitCode code)
  {
    List<CodeNodeFileDocument> nodes = code.Nodes.Select(ToDocument).ToList();
    List<CodeLinkFileDocument> links = code.Links.Select(ToDocument).ToList();

    return new BuildUnitCodeFileDocument(
      buildUnit.ComponentId.Value,
      buildUnit.Id.Value,
      code.LastGeneratedAt,
      code.CodeProblem,
      nodes,
      links);
  }

  /// <summary>An external package, as its file holds it.</summary>
  public static ExternalPackageFileDocument ToDocument(ExternalPackage package)
  {
    List<CodeNodeFileDocument> nodes = package.Nodes.Select(ToDocument).ToList();
    return new ExternalPackageFileDocument(package.Name, package.Version, package.IsPlatform, nodes);
  }

  /// <summary>The generated contents a code file holds.</summary>
  public static BuildUnitCode FromDocument(BuildUnitCodeFileDocument document, CodeOwner owner, string filePath)
  {
    IReadOnlyList<CodeNodeFileDocument> savedNodes = document.Nodes ?? Array.Empty<CodeNodeFileDocument>();
    IReadOnlyList<CodeLinkFileDocument> savedLinks = document.Links ?? Array.Empty<CodeLinkFileDocument>();
    List<CodeNode> nodes = savedNodes.Select(node => FromDocument(node, filePath)).ToList();
    List<Integration> links = savedLinks.Select(link => FromDocument(link, owner, filePath)).ToList();

    return new BuildUnitCode(document.LastGeneratedAt, document.CodeProblem, nodes, links);
  }

  /// <summary>The external package a package file holds.</summary>
  public static ExternalPackage FromDocument(ExternalPackageFileDocument document, string filePath)
  {
    IReadOnlyList<CodeNodeFileDocument> savedNodes = document.Nodes ?? Array.Empty<CodeNodeFileDocument>();
    List<CodeNode> nodes = savedNodes.Select(node => FromDocument(node, filePath)).ToList();
    return new ExternalPackage(document.Name, document.Version, document.IsPlatform, nodes);
  }

  private static CodeNodeFileDocument ToDocument(CodeNode node)
  {
    return new CodeNodeFileDocument(
      node.Key.Value,
      node.Kind,
      node.KindLabel,
      node.Name,
      node.NamespaceParent?.Value,
      node.FolderParent?.Value,
      node.Spot?.File.Value,
      node.Spot?.Line);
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

  private static CodeNode FromDocument(CodeNodeFileDocument node, string filePath)
  {
    CodeKey key = ParseKey(node.Key, filePath);
    CodeKey? namespaceParent = ParseOptionalKey(node.NamespaceParent, filePath);
    CodeKey? folderParent = ParseOptionalKey(node.FolderParent, filePath);
    CodeSpot? spot = SpotOf(node, filePath);
    return new CodeNode(key, node.Kind, node.KindLabel, node.Name, namespaceParent, folderParent, spot);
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
    if (link.TargetPackage is not null)
    {
      return CodeOwner.ForPackage(link.TargetPackage);
    }

    if (link.TargetComponentId is null || link.TargetBuildUnitId is null)
    {
      throw new SystemFolderException($"{Path.GetFileName(filePath)} has a link with no target build unit or package.");
    }

    ItemId componentId = ParseId(link.TargetComponentId, filePath);
    ItemId buildUnitId = ParseId(link.TargetBuildUnitId, filePath);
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

  private static CodeKey ParseKey(string text, string filePath)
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
