using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// Names one item a plan can change: the system, a component, a build unit, an external system, a
/// code box (a node or a package), a link, a step of a member's method flow, a package group, a
/// package's place in a group, a region, or a node's place in a region.
/// </summary>
/// <param name="Kind">What kind of item it is.</param>
/// <param name="Id">The item's own ID; null for a code box or a link.</param>
/// <param name="ComponentId">The component a build unit is in; null for any other kind.</param>
/// <param name="Box">The code box, a flow step's member, or a node placed in a region; null for any other kind.</param>
/// <param name="Link">The link; null for any other kind.</param>
/// <param name="StepKey">A flow step's key in its member's flow; null for any other kind.</param>
/// <param name="PackageName">The package's name, for its place in a group; null for any other kind.</param>
public readonly record struct PlanItemRef(
  ItemKind Kind,
  ItemId? Id,
  ItemId? ComponentId,
  CodeBoxRef? Box,
  IntegrationRef? Link,
  string? StepKey = null,
  string? PackageName = null)
{
  /// <summary>
  /// The open system, by its ID.
  /// </summary>
  public static PlanItemRef ForSystem(ItemId id) => new PlanItemRef(ItemKind.System, id, null, null, null);

  /// <summary>
  /// The component with this ID.
  /// </summary>
  public static PlanItemRef ForComponent(ItemId id) => new PlanItemRef(ItemKind.Component, id, null, null, null);

  /// <summary>
  /// The build unit with this ID in the component with that ID.
  /// </summary>
  public static PlanItemRef ForBuildUnit(ItemId componentId, ItemId id) => new PlanItemRef(ItemKind.BuildUnit, id, componentId, null, null);

  /// <summary>
  /// The external system with this ID.
  /// </summary>
  public static PlanItemRef ForExternalSystem(ItemId id) => new PlanItemRef(ItemKind.ExternalSystem, id, null, null, null);

  /// <summary>
  /// The code box: a node of a build unit's code, or an external package.
  /// </summary>
  /// <param name="kind">The node's kind of item, or <see cref="ItemKind.ExternalPackage"/>.</param>
  /// <param name="box">The box.</param>
  public static PlanItemRef ForBox(ItemKind kind, CodeBoxRef box) => new PlanItemRef(kind, null, null, box, null);

  /// <summary>
  /// The link. Its kind is the kind of its source.
  /// </summary>
  public static PlanItemRef ForLink(IntegrationRef link) => new PlanItemRef(link.Source.Kind, null, null, null, link);

  /// <summary>
  /// The step with this key in the member's method flow.
  /// </summary>
  public static PlanItemRef ForFlowStep(CodeBoxRef member, string key) => new PlanItemRef(ItemKind.FlowStep, null, null, member, null, key);

  /// <summary>
  /// The package group with this ID.
  /// </summary>
  public static PlanItemRef ForPackageGroup(ItemId id) => new PlanItemRef(ItemKind.PackageGroup, id, null, null, null);

  /// <summary>
  /// The region with this ID.
  /// </summary>
  public static PlanItemRef ForRegion(ItemId id) => new PlanItemRef(ItemKind.Region, id, null, null, null);

  /// <summary>
  /// The place in a region of this node.
  /// </summary>
  public static PlanItemRef ForRegionPlacement(CodeBoxRef node) => new PlanItemRef(ItemKind.RegionPlacement, null, null, node, null);

  /// <summary>
  /// The place in a package group of the package with this name.
  /// </summary>
  public static PlanItemRef ForPackageMembership(string packageName)
  {
    return new PlanItemRef(ItemKind.PackageGroupMember, null, null, null, null, PackageName: packageName);
  }
}
