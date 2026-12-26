using System.Text.Json.Serialization;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// An item a plan entry names, or one end of a link it names. Only the parts the item's kind needs
/// are written.
/// </summary>
/// <param name="Kind">The item's kind; for a link, its source's kind.</param>
/// <param name="ComponentId">A build unit's component.</param>
/// <param name="Id">The item's own ID.</param>
/// <param name="OwnerComponentId">A code item's build unit's component.</param>
/// <param name="OwnerBuildUnitId">A code item's build unit.</param>
/// <param name="OwnerPackage">A code item's or package's package key.</param>
/// <param name="CodeKey">A code item's key, or the key of the member a flow step is in.</param>
/// <param name="Link">A link's ends, points and pattern.</param>
/// <param name="StepKey">A flow step's key in its member's flow.</param>
/// <param name="PackageName">The package a group membership names, by name.</param>
/// <param name="Node">The node whose place in a region it is.</param>
public sealed record PlanItemFileDocument(
  ItemKind Kind,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ComponentId = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Id = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? OwnerComponentId = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? OwnerBuildUnitId = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? OwnerPackage = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CodeKey = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PlanLinkFileDocument? Link = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? StepKey = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? PackageName = null,
  [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PlacedNodeFileDocument? Node = null);
