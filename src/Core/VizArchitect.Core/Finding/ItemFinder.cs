using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Finding;

/// <summary>
/// Finds the system's components, build units, their code and its regions by part of a name, best match first:
/// the more of a name the search covers, the better. Among equal matches, the level's own boxes
/// come first, then the items inside them, then, when asked, everything else. Code follows the
/// grouping asked for. External packages aren't searched. Read only.
/// </summary>
public static class ItemFinder
{
  /// <summary>The most items one search gives, so a short search stays quick to show.</summary>
  public const int MaxResults = 200;

  /// <summary>
  /// The items whose name has <paramref name="search"/> in it, ignoring case and the spaces around
  /// it, by <see cref="MatchPercentOf"/>, highest first; then in the order <see cref="FoundPlace"/>
  /// lists them, and then in the system's order. Nothing for a blank search.
  /// </summary>
  /// <param name="system">The system searched.</param>
  /// <param name="index">The system's code, indexed.</param>
  /// <param name="search">Part of the names wanted.</param>
  /// <param name="scope">The level being looked at: null, or the system's own scope, for the system's own level.</param>
  /// <param name="searchesEntireSystem">Whether items outside the level are found too.</param>
  /// <param name="grouping">How build units' code is grouped, for where each item is placed.</param>
  /// <param name="kinds">Only items of these kinds are found; null finds every kind.</param>
  /// <param name="showsRegions">Whether regions are found.</param>
  public static IReadOnlyList<FoundItem> Find(
    SoftwareSystem system,
    CodeIndex index,
    string search,
    CodeScope? scope,
    bool searchesEntireSystem,
    CodeGrouping grouping,
    IReadOnlyCollection<ItemKind>? kinds = null,
    bool showsRegions = false)
  {
    string text = search.Trim();
    if (text.Length == 0)
    {
      return Array.Empty<FoundItem>();
    }

    CodeScope? level = scope == CodeScope.ForSystem() ? null : scope;
    Search run = new Search(system, index, text, level, grouping, kinds, showsRegions);
    return run.Items()
      .Where(item => searchesEntireSystem || item.Place != FoundPlace.ElsewhereInSystem)
      .OrderByDescending(item => MatchPercentOf(text, item.Name))
      .ThenBy(item => item.Place)
      .Take(MaxResults)
      .ToList();
  }

  /// <summary>
  /// How much of a name a search covers, as a whole percentage: 100 when the search is the whole
  /// name, less the more of the name it leaves out. Ignores the spaces around the search.
  /// </summary>
  public static int MatchPercentOf(string search, string name)
  {
    if (name.Length == 0)
    {
      return 0;
    }

    double covered = (double)search.Trim().Length / name.Length;
    return (int)Math.Round(Math.Min(covered, 1) * 100);
  }

  // One search: walks every component, its build units and their code, then the regions, keeping the
  // matches.
  private sealed class Search
  {
    private readonly SoftwareSystem system;
    private readonly CodeIndex index;
    private readonly string text;
    private readonly CodeScope? scope;
    private readonly CodeGrouping grouping;
    private readonly IReadOnlyCollection<ItemKind>? kinds;
    private readonly bool showsRegions;
    private readonly List<FoundItem> found = new List<FoundItem>();

    public Search(
      SoftwareSystem system,
      CodeIndex index,
      string text,
      CodeScope? scope,
      CodeGrouping grouping,
      IReadOnlyCollection<ItemKind>? kinds,
      bool showsRegions)
    {
      this.system = system;
      this.index = index;
      this.text = text;
      this.scope = scope;
      this.grouping = grouping;
      this.kinds = kinds;
      this.showsRegions = showsRegions;
    }

    public List<FoundItem> Items()
    {
      foreach (Component component in system.Components)
      {
        AddComponent(component);
      }

      if (showsRegions && Wants(ItemKind.Region))
      {
        AddRegions();
      }

      return found;
    }

    private void AddComponent(Component component)
    {
      if (Wants(ItemKind.Component) && IsMatch(component.Name))
      {
        FoundPlace place = PlaceInRegion(PlacedNode.ForComponent(component.Id))
          ?? (scope is null ? FoundPlace.CurrentLevel : FoundPlace.ElsewhereInSystem);
        CodeScope? level = LevelFor(place, null);
        found.Add(new FoundItem(component.Name, CodeMapBuilder.ComponentKindLabel, Array.Empty<string>(), place, level, component.Id, null));
      }

      if (!WantsBelowComponents())
      {
        return;
      }

      foreach (BuildUnit buildUnit in component.BuildUnits)
      {
        AddBuildUnit(component, buildUnit);
      }
    }

    private void AddBuildUnit(Component component, BuildUnit buildUnit)
    {
      List<string> context = new List<string> { component.Name };
      if (Wants(ItemKind.BuildUnit) && IsMatch(buildUnit.Name))
      {
        FoundPlace place = PlaceInRegion(PlacedNode.ForBuildUnit(component.Id, buildUnit.Id)) ?? PlaceOfBuildUnit(component.Id);
        CodeScope? level = LevelFor(place, CodeScope.ForComponent(component.Id));
        found.Add(new FoundItem(buildUnit.Name, CodeMapBuilder.BuildUnitKindLabel, context, place, level, buildUnit.Id, null, null, component.Id));
      }

      CodeOwner owner = CodeOwner.ForBuildUnit(component.Id, buildUnit.Id);
      List<string> codeContext = context.Append(buildUnit.Name).ToList();
      AddNodesUnder(owner, null, new List<CodeKey>(), codeContext);
    }

    // Every node inside a node (or at the top of a build unit, for a null key), at any depth.
    private void AddNodesUnder(CodeOwner owner, CodeKey? parentKey, List<CodeKey> ancestors, List<string> context)
    {
      foreach (CodeNode node in index.ChildrenOf(owner, parentKey, grouping))
      {
        if (Wants(SoftwareSystem.ItemKindOf(node.Kind)) && IsMatch(node.Name))
        {
          FoundPlace place = PlaceInRegion(PlacedNode.ForCode(owner, node.Key)) ?? PlaceOfNode(owner, parentKey, ancestors);
          CodeScope? level = LevelFor(place, CodeScope.ForBox(new CodeBoxKey(owner, parentKey)));
          CodeBoxKey box = new CodeBoxKey(owner, node.Key);
          found.Add(new FoundItem(node.Name, node.KindLabel, context, place, level, null, box, node.Kind));
        }

        List<CodeKey> nodeAncestors = ancestors.Append(node.Key).ToList();
        List<string> nodeContext = context.Append(node.Name).ToList();
        AddNodesUnder(owner, node.Key, nodeAncestors, nodeContext);
      }
    }

    private void AddRegions()
    {
      RegionNesting nesting = new RegionNesting(system.Regions);
      foreach (Region region in system.Regions.Where(region => IsMatch(region.Name)))
      {
        MapLevelKey shownOn = RegionLevels.LevelShowing(region.Id, system);
        FoundPlace place = PlaceOfRegion(region.Id, shownOn, nesting);
        CodeScope? level = LevelFor(place, ScopeOf(shownOn));
        CodeBoxKey box = new CodeBoxKey(CodeOwner.ForRegion(region.Id), null);
        found.Add(new FoundItem(region.Name, CodeMapBuilder.RegionKindLabel, NamesAround(region.Id, nesting), place, level, null, box));
      }
    }

    // The names of the regions around one, from the outermost in.
    private List<string> NamesAround(ItemId regionId, RegionNesting nesting)
    {
      List<string> names = new List<string>();
      ItemId? parentId = nesting.ParentOf(regionId);
      while (parentId is not null)
      {
        names.Insert(0, system.RegionWithId(parentId).Name);
        parentId = nesting.ParentOf(parentId);
      }

      return names;
    }

    private FoundPlace PlaceOfRegion(ItemId regionId, MapLevelKey shownOn, RegionNesting nesting)
    {
      if (scope?.Box?.Owner.RegionId is ItemId scopeId)
      {
        bool isInScope = nesting.IsNestedIn(regionId, scopeId);
        return PlaceIn(isInScope, nesting.ParentOf(regionId) == scopeId);
      }

      if (shownOn == (scope?.Level ?? MapLevelKey.ForSystem()))
      {
        return FoundPlace.CurrentLevel;
      }

      if (shownOn.ComponentId is not null)
      {
        return PlaceOfBuildUnit(shownOn.ComponentId);
      }

      if (shownOn.Owner is not CodeOwner owner)
      {
        return FoundPlace.ElsewhereInSystem;
      }

      List<CodeKey> ancestors = shownOn.Key is null ? new List<CodeKey>() : index.AncestorsOf(owner, shownOn.Key, grouping).Append(shownOn.Key).ToList();
      return PlaceOfNode(owner, shownOn.Key, ancestors);
    }

    // Where a node is from inside the region being looked at; null when the level isn't a region's.
    private FoundPlace? PlaceInRegion(PlacedNode node)
    {
      if (scope?.Box?.Owner.RegionId is not ItemId scopeId)
      {
        return null;
      }

      return PlaceIn(system.IsInRegion(node, scopeId), system.RegionOf(node)?.Id == scopeId);
    }

    private static FoundPlace PlaceIn(bool isInside, bool isDirectlyInside)
    {
      if (isDirectlyInside)
      {
        return FoundPlace.CurrentLevel;
      }

      return isInside ? FoundPlace.InsideCurrentLevel : FoundPlace.ElsewhereInSystem;
    }

    // A box of the level being looked at is gone to there, not on another level that draws it too.
    private CodeScope? LevelFor(FoundPlace place, CodeScope? ownLevel) => place == FoundPlace.CurrentLevel ? scope : ownLevel;

    private static CodeScope? ScopeOf(MapLevelKey level)
    {
      if (level.IsWorld)
      {
        return CodeScope.ForWorld();
      }

      if (level.ComponentId is not null)
      {
        return CodeScope.ForComponent(level.ComponentId);
      }

      return level.Owner is null ? null : CodeScope.ForBox(new CodeBoxKey(level.Owner, level.Key));
    }

    private bool Wants(ItemKind kind) => kinds is null || kinds.Contains(kind);

    // A search for components or regions only needn't walk every build unit's code.
    private bool WantsBelowComponents() => kinds is null || kinds.Any(kind => kind is not (ItemKind.Component or ItemKind.Region));

    private FoundPlace PlaceOfBuildUnit(ItemId componentId)
    {
      if (scope is null)
      {
        return FoundPlace.InsideCurrentLevel;
      }

      if (scope.ComponentId == componentId)
      {
        return FoundPlace.CurrentLevel;
      }

      return FoundPlace.ElsewhereInSystem;
    }

    // A node is on the level when the level shows the inside of its parent, and inside it when
    // the level's box holds it at any depth.
    private FoundPlace PlaceOfNode(CodeOwner owner, CodeKey? parentKey, List<CodeKey> ancestors)
    {
      if (scope is null || scope.ComponentId == owner.ComponentId)
      {
        return FoundPlace.InsideCurrentLevel;
      }

      CodeBoxKey? scopeBox = scope.Box;
      if (scopeBox is null || scopeBox.Owner != owner)
      {
        return FoundPlace.ElsewhereInSystem;
      }

      if (scopeBox.Key == parentKey)
      {
        return FoundPlace.CurrentLevel;
      }

      if (scopeBox.Key is null || ancestors.Contains(scopeBox.Key))
      {
        return FoundPlace.InsideCurrentLevel;
      }

      return FoundPlace.ElsewhereInSystem;
    }

    private bool IsMatch(string name) => name.Contains(text, StringComparison.OrdinalIgnoreCase);
  }
}
