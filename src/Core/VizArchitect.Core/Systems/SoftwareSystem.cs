using VizArchitect.Core.Planning;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Systems;

/// <summary>
/// A user-defined system: the top level of the map. Called "System" in the domain; named
/// <c>SoftwareSystem</c> in code because <c>System</c> is .NET's root namespace.
/// </summary>
/// <remarks>
/// Its components and <see cref="LastRefreshedAt"/> make up the system's actual state.
/// Every rule about the system and its components is checked here.
/// </remarks>
public sealed partial class SoftwareSystem
{
  private readonly List<Component> components = new List<Component>();
  private readonly List<Integration> integrations = new List<Integration>();

  // Remembered until the components or packages change: every write to those lists goes through
  // PutComponent, AppendComponent, RemoveComponentAt, PutPackage, AppendPackage or ReplacePackages,
  // which drop it. Not readonly, since dropping it means replacing it.
  private Lazy<OwnerCodeLookup> ownerCode;

  /// <summary>
  /// Creates a system with no components whose code has never been read.
  /// </summary>
  /// <exception cref="DomainRuleException">The name is blank.</exception>
  public SoftwareSystem(ItemId id, string name, string? description)
  {
    ItemName.RequireValid(name);

    Id = id;
    Name = name;
    Description = description;
    ownerCode = NewOwnerCode();
  }

  /// <summary>
  /// Rebuilds a system as it was saved. The same rules apply as when it was made. A system saved
  /// before the code artifacts storage choice existed keeps This system's files.
  /// </summary>
  /// <exception cref="DomainRuleException">The saved system breaks a rule.</exception>
  public static SoftwareSystem Restore(
    ItemId id,
    string name,
    string? description,
    string? sharedCodeLocation,
    DateTimeOffset? lastRefreshedAt,
    IEnumerable<Component> components,
    IEnumerable<Integration>? integrations = null,
    IEnumerable<ExternalSystem>? externalSystems = null,
    IEnumerable<ExternalPackage>? externalPackages = null,
    IEnumerable<Plan>? plans = null,
    IEnumerable<PackageGroup>? packageGroups = null,
    CodeArtifactsStorage codeArtifactsStorage = CodeArtifactsStorage.SystemFiles,
    IEnumerable<Region>? regions = null)
  {
    SoftwareSystem system = new SoftwareSystem(id, name, description);
    system.SharedCodeLocation = sharedCodeLocation;
    system.LastRefreshedAt = lastRefreshedAt;
    system.CodeArtifactsStorage = codeArtifactsStorage;

    foreach (Component component in components)
    {
      system.AddComponent(component.Id, component.Name, component.Description);
      foreach (BuildUnit buildUnit in component.BuildUnits)
      {
        system.AddBuildUnit(
          component.Id,
          buildUnit.Id,
          buildUnit.Name,
          buildUnit.Description,
          buildUnit.CodePath,
          buildUnit.LanguageAdapterId);
      }
    }

    foreach (BuildUnit buildUnit in components.SelectMany(component => component.BuildUnits))
    {
      if (buildUnit.Code is not null)
      {
        system.SetBuildUnitCode(buildUnit.ComponentId, buildUnit.Id, buildUnit.Code);
      }
    }

    IEnumerable<ExternalSystem> savedExternalSystems = externalSystems ?? Enumerable.Empty<ExternalSystem>();
    foreach (ExternalSystem externalSystem in savedExternalSystems)
    {
      system.AddExternalSystem(externalSystem.Id, externalSystem.Name, externalSystem.Description);
    }

    IEnumerable<ExternalPackage> savedPackages = externalPackages ?? Enumerable.Empty<ExternalPackage>();
    system.SetExternalPackages(savedPackages);

    IEnumerable<PackageGroup> savedGroups = packageGroups ?? Enumerable.Empty<PackageGroup>();
    foreach (PackageGroup group in savedGroups)
    {
      system.RestorePackageGroup(group);
    }

    IEnumerable<Region> savedRegions = regions ?? Enumerable.Empty<Region>();
    system.RestoreRegions(savedRegions);

    IEnumerable<Integration> savedIntegrations = integrations ?? Enumerable.Empty<Integration>();
    foreach (Integration integration in savedIntegrations)
    {
      system.AddIntegration(integration);
    }

    IEnumerable<Plan> savedPlans = plans ?? Enumerable.Empty<Plan>();
    foreach (Plan plan in savedPlans)
    {
      system.RestorePlan(plan);
    }

    return system;
  }

  /// <summary>
  /// The system's ID.
  /// </summary>
  public ItemId Id { get; private set; }

  /// <summary>
  /// The system's name.
  /// </summary>
  public string Name { get; private set; }

  /// <summary>
  /// An optional description.
  /// </summary>
  public string? Description { get; private set; }

  /// <summary>
  /// The code location shared with everyone who opens the system: a path relative to the system
  /// folder. Null when there isn't one.
  /// </summary>
  public string? SharedCodeLocation { get; private set; }

  /// <summary>
  /// When the code was last read. Null until the first refresh.
  /// </summary>
  public DateTimeOffset? LastRefreshedAt { get; private set; }

  /// <summary>
  /// Where the system's code artifacts are saved. A new system starts with This machine only.
  /// </summary>
  public CodeArtifactsStorage CodeArtifactsStorage { get; private set; } = CodeArtifactsStorage.Machine;

  /// <summary>
  /// The system's components.
  /// </summary>
  public IReadOnlyList<Component> Components => components;

  /// <summary>
  /// The links between the system's build units.
  /// </summary>
  public IReadOnlyList<Integration> Integrations => integrations;

  /// <summary>
  /// Changes the system's ID, name and description. Every component's and external system's owner
  /// ID, and every link to or from the system, follows a new ID.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// The name is blank, or an external system already has the ID or name.
  /// </exception>
  public void EditDetails(ItemId id, string name, string? description)
  {
    ItemName.RequireValid(name);
    RequireDetailsDifferFromExternalSystems(id, name);

    LinkEnd before = LinkEnd.ForSystem(Id);
    LinkEnd after = LinkEnd.ForSystem(id);

    Id = id;
    Name = name;
    Description = description;
    MoveComponentsTo(id);
    MoveExternalSystemsTo(id);
    RePointLinks(end => Replaced(end, before, after));
  }

  /// <summary>
  /// Sets the code location shared with everyone who opens the system: a path relative to the
  /// system folder, or null for none.
  /// </summary>
  public void SetSharedCodeLocation(string? relativePath)
  {
    SharedCodeLocation = relativePath;
  }

  /// <summary>
  /// Sets where the system's code artifacts are saved.
  /// </summary>
  public void SetCodeArtifactsStorage(CodeArtifactsStorage storage)
  {
    CodeArtifactsStorage = storage;
  }

  /// <summary>
  /// Records when the whole system's code was last read (Refresh All).
  /// </summary>
  public void SetLastRefreshedAt(DateTimeOffset refreshedAt)
  {
    LastRefreshedAt = refreshedAt;
  }

  /// <summary>
  /// Adds a component.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// The name is blank, or another component already has the ID or name.
  /// </exception>
  public void AddComponent(ItemId id, string name, string? description)
  {
    RequireComponentIsUnique(null, id, name);

    Component component = new Component(id, name, description, Id);
    AppendComponent(component);
  }

  /// <summary>
  /// Changes a component's ID, name and description. Its build units stay with it.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no component with <paramref name="currentId"/>, the name is blank, or another
  /// component already has the new ID or name.
  /// </exception>
  public void EditComponent(ItemId currentId, ItemId id, string name, string? description)
  {
    int index = IndexOfComponent(currentId);
    RequireComponentIsUnique(currentId, id, name);

    IReadOnlyList<BuildUnit> buildUnits = BuildUnitsOwnedBy(id, components[index].BuildUnits);
    Component changedComponent = new Component(id, name, description, Id, buildUnits);
    PutComponent(index, changedComponent);
    RePointLinks(end => MovedToComponent(end, currentId, id));
    RePointCodeLinks(owner => CodeOwnerMovedToComponent(owner, currentId, id));
    RePointGroupHomes(
      owner => CodeOwnerMovedToComponent(owner, currentId, id),
      componentId => componentId == currentId ? id : componentId);
    RePointRegions(item => item with { Owner = CodeOwnerMovedToComponent(item.Owner, currentId, id) });
  }

  /// <summary>
  /// Removes a component, and takes it and what was in it out of their regions.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no component with that ID.</exception>
  public void RemoveComponent(ItemId id)
  {
    int index = IndexOfComponent(id);
    RemoveComponentAt(index);
    DropLinksTouching(end => end.ComponentId == id);
    DropFromRegions(owner => owner.ComponentId == id);
  }

  /// <summary>
  /// Adds a build unit to a component.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no component with <paramref name="componentId"/>, the name is blank, or another build
  /// unit in the component already has the ID or name.
  /// </exception>
  public void AddBuildUnit(
    ItemId componentId,
    ItemId id,
    string name,
    string? description,
    CodePath? codePath,
    ItemId? languageAdapterId = null)
  {
    int index = IndexOfComponent(componentId);
    Component component = components[index];
    RequireBuildUnitIsUnique(component, null, id, name);

    BuildUnit buildUnit = new BuildUnit(id, name, description, codePath, componentId, languageAdapterId);
    List<BuildUnit> buildUnits = component.BuildUnits.Append(buildUnit).ToList();
    Component changedComponent = component.WithBuildUnits(buildUnits);
    PutComponent(index, changedComponent);
  }

  /// <summary>
  /// Changes a build unit's ID, name, description, code path and language adapter.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such component or build unit, the name is blank, or another build unit in the
  /// component already has the new ID or name.
  /// </exception>
  public void EditBuildUnit(
    ItemId componentId,
    ItemId currentId,
    ItemId id,
    string name,
    string? description,
    CodePath? codePath,
    ItemId? languageAdapterId = null)
  {
    int componentIndex = IndexOfComponent(componentId);
    Component component = components[componentIndex];
    int buildUnitIndex = IndexOfBuildUnit(component, currentId);
    RequireBuildUnitIsUnique(component, currentId, id, name);

    List<BuildUnit> buildUnits = component.BuildUnits.ToList();
    BuildUnitCode? code = buildUnits[buildUnitIndex].Code;
    buildUnits[buildUnitIndex] = new BuildUnit(id, name, description, codePath, componentId, languageAdapterId, code);
    Component changedComponent = component.WithBuildUnits(buildUnits);
    PutComponent(componentIndex, changedComponent);

    LinkEnd before = LinkEnd.ForBuildUnit(componentId, currentId);
    LinkEnd after = LinkEnd.ForBuildUnit(componentId, id);
    RePointLinks(end => Replaced(end, before, after));

    CodeOwner ownerBefore = CodeOwner.ForBuildUnit(componentId, currentId);
    CodeOwner ownerAfter = CodeOwner.ForBuildUnit(componentId, id);
    RePointCodeLinks(owner => owner == ownerBefore ? ownerAfter : owner);
    RePointGroupHomes(owner => owner == ownerBefore ? ownerAfter : owner, componentId => componentId);
    RePointRegionsTo(ownerBefore, ownerAfter);
  }

  /// <summary>
  /// Removes a build unit from its component, and takes it and its code out of their regions.
  /// </summary>
  /// <exception cref="DomainRuleException">There's no such component or build unit.</exception>
  public void RemoveBuildUnit(ItemId componentId, ItemId id)
  {
    int componentIndex = IndexOfComponent(componentId);
    Component component = components[componentIndex];
    int buildUnitIndex = IndexOfBuildUnit(component, id);

    List<BuildUnit> buildUnits = component.BuildUnits.ToList();
    buildUnits.RemoveAt(buildUnitIndex);
    Component changedComponent = component.WithBuildUnits(buildUnits);
    PutComponent(componentIndex, changedComponent);

    LinkEnd removed = LinkEnd.ForBuildUnit(componentId, id);
    DropLinksTouching(end => end == removed);
    DropFromRegions(owner => owner == CodeOwner.ForBuildUnit(componentId, id));
  }

  /// <summary>
  /// The build units of <paramref name="buildUnits"/> a move to the component with
  /// <paramref name="toComponentId"/> would really move: those not already in it, each once.
  /// </summary>
  public IReadOnlyList<BuildUnitKey> MovesNeeded(IReadOnlyList<BuildUnitKey> buildUnits, ItemId toComponentId)
  {
    return buildUnits
      .Where(buildUnit => buildUnit.ComponentId != toComponentId)
      .Distinct()
      .ToList();
  }

  /// <summary>
  /// Why moving the build units to the component with <paramref name="toComponentId"/> would be
  /// refused, or null when it's allowed. Build units already in it are left out.
  /// </summary>
  public string? MoveRefusalFor(IReadOnlyList<BuildUnitKey> buildUnits, ItemId toComponentId)
  {
    try
    {
      RequireMoveIsAllowed(buildUnits, toComponentId);
      return null;
    }
    catch (DomainRuleException exception)
    {
      return exception.Message;
    }
  }

  /// <summary>
  /// Moves build units, with their code, to another component, all or none. Build units already in
  /// it stay as they are. Links to them and their code, and their package groups' home levels,
  /// follow them.
  /// </summary>
  /// <exception cref="DomainRuleException">
  /// There's no such component or build unit, or a build unit's ID or name is taken in the other
  /// component, by one there or by another moved one. Nothing moved.
  /// </exception>
  public void MoveBuildUnits(IReadOnlyList<BuildUnitKey> buildUnits, ItemId toComponentId)
  {
    RequireMoveIsAllowed(buildUnits, toComponentId);

    foreach (BuildUnitKey buildUnit in MovesNeeded(buildUnits, toComponentId))
    {
      MoveBuildUnit(buildUnit.ComponentId, buildUnit.Id, toComponentId);
    }
  }

  /// <summary>
  /// Moves a build unit, with its code, to another component. Links to it and its code, and its
  /// package groups' home levels, follow it.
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
    RegionItem moving = new RegionItem(CodeOwner.ForBuildUnit(componentId, id), null);
    DropPlacementsBeforeMove(new[] { moving }, new RegionItem(CodeOwner.ForComponent(toComponentId), null));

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
    RePointGroupHomes(owner => owner == ownerBefore ? ownerAfter : owner, componentId => componentId);
    RePointRegionsTo(ownerBefore, ownerAfter);
  }

  // Each moved build unit must fit in the other component, beside the ones there and the ones
  // moved before it.
  private void RequireMoveIsAllowed(IReadOnlyList<BuildUnitKey> buildUnits, ItemId toComponentId)
  {
    Component to = components[IndexOfComponent(toComponentId)];
    List<BuildUnit> held = to.BuildUnits.ToList();
    foreach (BuildUnitKey key in MovesNeeded(buildUnits, toComponentId))
    {
      BuildUnit buildUnit = BuildUnitAt(key.ComponentId, key.Id);
      Component holding = to.WithBuildUnits(held);
      RequireBuildUnitIsUnique(holding, null, buildUnit.Id, buildUnit.Name);
      held.Add(buildUnit);
    }
  }

  private static int IndexOfBuildUnit(Component component, ItemId id)
  {
    int index = component.BuildUnits.ToList().FindIndex(buildUnit => buildUnit.Id == id);
    if (index < 0)
    {
      throw new DomainRuleException($"\"{component.Name}\" has no build unit with the ID \"{id}\".");
    }

    return index;
  }

  private static IReadOnlyList<BuildUnit> BuildUnitsOwnedBy(ItemId componentId, IReadOnlyList<BuildUnit> buildUnits)
  {
    return buildUnits
      .Select(buildUnit => new BuildUnit(
        buildUnit.Id,
        buildUnit.Name,
        buildUnit.Description,
        buildUnit.CodePath,
        componentId,
        buildUnit.LanguageAdapterId,
        buildUnit.Code))
      .ToList();
  }

  private static void RequireBuildUnitIsUnique(Component component, ItemId? ownId, ItemId id, string name)
  {
    ItemName.RequireValid(name);

    foreach (BuildUnit other in component.BuildUnits)
    {
      if (other.Id == ownId)
      {
        continue;
      }

      if (other.Id == id)
      {
        throw new DomainRuleException($"Another build unit in \"{component.Name}\" already has the ID \"{id}\".");
      }

      if (ItemName.IsSame(other.Name, name))
      {
        throw new DomainRuleException($"Another build unit in \"{component.Name}\" is already named \"{other.Name}\".");
      }
    }
  }

  private void MoveComponentsTo(ItemId systemId)
  {
    for (int index = 0; index < components.Count; index++)
    {
      Component component = components[index];

      Component changedComponent = new Component(
        component.Id,
        component.Name,
        component.Description,
        systemId,
        component.BuildUnits);

      PutComponent(index, changedComponent);
    }
  }

  private void PutComponent(int index, Component component)
  {
    components[index] = component;
    ownerCode = NewOwnerCode();
  }

  private void AppendComponent(Component component)
  {
    components.Add(component);
    ownerCode = NewOwnerCode();
  }

  private void RemoveComponentAt(int index)
  {
    components.RemoveAt(index);
    ownerCode = NewOwnerCode();
  }

  // Lazy's default mode builds it once, safely, when a snapshot is read from several threads.
  private Lazy<OwnerCodeLookup> NewOwnerCode()
  {
    return new Lazy<OwnerCodeLookup>(() => OwnerCodeLookup.Of(components, externalPackages));
  }

  private int IndexOfComponent(ItemId id)
  {
    int index = components.FindIndex(component => component.Id == id);
    if (index < 0)
    {
      throw new DomainRuleException($"There's no component with the ID \"{id}\".");
    }

    return index;
  }

  private void RequireComponentIsUnique(ItemId? ownId, ItemId id, string name)
  {
    ItemName.RequireValid(name);

    foreach (Component other in components)
    {
      if (other.Id == ownId)
      {
        continue;
      }

      if (other.Id == id)
      {
        throw new DomainRuleException($"Another component already has the ID \"{id}\".");
      }

      if (ItemName.IsSame(other.Name, name))
      {
        throw new DomainRuleException($"Another component is already named \"{other.Name}\".");
      }
    }
  }

  // Checks a name can be used, and that no other item of the kind has it or the ID. The formats give
  // the message for each: {0} is the ID or name taken.
  private static void RequireIsUnique(IEnumerable<(ItemId Id, string Name)> others, ItemId id, string name, string idTakenFormat, string nameTakenFormat)
  {
    ItemName.RequireValid(name);

    foreach ((ItemId otherId, string otherName) in others)
    {
      if (otherId == id)
      {
        throw new DomainRuleException(string.Format(idTakenFormat, id));
      }

      if (ItemName.IsSame(otherName, name))
      {
        throw new DomainRuleException(string.Format(nameTakenFormat, otherName));
      }
    }
  }
}
