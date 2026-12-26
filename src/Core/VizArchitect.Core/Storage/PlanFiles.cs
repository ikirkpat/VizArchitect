using VizArchitect.Core.Planning;
using VizArchitect.Core.Planning.Entries;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// Turns a plan into its file document and back, entries included.
/// </summary>
public static class PlanFiles
{
  /// <summary>
  /// The document saved as <c>plans/&lt;id&gt;.vap</c>.
  /// </summary>
  /// <param name="plan">The plan.</param>
  /// <param name="systemFile">The path of the system's file from the plan file.</param>
  public static PlanFileDocument ToDocument(Plan plan, string systemFile)
  {
    return new PlanFileDocument(
      plan.Id.Value,
      systemFile,
      plan.Title,
      plan.Description,
      plan.Links,
      plan.CreatedAt,
      plan.UpdatedAt,
      plan.Entries.Select(ToDocument).ToList());
  }

  /// <summary>
  /// The plan a document holds, with the ID already read from it. Entries aren't checked against
  /// the system here: one that no longer lines up is flagged when the plan is shown.
  /// </summary>
  /// <exception cref="DomainRuleException">An entry names an item with an ID or key that isn't valid.</exception>
  public static Plan FromDocument(PlanFileDocument document, ItemId id, PlanPlace place)
  {
    IReadOnlyList<string> links = document.Links ?? Array.Empty<string>();
    IReadOnlyList<PlanEntryFileDocument> savedEntries = document.Entries ?? Array.Empty<PlanEntryFileDocument>();
    List<PlanEntry> entries = savedEntries.Select(FromDocument).ToList();
    return new Plan(id, document.Title, document.Description, links, document.CreatedAt, document.UpdatedAt, entries, place);
  }

  private static PlanEntryFileDocument ToDocument(PlanEntry entry)
  {
    IReadOnlyDictionary<string, string?>? fields = entry.Fields.Count > 0 ? entry.Fields : null;
    return new PlanEntryFileDocument(entry.Change, ToDocument(entry.Item), fields);
  }

  private static PlanEntry FromDocument(PlanEntryFileDocument document)
  {
    PlanItemRef item = FromDocument(document.Item);
    IReadOnlyDictionary<string, string?> fields = document.Fields ?? new Dictionary<string, string?>();
    return PlanEntry.For(item, document.Change, fields);
  }

  /// <summary>
  /// An item as a plan file names it.
  /// </summary>
  internal static PlanItemFileDocument ToDocument(PlanItemRef item)
  {
    if (item.Link is not null)
    {
      Integration link = item.Link;
      PlanLinkFileDocument linkDocument = new PlanLinkFileDocument(
        ToDocument(PlanItemRef.ForEnd(link.Source)),
        link.SourcePointId.Value,
        ToDocument(PlanItemRef.ForEnd(link.Target)),
        link.TargetPointId.Value,
        link.PatternId.Value);
      return new PlanItemFileDocument(item.Kind, Link: linkDocument);
    }

    CodeOwner? owner = item.CodeOwner;
    return new PlanItemFileDocument(
      item.Kind,
      item.ComponentId?.Value,
      item.Id?.Value,
      owner?.ComponentId?.Value,
      owner?.BuildUnitId?.Value,
      owner?.PackageKey,
      item.CodeKey?.Value,
      StepKey: item.StepKey,
      PackageName: item.PackageName,
      Node: item.Node is null ? null : RegionFiles.ToDocument(item.Node));
  }

  /// <summary>
  /// The item a plan file names.
  /// </summary>
  /// <exception cref="DomainRuleException">It has an ID or key that isn't valid.</exception>
  internal static PlanItemRef FromDocument(PlanItemFileDocument document)
  {
    if (document.Link is not null)
    {
      PlanLinkFileDocument link = document.Link;
      Integration integration = new Integration(
        FromDocument(link.Source).ToEnd(),
        ItemId.Parse(link.SourcePoint),
        FromDocument(link.Target).ToEnd(),
        ItemId.Parse(link.TargetPoint),
        ItemId.Parse(link.Pattern));
      return PlanItemRef.ForLink(integration);
    }

    if (document.Node is not null)
    {
      return PlanItemRef.ForRegionPlacement(RegionFiles.FromDocument(document.Node));
    }

    if (document.CodeKey is not null && document.StepKey is not null)
    {
      return PlanItemRef.ForFlowStep(OwnerOf(document), CodeKey.Parse(document.CodeKey), document.StepKey);
    }

    if (document.CodeKey is not null)
    {
      return PlanItemRef.ForCode(document.Kind, OwnerOf(document), CodeKey.Parse(document.CodeKey));
    }

    return document.Kind switch
    {
      ItemKind.ExternalPackage => PlanItemRef.ForPackage(document.OwnerPackage!),
      ItemKind.BuildUnit => PlanItemRef.ForBuildUnit(IdOf(document.ComponentId), IdOf(document.Id)),
      ItemKind.Component => PlanItemRef.ForComponent(IdOf(document.Id)),
      ItemKind.ExternalSystem => PlanItemRef.ForExternalSystem(IdOf(document.Id)),
      ItemKind.PackageGroup => PlanItemRef.ForPackageGroup(IdOf(document.Id)),
      ItemKind.Region => PlanItemRef.ForRegion(IdOf(document.Id)),
      ItemKind.PackageGroupMember => PlanItemRef.ForPackageMembership(document.PackageName ?? string.Empty),
      _ => PlanItemRef.ForSystem(IdOf(document.Id)),
    };
  }

  private static CodeOwner OwnerOf(PlanItemFileDocument document)
  {
    if (document.OwnerPackage is not null)
    {
      return CodeOwner.ForPackage(document.OwnerPackage);
    }

    return CodeOwner.ForBuildUnit(IdOf(document.OwnerComponentId), IdOf(document.OwnerBuildUnitId));
  }

  private static ItemId IdOf(string? text) => ItemId.Parse(text ?? string.Empty);
}
