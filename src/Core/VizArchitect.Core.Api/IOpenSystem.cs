using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// The system being worked on, with its unsaved work. Every edit is kept here until
/// <see cref="Save"/>. Write methods return nothing: screens re-read <see cref="Current"/> when
/// <see cref="Changed"/> is raised.
/// </summary>
public interface IOpenSystem
{
  /// <summary>
  /// Raised after every edit, save and code location change.
  /// </summary>
  event EventHandler<OpenSystemChangedEventArgs>? Changed;

  /// <summary>
  /// Raised after the system was read again because another app saved to its folder, just after
  /// <see cref="Changed"/>. It happens only while there's no unsaved work. Raised on the thread
  /// that opened the system.
  /// </summary>
  event EventHandler? FolderChanged;

  /// <summary>
  /// Raised after a note is written in the open plan, and after notes another app wrote there are
  /// read; screens read the threads again. Never raised with <see cref="Changed"/>: notes aren't
  /// unsaved work. Raised on the thread that opened the system.
  /// </summary>
  event EventHandler? NotesChanged;

  /// <summary>
  /// The system as it is now, with every unsaved edit.
  /// </summary>
  SystemDto Current { get; }

  /// <summary>
  /// The system folder's full path, or null for a system never saved.
  /// </summary>
  string? FolderPath { get; }

  /// <summary>
  /// Whether there's work not saved yet.
  /// </summary>
  bool HasUnsavedChanges { get; }

  /// <summary>
  /// Who holds the edit lock, or null when nobody does. Re-read it when <see cref="Changed"/> is
  /// raised: it's raised when the holder changes.
  /// </summary>
  EditLockDto? EditLock { get; }

  /// <summary>
  /// Whether this open system can change the system: no other app that's still working holds the
  /// edit lock.
  /// </summary>
  bool CanEdit { get; }

  /// <summary>
  /// Where the system's code is on this machine (the code location in use), or null.
  /// </summary>
  string? CodeLocation { get; }

  /// <summary>
  /// Both code locations and which one is used.
  /// </summary>
  CodeLocationsDto CodeLocations { get; }

  /// <summary>
  /// The language adapters a build unit can use to read its code.
  /// </summary>
  IReadOnlyList<LanguageAdapterDto> LanguageAdapters { get; }

  /// <summary>
  /// The integration patterns of the built-in catalog, in catalog order: what lines can be labeled
  /// with.
  /// </summary>
  IReadOnlyList<IntegrationPatternDto> IntegrationPatterns { get; }

  /// <summary>
  /// Whether code is being generated now.
  /// </summary>
  bool IsGenerating { get; }

  /// <summary>
  /// What one code level of the map shows: Core works out which boxes show and how links roll up;
  /// the app draws what comes back.
  /// Safe to call from any thread: it shows the system as of the last <see cref="Changed"/>.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such component, build unit, package or node, or the read is
  /// <see cref="CodeMapRequest.DiffsOnly"/> with no plan open.
  /// </exception>
  CodeMapDto CodeMapFor(CodeMapRequest request);

  /// <summary>
  /// A member's method flow: a tree starting at the member, fanning out to its steps in the order
  /// they're written, with each used member of the system expanded into its own steps, an arrow
  /// back for a member already further up, and external members as leaves. Offered for a member
  /// whose box has <see cref="CodeBoxDto.HasFlow"/>.
  /// Safe to call from any thread: it shows the system as of the last <see cref="Changed"/>.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such member, its build unit hasn't been refreshed since flows were read, it has
  /// no flow, or the read is <see cref="MethodFlowRequest.DiffsOnly"/> with no plan open.
  /// </exception>
  MethodFlowDto MethodFlowFor(MethodFlowRequest request);

  /// <summary>
  /// View → Find: the components, build units, code and, when asked, regions whose name has the search text in it, the
  /// level's own boxes first, then the items inside them, then, when asked, the rest of the system.
  /// External packages aren't searched. At most a few hundred items.
  /// Safe to call from any thread: it shows the system as of the last <see cref="Changed"/>.
  /// </summary>
  IReadOnlyList<FoundItemDto> Find(FindRequest request);

  /// <summary>
  /// Turns a path the user typed or picked into a code path inside <see cref="CodeLocation"/>.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no code location, or the path is outside it.</exception>
  CodePath CodePathFor(string text);

  /// <summary>
  /// The source integration points every item of this kind has, in the order they're shown.
  /// </summary>
  IReadOnlyList<SourcePointDto> SourcePointsOn(ItemKind kind);

  /// <summary>
  /// What a link started from <paramref name="sourcePointId"/> on <paramref name="source"/> can
  /// reach: the pairs it can go through, and whether each other build unit in the component can be
  /// its target, and if not, why.
  /// Safe to call from any thread: it shows the system as of the last <see cref="Changed"/>.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such item or source point, or the point isn't on the item's kind.
  /// </exception>
  LinkTargetsDto LinkTargetsFor(LinkEndRef source, ItemId sourcePointId);

  /// <summary>
  /// Changes the system's ID, name and description.
  /// </summary>
  /// <exception cref="DomainRuleException">The name is blank.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void EditSystemDetails(ItemId id, string name, string? description);

  /// <summary>
  /// Adds a system the open system talks to.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// The name is blank, or the open system or another external system has the ID or name.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void AddExternalSystem(ItemId id, string name, string? description);

  /// <summary>
  /// The pastel colors to offer for a region, in order.
  /// </summary>
  IReadOnlyList<RegionColor> RegionPastels { get; }

  /// <summary>
  /// A color to suggest for a new region on this map level: a random pastel no region there uses, or
  /// any pastel when they're all used. Safe to call from any thread.
  /// </summary>
  RegionColor RegionColorFor(CodeScopeRef level);

  /// <summary>
  /// Adds a region with nothing in it.
  /// </summary>
  /// <param name="id">The region's ID.</param>
  /// <param name="name">The region's name.</param>
  /// <param name="description">An optional description.</param>
  /// <param name="shape">Its shape.</param>
  /// <param name="isHollow">Whether it has an empty middle.</param>
  /// <param name="color">The color picked for it; null picks one as <see cref="RegionColorFor"/> does.</param>
  /// <param name="parentId">The region to nest it in; null for none.</param>
  /// <param name="surroundedById">The hollow region to put it in the middle of; null for none. Not with a parent.</param>
  /// <param name="level">The map level it's made on.</param>
  /// <param name="arrangement">How to arrange it there; null leaves it to the map's layout.</param>
  /// <exception cref="DomainRuleException">
  /// The name is blank, another region has the ID or name, or there's no such parent.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void AddRegion(
    ItemId id,
    string name,
    string? description,
    RegionShape shape,
    bool isHollow,
    RegionColor? color,
    ItemId? parentId,
    ItemId? surroundedById,
    CodeScopeRef level,
    RegionArrangementDto? arrangement);

  /// <summary>
  /// Changes a region's ID, name, description, shape and color. Everything in it, and its connections and
  /// arrangements, follow a new ID. One made solid lets go of the region it surrounds.
  /// </summary>
  /// <param name="currentId">The region's ID now.</param>
  /// <param name="id">Its new ID, or the same one.</param>
  /// <param name="name">Its name.</param>
  /// <param name="description">An optional description.</param>
  /// <param name="shape">Its shape; null for a sub-region, and only then.</param>
  /// <param name="isHollow">Whether it has an empty middle.</param>
  /// <param name="color">Its color.</param>
  /// <exception cref="DomainRuleException">
  /// There's no such region, the name is blank, another region has the ID or name, or the shape
  /// doesn't suit it. Nothing was changed.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void EditRegion(ItemId currentId, ItemId id, string name, string? description, RegionShape? shape, bool isHollow, RegionColor color);

  /// <summary>
  /// Changes only a region's color.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such region. Nothing was changed.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void SetRegionColor(ItemId id, RegionColor color);

  /// <summary>
  /// Removes a region, without asking, with the regions nested in it and all their connections. Their nodes
  /// go to the region around it, or to none. The region it surrounds stays.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such region. Nothing was changed.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void RemoveRegion(ItemId id);

  /// <summary>
  /// What removing these regions would remove with them. Safe to call from any thread.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no region with one of the IDs.</exception>
  RegionRemovalCheckDto RegionRemovalCheckFor(IReadOnlyList<ItemId> regionIds);

  /// <summary>
  /// Puts nodes and regions in a region, or takes them out of theirs, as one change. A node leaves the
  /// region it was in, and what's inside it leaves its own; a region takes what's in it along, and its
  /// saved arrangements go. Connections between regions that end up one inside the other are removed.
  /// What a node belongs to in the system never changes.
  /// </summary>
  /// <param name="items">The boxes of the nodes and regions. A package's box stands for every version.</param>
  /// <param name="regionId">The region they go in; null to take them out.</param>
  /// <param name="level">The map level it's made on.</param>
  /// <param name="places">How to arrange regions there; each replaces the region's saved arrangement.</param>
  /// <exception cref="DomainRuleException">
  /// The move is refused, as <see cref="MoveToRegionCheckFor"/> says. Nothing was changed.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void MoveToRegion(IReadOnlyList<CodeBoxRef> items, ItemId? regionId, CodeScopeRef level, IReadOnlyList<RegionPlaceDto> places);

  /// <summary>
  /// Moves, resizes and turns regions on a map level, as one change.
  /// </summary>
  /// <param name="level">The map level.</param>
  /// <param name="places">
  /// The arrangements, each replacing the region's saved one there; what one leaves out is automatic. A
  /// surrounded region's width and height are saved as the middle of the one around it, which keeps its
  /// size when they're left out, and an X and Y take it out of the middle. A sub-region only takes a share.
  /// </param>
  /// <exception cref="DomainRuleException">
  /// A region isn't there, or an arrangement doesn't suit it. Nothing was changed.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void ArrangeRegions(CodeScopeRef level, IReadOnlyList<RegionPlaceDto> places);

  /// <summary>
  /// Clears how regions are arranged on a map level, as one change, so the map's layout places them,
  /// unturned and fitted to what they hold. A region stays around the one in its middle, and
  /// sub-regions stay fitted, in the order they were added. Changes nothing when none is arranged there.
  /// </summary>
  /// <param name="level">The map level.</param>
  /// <param name="regionIds">The regions; null for every region arranged there.</param>
  /// <exception cref="DomainRuleException">A region isn't there. Nothing was changed.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void ResetRegions(CodeScopeRef level, IReadOnlyList<ItemId>? regionIds);

  /// <summary>
  /// Puts a region in another's hollow middle, or takes it out of the one it's in. The two share an edge,
  /// so they're sized, moved and turned together. Going in, it leaves the region it was in.
  /// </summary>
  /// <param name="id">The region's ID.</param>
  /// <param name="outerId">The ID of the region to put around it; null to take it out.</param>
  /// <param name="level">The map level it's done on.</param>
  /// <param name="places">How to arrange regions there afterwards, as for <see cref="ArrangeRegions"/>.</param>
  /// <exception cref="DomainRuleException">
  /// It's refused, as <see cref="SurroundCheckFor"/> says. Nothing was changed.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void SurroundRegion(ItemId id, ItemId? outerId, CodeScopeRef level, IReadOnlyList<RegionPlaceDto> places);

  /// <summary>
  /// What <see cref="SurroundRegion"/> would do: why it's refused, or the connections it would remove.
  /// Safe to call from any thread.
  /// </summary>
  MoveToRegionCheckDto SurroundCheckFor(ItemId id, ItemId? outerId);

  /// <summary>
  /// Adds a sub-region to a region, fitted after its others.
  /// </summary>
  /// <param name="id">The new region's ID.</param>
  /// <param name="name">Its name.</param>
  /// <param name="description">Its description, or null for none.</param>
  /// <param name="color">Its color; null to pick a pastel no region on the level uses.</param>
  /// <param name="parentId">The ID of the region it divides.</param>
  /// <param name="level">The map level it's added on.</param>
  /// <exception cref="DomainRuleException">
  /// The name is blank, another region has the ID or name, or there's no region to divide.
  /// Nothing was changed.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void AddSubRegion(ItemId id, string name, string? description, RegionColor? color, ItemId parentId, CodeScopeRef level);

  /// <summary>
  /// Fits a nested region to the one it's in, as its last sub-region. It gives up its own shape, middle
  /// and arrangements; a region it surrounded is left beside it.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// It isn't in a region, or it's a sub-region already. Nothing was changed.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void MakeSubRegion(ItemId id);

  /// <summary>
  /// Moves a sub-region to a new place among the others on a map level.
  /// </summary>
  /// <param name="id">The sub-region's ID.</param>
  /// <param name="afterId">The ID of the one it goes after; null to go first.</param>
  /// <param name="level">The map level.</param>
  /// <exception cref="DomainRuleException">
  /// It isn't a sub-region, or the other isn't one of the same region. Nothing was changed.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void MoveSubRegion(ItemId id, ItemId? afterId, CodeScopeRef level);

  /// <summary>
  /// Gives a region's sub-regions the same share of it on a map level.
  /// </summary>
  /// <param name="id">The ID of the region they divide.</param>
  /// <param name="level">The map level.</param>
  /// <param name="subRegionIds">The IDs of those to share it between; null for all the level shows.</param>
  /// <exception cref="DomainRuleException">
  /// The region isn't divided, or one isn't a sub-region of it. Nothing was changed.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void ShareRegionEqually(ItemId id, CodeScopeRef level, IReadOnlyList<ItemId>? subRegionIds);

  /// <summary>
  /// What <see cref="MoveToRegion"/> would do with these items: why it's refused, or what it would drop.
  /// Safe to call from any thread.
  /// </summary>
  MoveToRegionCheckDto MoveToRegionCheckFor(IReadOnlyList<CodeBoxRef> items, ItemId? regionId);

  /// <summary>
  /// Which regions these items may go in, and which hollow regions' middles. Safe to call from any thread.
  /// </summary>
  RegionTargetsDto RegionTargetsFor(IReadOnlyList<CodeBoxRef> items);

  /// <summary>
  /// The nodes that would leave their regions if these moved into a parent, by moving code or build
  /// units, or joining a package group. None when the parent isn't in a region. Safe to call from any
  /// thread.
  /// </summary>
  /// <param name="nodes">The nodes to move.</param>
  /// <param name="toParent">The component, build unit, package group or code item they'd move into.</param>
  IReadOnlyList<PlacementDto> PlacementsDroppedByMove(IReadOnlyList<CodeBoxRef> nodes, CodeBoxRef toParent);

  /// <summary>
  /// Puts external packages, by name, into a new package group, taking them out of any group they
  /// were in. Under a plan, it's planned instead.
  /// </summary>
  /// <param name="id">The group's ID.</param>
  /// <param name="name">The group's name.</param>
  /// <param name="description">An optional description.</param>
  /// <param name="packageNames">The names of the packages to put in it.</param>
  /// <param name="home">The map level it's made on, kept as its home; null when made off the map.</param>
  /// <exception cref="DomainRuleException">
  /// The name is blank, another group has the ID or name, no package is named, or a name isn't a
  /// package.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void AddPackageGroup(ItemId id, string name, string? description, IReadOnlyList<string> packageNames, CodeScopeRef? home);

  /// <summary>
  /// Changes a package group's ID, name and description; its packages stay. A new ID is reported
  /// as an ID change of kind <see cref="ItemKind.PackageGroup"/>. Under a plan, it's planned instead.
  /// </summary>
  /// <param name="currentId">The group's ID now.</param>
  /// <param name="id">Its new ID; the same as <paramref name="currentId"/> to keep it.</param>
  /// <param name="name">Its new name.</param>
  /// <param name="description">Its new description, or null for none.</param>
  /// <exception cref="DomainRuleException">
  /// There's no such group, the name is blank, or another group has the ID or name.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void EditPackageGroup(ItemId currentId, ItemId id, string name, string? description);

  /// <summary>
  /// Removes a package group, without asking. Its packages stay, in no group. Under a plan, it's
  /// planned instead, and the group is drawn removed until the plan's change is reverted.
  /// </summary>
  /// <param name="id">The group's ID.</param>
  /// <exception cref="DomainRuleException">There's no such group.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void RemovePackageGroup(ItemId id);

  /// <summary>
  /// Removes several items as one change, without asking: components, build units, external
  /// systems, links, regions (whose nodes stay) and package groups (whose packages stay). An item already
  /// gone is skipped.
  /// Under a plan, every removal is planned in one change instead, and code and packages can be
  /// removed too.
  /// </summary>
  /// <param name="items">The items to remove.</param>
  /// <exception cref="DomainRuleException">
  /// A rule refused some items, named in the message; the others were removed.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void RemoveItems(IReadOnlyList<PlanItemRef> items);

  /// <summary>
  /// Moves external packages, by name, into a package group, or out of their groups with no group
  /// given. Groups left empty stay. Under a plan, it's planned instead.
  /// </summary>
  /// <param name="packageNames">The names of the packages to move.</param>
  /// <param name="groupId">The group to put them in; null to take them out of their groups.</param>
  /// <param name="home">The map level the move is made on, kept as the groups' home; null keeps it.</param>
  /// <exception cref="DomainRuleException">There's no such group, or a name isn't a package.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void MovePackagesToGroup(IReadOnlyList<string> packageNames, ItemId? groupId, CodeScopeRef? home);

  /// <summary>
  /// Changes an external system's ID, name and description. Links to and from it follow a new ID.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no external system with <paramref name="currentId"/>, the name is blank, or the open
  /// system or another external system has the new ID or name.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void EditExternalSystem(ItemId currentId, ItemId id, string name, string? description);

  /// <summary>
  /// Removes an external system, with the links to and from it.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no external system with that ID.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void RemoveExternalSystem(ItemId id);

  /// <summary>
  /// Adds a component.
  /// </summary>
  /// <exception cref="DomainRuleException">The name is blank, or another component has the ID or name.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void AddComponent(ItemId id, string name, string? description);

  /// <summary>
  /// Changes a component's ID, name and description. Its build units stay with it.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such component, the name is blank, or another component has the new ID or name.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void EditComponent(ItemId currentId, ItemId id, string name, string? description);

  /// <summary>
  /// Removes a component and its build units.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such component.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void RemoveComponent(ItemId id);

  /// <summary>
  /// Adds a build unit to a component.
  /// </summary>
  /// <param name="componentId">The component to add it to.</param>
  /// <param name="id">The build unit's ID.</param>
  /// <param name="name">The build unit's name.</param>
  /// <param name="description">An optional description.</param>
  /// <param name="codePath">Where its code is, or null.</param>
  /// <param name="languageAdapterId">The language adapter that reads its code, or null for none.</param>
  /// <exception cref="DomainRuleException">
  /// There's no such component, the name is blank, another build unit in it has the ID or name, or
  /// there's no such language adapter.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void AddBuildUnit(
    ItemId componentId,
    ItemId id,
    string name,
    string? description,
    CodePath? codePath,
    ItemId? languageAdapterId);

  /// <summary>
  /// Changes a build unit's ID, name, description, code path and language adapter.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such build unit, the name is blank, another build unit in the component has the
  /// new ID or name, or there's no such language adapter.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void EditBuildUnit(
    ItemId componentId,
    ItemId currentId,
    ItemId id,
    string name,
    string? description,
    CodePath? codePath,
    ItemId? languageAdapterId);

  /// <summary>
  /// Generates (or refreshes) these build units' code, then every build unit their code uses that
  /// has never been generated, adding the ones the system doesn't have yet. <see cref="Changed"/>
  /// is raised once, when it's done. A build unit whose code can't be read keeps what it had and
  /// gets a "code not found" reason (<see cref="BuildUnitDto.CodeProblem"/>); that isn't thrown.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such build unit, or code is already being generated.
  /// </exception>
  /// <param name="buildUnits">The build units to generate.</param>
  /// <param name="progress">
  /// Told what the run is doing each time it starts a stage or reaches a member, on the run's
  /// background thread, in order. Its own implementation decides where it's handled.
  /// </param>
  /// <param name="buildUnitsAtOnce">
  /// How many build units to read at the same time: 1 or more, or null for this machine's setting.
  /// </param>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  /// <exception cref="ArgumentOutOfRangeException"><paramref name="buildUnitsAtOnce"/> is less than 1.</exception>
  Task GenerateCode(IReadOnlyList<BuildUnitRef> buildUnits, IProgress<GenerationProgressDto> progress, int? buildUnitsAtOnce = null);

  /// <summary>
  /// Refresh All: generates (or refreshes) every build unit that has a language adapter and a code
  /// path, and every build unit their code uses that has never been generated, then records when
  /// the system was refreshed (<see cref="SystemDto.LastRefreshedAt"/>). <see cref="Changed"/> is
  /// raised once, when it's done.
  /// </summary>
  /// <exception cref="DomainRuleException">Code is already being generated.</exception>
  /// <param name="progress">Told what the run is doing, as for <see cref="GenerateCode"/>.</param>
  /// <param name="buildUnitsAtOnce">How many build units to read at once, as for <see cref="GenerateCode"/>.</param>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  /// <exception cref="ArgumentOutOfRangeException"><paramref name="buildUnitsAtOnce"/> is less than 1.</exception>
  Task RefreshAllCode(IProgress<GenerationProgressDto> progress, int? buildUnitsAtOnce = null);

  /// <summary>
  /// Removes a build unit from its component.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such build unit.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void RemoveBuildUnit(ItemId componentId, ItemId id);

  /// <summary>
  /// Links two build units or two systems, or, under a plan, two types or members.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// A build unit is missing, both ends are the same build unit or in different components, a point
  /// or the pattern is unknown or doesn't pair the points, the link is already there, or it would
  /// make a loop.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void AddIntegration(IntegrationRef link);

  /// <summary>
  /// Removes a link between two build units or two systems, or, under a plan, two types or members.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such link.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void RemoveIntegration(IntegrationRef link);

  /// <summary>
  /// The system's plans, in the order they were started.
  /// </summary>
  IReadOnlyList<PlanDto> Plans { get; }

  /// <summary>
  /// The ID of the plan open now, or null when the map shows the actual state. While a plan is
  /// open, the writes that change the system's items change the plan instead, and
  /// <see cref="Current"/>, <see cref="CodeMapFor"/>, <see cref="Find"/> and
  /// <see cref="LinkTargetsFor"/> show the system as planned. Never saved.
  /// </summary>
  ItemId? OpenPlanId { get; }

  /// <summary>
  /// Where the file of the plan open now is, or null when the map shows the actual state.
  /// </summary>
  PlanRef? OpenPlanRef { get; }

  /// <summary>
  /// The open plan's change list: a tree that follows the map. Empty with no plan open.
  /// </summary>
  IReadOnlyList<PlanChangeDto> PlanChanges { get; }

  /// <summary>
  /// What the language of a build unit (or package) offers when planning code in it: the kinds of
  /// code item, their labels and detail fields. Plain help when it has no language's help.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such build unit or package.</exception>
  PlanningHelpDto PlanningHelpFor(CodeOwnerRef owner);

  /// <summary>
  /// Starts a plan and opens it. Its file goes at <paramref name="filePath"/>, a full path ending in
  /// <c>.vap</c>, or, when null, as <c>&lt;id&gt;.vap</c> in the system folder's plans folder. The
  /// file is written on the next save.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// The ID isn't valid or another plan in the plans folder has it, a plan is at that file
  /// already, or the title is blank.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void StartPlan(ItemId id, string title, string? description, IReadOnlyList<string> links, string? filePath = null);

  /// <summary>
  /// Changes a plan's ID, title, description and links. When the ID changes and the plan's file is
  /// named after the old ID (<c>&lt;old id&gt;.vap</c>), the file is renamed after the new one on the
  /// next save; a file named anything else keeps its name.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such plan, another plan in the plans folder has the new ID, or the title is blank.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void EditPlan(PlanRef plan, ItemId id, string title, string? description, IReadOnlyList<string> links);

  /// <summary>
  /// Deletes a plan, closing it if it's open. The next save deletes its file, wherever it is.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such plan.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void DeletePlan(PlanRef plan);

  /// <summary>
  /// Opens a plan, closing any other. It changes only what this app shows and edits; nothing is
  /// saved.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such plan.</exception>
  void OpenPlan(PlanRef plan);

  /// <summary>
  /// Opens the plan in a plan file, closing any other. A file in this system's plans folder opens
  /// that plan; a file anywhere else is read against this system and listed in <see cref="Plans"/>
  /// from then on. Changes that don't fit this system's actual state are flagged, never changed.
  /// Nothing is saved, and no edit lock is taken.
  /// </summary>
  /// <param name="planFilePath">The plan file: a <c>.vap</c> file anywhere.</param>
  /// <exception cref="SystemFolderException">The file isn't a plan file, isn't there, or can't be read.</exception>
  /// <exception cref="DomainRuleException">There's no plan with that file in the plans folder.</exception>
  /// <exception cref="IOException">The file can't be read from disk.</exception>
  Task OpenPlanFile(string planFilePath);

  /// <summary>
  /// Whether a plan file names this system: its system file is in this system's folder. Always
  /// false for a system that has never been saved. Reads nothing from disk.
  /// </summary>
  /// <param name="planFile">What the plan file says about itself, from <see cref="ISystemSessions.PlanFileOf"/>.</param>
  bool IsSystemOf(PlanFileDto planFile);

  /// <summary>
  /// Closes the open plan, so the map shows the actual state again. Does nothing with no plan open.
  /// </summary>
  void ClosePlan();

  /// <summary>
  /// Drops every unsaved change, reads the system again from its folder (keeping the open plan if
  /// it's still there) and lets go of the edit lock. Does nothing for a system never saved.
  /// </summary>
  /// <exception cref="SystemFolderException">The folder can't be read.</exception>
  /// <exception cref="IOException">The folder can't be read.</exception>
  void DiscardUnsavedChanges();

  /// <summary>
  /// Reverts the open plan's change to an item, and every change inside it.
  /// </summary>
  /// <exception cref="DomainRuleException">No plan is open, or the plan doesn't change the item.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void RevertPlanItem(PlanItemRef item);

  /// <summary>
  /// Moves build units, with their code, to another component, with or without a plan: under a
  /// plan, as one planned move per build unit; otherwise in the system as it is now, as unsaved
  /// work. Build units already in the component stay as they are, and when every one is, nothing
  /// changes. Links to them and their code follow them.
  /// </summary>
  /// <param name="buildUnits">The build units to move.</param>
  /// <param name="toComponentId">The component to move them to.</param>
  /// <exception cref="DomainRuleException">
  /// There's no such build unit or component, or a build unit's ID or name is taken in the other
  /// component, by one there or by another moved one. Nothing moved.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void MoveBuildUnits(IReadOnlyList<BuildUnitRef> buildUnits, ItemId toComponentId);

  /// <summary>
  /// Where build units may move: for every component, why moving them there is refused, or null
  /// when it's allowed. Changes nothing. Shows the system as planned when a plan is open.
  /// Safe to call from any thread: it shows the system as of the last <see cref="Changed"/>.
  /// </summary>
  /// <param name="buildUnits">The build units that would move.</param>
  /// <exception cref="DomainRuleException">There's no such build unit.</exception>
  BuildUnitMoveTargetsDto BuildUnitMoveTargetsFor(IReadOnlyList<BuildUnitRef> buildUnits);

  /// <summary>
  /// Adds a code item (namespace, folder, file, type or member) to a build unit's code. Only under
  /// a plan. Its key comes from the build unit's language, or is made from its parent and name.
  /// </summary>
  /// <param name="owner">The build unit (or package) to add it to.</param>
  /// <param name="parent">The node to put it in, or null for the top of the build unit.</param>
  /// <param name="kind">The language-neutral kind.</param>
  /// <param name="kindLabel">The language's label for it, such as "class".</param>
  /// <param name="name">Its name.</param>
  /// <param name="description">An optional description.</param>
  /// <param name="details">Its detail fields, by name, as <see cref="PlanningHelpFor"/> lists them.</param>
  /// <exception cref="DomainRuleException">
  /// No plan is open, the owner or parent is missing, the kind doesn't fit the parent, the name is
  /// blank, or the key is taken.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void AddCodeNode(
    CodeOwnerRef owner,
    CodeKey? parent,
    CodeNodeKind kind,
    string kindLabel,
    string name,
    string? description,
    IReadOnlyDictionary<string, string> details);

  /// <summary>
  /// Changes a code item's label, name, description and details. Only under a plan.
  /// </summary>
  /// <exception cref="DomainRuleException">No plan is open, there's no such node, or the name is blank.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void EditCodeNode(
    CodeBoxRef node,
    string kindLabel,
    string name,
    string? description,
    IReadOnlyDictionary<string, string> details);

  /// <summary>
  /// Moves a code item into another code node, or to the top of a build unit or package. Only
  /// under a plan.
  /// </summary>
  /// <param name="node">The code item to move.</param>
  /// <param name="toParent">The code node it goes in, or <see cref="CodeBoxRef.ForOwner"/> for the top of a build unit or package.</param>
  /// <param name="removesUnusedLinks">Whether to remove the saved package references the move leaves unused.</param>
  /// <exception cref="DomainRuleException">
  /// No plan is open, there's no such node or parent, or the node's kind doesn't fit the parent.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void MoveCodeNode(CodeBoxRef node, CodeBoxRef toParent, bool removesUnusedLinks = false);

  /// <summary>
  /// Whether a code item may move to a parent (a code node, or <see cref="CodeBoxRef.ForOwner"/>
  /// for a build unit's or package's top), and the "package reference" links between build units
  /// the move would add and leave unused. Changes nothing. Only under a plan.
  /// Safe to call from any thread: it shows the system as of the last <see cref="Changed"/>.
  /// </summary>
  /// <exception cref="DomainRuleException">No plan is open, or there's no such node.</exception>
  CodeMoveCheckDto CodeMoveCheckFor(CodeBoxRef node, CodeBoxRef toParent);

  /// <summary>
  /// Where a code item may move: for every code node and every build unit's and package's top,
  /// why the move there is refused, or null when it's allowed. Changes nothing. Only under a plan.
  /// Safe to call from any thread: it shows the system as of the last <see cref="Changed"/>.
  /// </summary>
  /// <exception cref="DomainRuleException">No plan is open, or there's no such node.</exception>
  CodeMoveTargetsDto CodeMoveTargetsFor(CodeBoxRef node);

  /// <summary>
  /// Removes a code item and everything inside it. Only under a plan.
  /// </summary>
  /// <exception cref="DomainRuleException">No plan is open, or there's no such node.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void RemoveCodeNode(CodeBoxRef node);

  /// <summary>
  /// Adds a step to a member's method flow, at the given place. Only under a plan.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// No plan is open, there's no such member, the place's parent, branch or step before it is gone,
  /// or a member use has no member it uses, or a decision no condition.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void AddFlowStep(FlowStepDraft draft);

  /// <summary>
  /// Changes what a step of a member's method flow uses, its text or its name; its place stays.
  /// Only under a plan.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// No plan is open, there's no such step, its kind would change, or a member use has no member it
  /// uses, or a decision no condition.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void EditFlowStep(FlowStepRef step, FlowStepDraft draft);

  /// <summary>
  /// Moves a step of a member's method flow, with the steps inside it, to another place in the
  /// same flow. Only under a plan.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// No plan is open, there's no such step, the place is gone, or it's inside the step itself.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void MoveFlowStep(FlowStepRef step, FlowPlace place);

  /// <summary>
  /// Removes a step of a member's method flow and the steps inside it. Only under a plan.
  /// </summary>
  /// <exception cref="DomainRuleException">No plan is open, or there's no such step.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void RemoveFlowStep(FlowStepRef step);

  /// <summary>
  /// Adds an external package. Only under a plan.
  /// </summary>
  /// <exception cref="DomainRuleException">No plan is open, the name or version is blank, or the package is there already.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void AddExternalPackage(string name, string version);

  /// <summary>
  /// Changes an external package's name and version. Only under a plan.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// No plan is open, there's no package with <paramref name="key"/>, the name or version is blank,
  /// or another package has the new name and version.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void EditExternalPackage(string key, string name, string version);

  /// <summary>
  /// Removes an external package. Only under a plan.
  /// </summary>
  /// <exception cref="DomainRuleException">No plan is open, or there's no package with that key.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void RemoveExternalPackage(string key);

  /// <summary>
  /// Sets where the system's code artifacts are saved. It's unsaved work until the next save, and
  /// always a change to the system itself, even with a plan open.
  /// </summary>
  /// <param name="storage">On this machine only, or in the system's files.</param>
  /// <param name="machineFolder">The folder on this machine, as a full path; needed for This machine only.</param>
  /// <exception cref="DomainRuleException">This machine only without a full folder path; nothing was changed.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  void SetCodeArtifactsPlace(CodeArtifactsStorage storage, string? machineFolder);

  /// <summary>
  /// Whether a folder already holds code artifacts, and for which system, so a person picking it can
  /// be warned. A folder that isn't there holds nothing.
  /// </summary>
  /// <param name="folder">The folder's full path.</param>
  Task<CodeArtifactsFolderCheckDto> CodeArtifactsFolderHolds(string folder);

  /// <summary>
  /// The move of code artifacts the next save makes, or null when their place isn't changing.
  /// </summary>
  Task<CodeArtifactsMoveDto?> PendingCodeArtifactsMove();

  /// <summary>
  /// Deletes the code artifacts this machine keeps for the open system, then reads it again: it
  /// shows nothing generated, and its next save starts a fresh default folder.
  /// </summary>
  /// <exception cref="InvalidOperationException">
  /// The system isn't saved, isn't set to This machine only, or has unsaved work.
  /// </exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was deleted.</exception>
  /// <exception cref="IOException">A file can't be deleted.</exception>
  Task DeleteMachineCodeArtifacts();

  /// <summary>
  /// Writes every unsaved edit to the system folder. A system never saved needs
  /// <paramref name="folderPath"/>, an empty or new folder.
  /// </summary>
  /// <param name="folderPath">Where to save; null saves to the system's folder.</param>
  /// <param name="carryOver">
  /// When the code artifacts' place changed (<see cref="PendingCodeArtifactsMove"/>), what happens
  /// to the ones in the old place: moved, deleted, or left there. Done before anything is written.
  /// </param>
  /// <exception cref="IOException">The folder can't be written, or the code artifacts can't be carried over.</exception>
  /// <exception cref="UnauthorizedAccessException">The folder can't be written.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  Task Save(string? folderPath, CodeArtifactsCarryOver carryOver = CodeArtifactsCarryOver.Leave);

  /// <summary>
  /// Writes every unsaved edit, with the open plan moved to another file. The plan's old file
  /// stays as it was last saved and is still listed; the plan stays open at its new file. A system
  /// never saved needs <paramref name="folderPath"/>, as for <see cref="Save"/>. If the write
  /// fails, the plan stays at its old file and the unsaved edits are kept.
  /// </summary>
  /// <param name="planFilePath">The plan's new file: a <c>.vap</c> file anywhere.</param>
  /// <param name="folderPath">The folder of a system's first save, or null.</param>
  /// <exception cref="DomainRuleException">The new file is in the plans folder, where a plan has the same ID; nothing was changed.</exception>
  /// <exception cref="SystemFolderException">The folder or the plan file can't be written or read back.</exception>
  /// <exception cref="IOException">A file can't be written.</exception>
  /// <exception cref="UnauthorizedAccessException">A file can't be written.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  Task SavePlanAs(string planFilePath, string? folderPath);

  /// <summary>
  /// Keeps the code location on this machine only and uses it. Remembered right away; not unsaved
  /// work.
  /// </summary>
  /// <exception cref="IOException">This machine's settings file can't be written.</exception>
  Task SetMachineCodeLocation(string absolutePath);

  /// <summary>
  /// Shares the code location with the system, as a path relative to its folder, and uses it.
  /// </summary>
  /// <exception cref="DomainRuleException">The system has never been saved.</exception>
  /// <exception cref="EditLockedException">Another app holds the edit lock; nothing was changed.</exception>
  Task SetSharedCodeLocation(string absolutePath);

  /// <summary>
  /// Picks which code location this machine uses when the system has both.
  /// </summary>
  /// <exception cref="IOException">This machine's settings file can't be written.</exception>
  Task PickCodeLocationSource(CodeLocationSource source);

  /// <summary>
  /// Take Over: ends another app's command-line session and takes the edit lock, so this app can
  /// edit. Raises <see cref="Changed"/>.
  /// </summary>
  /// <exception cref="DomainRuleException">The holder isn't a session: another app that's still working holds it.</exception>
  /// <exception cref="IOException">The lock file can't be written.</exception>
  void TakeOverEditLock();

  /// <summary>
  /// Closes the system: stops noticing outside changes and lets go of the edit lock, unless it was
  /// opened in a command-line session, which keeps the lock until <c>EndEditSession</c>. Unsaved
  /// work is dropped. Call it when the system is replaced or the app closes.
  /// </summary>
  void Close();

  /// <summary>
  /// The open plan's threads that match the filter, oldest first, each with only the nodes and
  /// lines found in the plan now; threads with none found are out of date and left out. Safe from
  /// any thread.
  /// </summary>
  /// <exception cref="DomainRuleException">No plan is open, or the filter's node or line isn't in the plan.</exception>
  IReadOnlyList<ThreadDto> Threads(ThreadFilter filter);

  /// <summary>
  /// The open plan's threads a map view may show: threads on nodes and lines with a target other
  /// than the view's own scope, and the inside threads of the scope (or of the world view), each
  /// with only the nodes and lines found in the plan now. Empty with no plan open. Safe from any
  /// thread.
  /// </summary>
  IReadOnlyList<ThreadDto> ThreadsOn(ThreadViewRef view);

  /// <summary>
  /// The open plan's threads for its comments list, oldest first, each with only the nodes and
  /// lines found in the plan now, named as the plan shows them, and the map view it shows in;
  /// threads with none found are out of date and left out. Empty with no plan open. Safe from any
  /// thread.
  /// </summary>
  /// <param name="grouping">How build units' code is grouped, for the view each thread shows in.</param>
  IReadOnlyList<ListedThreadDto> ThreadList(CodeGrouping grouping);

  /// <summary>
  /// One thread of the open plan, comment first, with only the nodes and lines found in the plan
  /// now. Safe from any thread: it reads the system as of the last <see cref="Changed"/> or
  /// <see cref="NotesChanged"/>.
  /// </summary>
  /// <exception cref="DomainRuleException">No plan is open, or there's no such thread, or none of its nodes and lines are in the plan now.</exception>
  ThreadDto Thread(string threadId);

  /// <summary>
  /// Starts a thread in the open plan: a comment on nodes and lines, inside a scope, or inside the
  /// world view, written as this app's author, now. Needs no edit lock, and is saved at once (held
  /// until the plan's first save, for a plan never saved). Raises <see cref="NotesChanged"/>.
  /// </summary>
  /// <param name="place">Where the comment is made; a build unit may be named as its code box.</param>
  /// <param name="text">The comment's Markdown text.</param>
  /// <exception cref="DomainRuleException">No plan is open, the text is blank, or a node or line isn't in the plan.</exception>
  /// <exception cref="IOException">The plan file couldn't be read or written, or another app kept writing it.</exception>
  /// <exception cref="UnauthorizedAccessException">The plan file can't be written by this app.</exception>
  Task StartThread(ThreadPlaceDto place, string text);

  /// <summary>
  /// Adds a reply at the end of one of the open plan's threads, written as this app's author, now.
  /// Needs no edit lock, and is saved at once (held until the plan's first save, for a plan never
  /// saved). Raises <see cref="NotesChanged"/>.
  /// </summary>
  /// <param name="threadId">The thread's ID.</param>
  /// <param name="text">The reply's Markdown text.</param>
  /// <exception cref="DomainRuleException">No plan is open, the text is blank, or the thread isn't in the plan or is out of date.</exception>
  /// <exception cref="IOException">The plan file couldn't be read or written, or another app kept writing it.</exception>
  /// <exception cref="UnauthorizedAccessException">The plan file can't be written by this app.</exception>
  Task Reply(string threadId, string text);

  /// <summary>
  /// Changes the text of one of this app author's notes in the open plan and marks it edited now.
  /// Needs no edit lock, and is saved at once (held until the plan's first save, for a plan never
  /// saved). Raises <see cref="NotesChanged"/>.
  /// </summary>
  /// <param name="threadId">The note's thread.</param>
  /// <param name="noteId">The note: the comment or a reply.</param>
  /// <param name="text">The new Markdown text.</param>
  /// <exception cref="DomainRuleException">No plan is open, the text is blank, the thread or note isn't in the plan, or the note isn't this app author's.</exception>
  /// <exception cref="IOException">The plan file couldn't be read or written, or another app kept writing it.</exception>
  /// <exception cref="UnauthorizedAccessException">The plan file can't be written by this app.</exception>
  Task EditNote(string threadId, string noteId, string text);

  /// <summary>
  /// Deletes one of this app author's notes from the open plan: a reply goes alone, and a thread's
  /// comment takes the whole thread with it. Needs no edit lock, and is saved at once (held until
  /// the plan's first save, for a plan never saved). Raises <see cref="NotesChanged"/>.
  /// </summary>
  /// <param name="threadId">The note's thread.</param>
  /// <param name="noteId">The note: the comment or a reply.</param>
  /// <exception cref="DomainRuleException">No plan is open, the thread or note isn't in the plan, or the note isn't this app author's.</exception>
  /// <exception cref="IOException">The plan file couldn't be read or written, or another app kept writing it.</exception>
  /// <exception cref="UnauthorizedAccessException">The plan file can't be written by this app.</exception>
  Task RemoveNote(string threadId, string noteId);
}
