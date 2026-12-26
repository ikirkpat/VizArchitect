using VizArchitect.Core.Planning;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// The level an opened region shows: every node placed in it or in a region nested in it, whichever level
/// it's usually on, and the lines between them. Nothing outside the region is shown.
/// </summary>
public sealed partial class CodeMapBuilder
{
  private CodeMap BuildRegionLevel(ItemId regionId)
  {
    Region opened = system.RegionWithId(regionId);
    RegionNesting nesting = new RegionNesting(system.Regions);
    List<PlacedNode> nodes = system.Regions
      .Where(region => nesting.IsNestedIn(region.Id, regionId))
      .Prepend(opened)
      .SelectMany(region => region.Nodes)
      .ToList();

    List<CodeMapBox> boxes = nodes.SelectMany(BoxesOfPlaced).ToList();
    AddLines(nodes.SelectMany(OwnersIn).ToHashSet(), end => DeepestShownBoxOf(end) is not null, _ => null);
    AddSavedLinksBetweenShown();
    return new CodeMap(boxes, lines.All(), PathToRegion(opened, nesting));
  }

  // A placed node's box, as its own level draws it: one per version for a package, and none for a node
  // that isn't here now or whose kind is hidden.
  private IReadOnlyList<CodeMapBox> BoxesOfPlaced(PlacedNode node)
  {
    if (node.PackageName is string packageName)
    {
      return OwnersOfPackage(packageName).Where(IsShownOwner).Select(ViewedOwnerBox).ToList();
    }

    CodeMapBox? box = node.Key is null ? BoxOfPlacedItem(node.Owner!) : BoxOfPlacedCode(node.Owner!, node.Key);
    if (box is null)
    {
      return Array.Empty<CodeMapBox>();
    }

    shownInside.Add(box.Key);
    return new[] { box };
  }

  private CodeMapBox? BoxOfPlacedItem(CodeOwner owner)
  {
    if (owner.IsBuildUnit)
    {
      return index.Has(owner) ? ViewedOwnerBox(owner) : null;
    }

    if (owner.IsComponent)
    {
      Component? component = system.Components.FirstOrDefault(candidate => candidate.Id == owner.ComponentId);

      // It opens as its own level, and doesn't expand in place.
      return component is null ? null : SystemLevelComponentBox(component) with { CanExpand = false };
    }

    if (owner.IsPackageGroup)
    {
      PackageGroup? group = system.PackageGroups.FirstOrDefault(candidate => candidate.Id == owner.PackageGroupId);
      return group is null || !query.ShowsExternalPackages ? null : PlacedGroupBox(group);
    }

    ExternalSystem? external = system.ExternalSystems.FirstOrDefault(candidate => candidate.Id == owner.ExternalSystemId);
    return external is null ? null : WorldLevelBox(owner, external.Name, PlanChangeTree.ExternalSystemKindLabel, CodeOwnership.External);
  }

  private CodeMapBox? BoxOfPlacedCode(CodeOwner owner, CodeKey key)
  {
    if (index.NodeOf(owner, key) is not CodeNode node || !IsShownOwner(owner))
    {
      return null;
    }

    CodeMapBox box = NodeBox(owner, node, ScopeOwnershipOf(owner), false, Array.Empty<CodeMapBox>());
    bool isExpanded = box.CanExpand && query.Expanded.Contains(box.Key);
    return isExpanded ? box with { IsExpanded = true, Children = ChildBoxesOf(owner, key) } : box;
  }

  // Its packages get boxes only while it's open, so lines to them end at the group while it's closed.
  private CodeMapBox PlacedGroupBox(PackageGroup group)
  {
    if (!query.Expanded.Contains(GroupBoxKey(group.Id)))
    {
      return GroupBox(group, Array.Empty<CodeMapBox>());
    }

    List<CodeMapBox> packages = group.PackageNames
      .SelectMany(OwnersOfPackage)
      .Where(IsShownOwner)
      .Select(ViewedOwnerBox)
      .ToList();
    return GroupBox(group, packages);
  }

  private IEnumerable<CodeOwner> OwnersOfPackage(string name)
  {
    return system.ExternalPackages
      .Where(package => string.Equals(package.Name, name, StringComparison.OrdinalIgnoreCase))
      .Select(package => CodeOwner.ForPackage(package.Key));
  }

  // The build units and packages whose code is in a placed node.
  private IEnumerable<CodeOwner> OwnersIn(PlacedNode node)
  {
    if (node.PackageName is string packageName)
    {
      return OwnersOfPackage(packageName);
    }

    CodeOwner owner = node.Owner!;
    if (owner.IsComponent)
    {
      return system.Components
        .Where(component => component.Id == owner.ComponentId)
        .SelectMany(component => component.BuildUnits)
        .Select(buildUnit => CodeOwner.ForBuildUnit(buildUnit.ComponentId, buildUnit.Id));
    }

    if (owner.IsPackageGroup)
    {
      return system.PackageGroups
        .Where(group => group.Id == owner.PackageGroupId)
        .SelectMany(group => group.PackageNames)
        .SelectMany(OwnersOfPackage);
    }

    return owner.IsExternalSystem ? Array.Empty<CodeOwner>() : new[] { owner };
  }

  // The links made by hand whose build units or external systems both have a box here.
  private void AddSavedLinksBetweenShown()
  {
    foreach (Integration link in system.Integrations)
    {
      if (ShownItemBoxOf(link.Source) is CodeBoxKey from && ShownItemBoxOf(link.Target) is CodeBoxKey to)
      {
        lines.AddSaved(from, to, link);
      }
    }
  }

  private CodeBoxKey? ShownItemBoxOf(LinkEnd end)
  {
    CodeOwner? owner = end.Kind switch
    {
      ItemKind.BuildUnit => CodeOwner.ForBuildUnit(end.ComponentId!, end.Id!),
      ItemKind.ExternalSystem => CodeOwner.ForExternalSystem(end.Id!),
      _ => null,
    };
    if (owner is null)
    {
      return null;
    }

    CodeBoxKey box = new CodeBoxKey(owner, null);
    return shownInside.Contains(box) ? box : null;
  }

  // Each region around the opened one, from the outside in, then itself.
  private List<CodeCrumb> PathToRegion(Region opened, RegionNesting nesting)
  {
    List<CodeCrumb> path = new List<CodeCrumb>();
    ItemId? id = opened.Id;
    while (id is not null)
    {
      Region region = system.RegionWithId(id);
      path.Insert(0, new CodeCrumb(region.Name, CodeScope.ForBox(RegionBoxKey(id))));
      id = nesting.ParentOf(id);
    }

    return path;
  }
}
