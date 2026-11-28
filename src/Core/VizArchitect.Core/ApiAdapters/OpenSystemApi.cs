using VizArchitect.Core.Api;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Systems.Integrations;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.ApiAdapters;

/// <summary>
/// <see cref="IOpenSystem"/> over Core's <see cref="OpenSystem"/>: each edit becomes one of Core's
/// change classes passed to <see cref="OpenSystem.Apply"/>, reads come back as DTOs, and Core's
/// change event is raised again with only the ID change screens need.
/// </summary>
public sealed class OpenSystemApi : IOpenSystem
{
  private readonly OpenSystem openSystem;

  /// <summary>
  /// Wraps an open system.
  /// </summary>
  public OpenSystemApi(OpenSystem openSystem)
  {
    this.openSystem = openSystem;
    openSystem.Changed += OnOpenSystemChanged;
  }

  /// <inheritdoc />
  public event EventHandler<OpenSystemChangedEventArgs>? Changed;

  /// <inheritdoc />
  public SystemDto Current => SystemMapper.ToDto(openSystem.System);

  /// <inheritdoc />
  public string? FolderPath => openSystem.FolderPath;

  /// <inheritdoc />
  public bool HasUnsavedChanges => openSystem.HasUnsavedChanges;

  /// <inheritdoc />
  public string? CodeLocation => openSystem.CodeLocation;

  /// <inheritdoc />
  public CodeLocationsDto CodeLocations => SystemMapper.CodeLocationsOf(openSystem);

  /// <inheritdoc />
  public CodePath CodePathFor(string text) => openSystem.CodePathFor(text);

  /// <inheritdoc />
  public IReadOnlyList<SourcePointDto> SourcePointsOn(ItemKind kind)
  {
    return IntegrationCatalog.BuiltIn
      .SourcePointsOn(kind)
      .Select(SystemMapper.ToDto)
      .ToList();
  }

  /// <inheritdoc />
  public LinkTargetsDto LinkTargetsFor(LinkEndRef source, ItemId sourcePointId)
  {
    LinkEnd sourceEnd = SystemMapper.ToDomain(source);
    LinkTargets targets = openSystem.System.LinkTargetsFor(sourceEnd, sourcePointId);
    return SystemMapper.ToDto(targets);
  }

  /// <inheritdoc />
  public void EditSystemDetails(ItemId id, string name, string? description)
  {
    openSystem.Apply(new EditSystemDetailsChange(id, name, description));
  }

  /// <inheritdoc />
  public void AddExternalSystem(ItemId id, string name, string? description)
  {
    openSystem.Apply(new AddExternalSystemChange(id, name, description));
  }

  /// <inheritdoc />
  public void EditExternalSystem(ItemId currentId, ItemId id, string name, string? description)
  {
    openSystem.Apply(new EditExternalSystemChange(currentId, id, name, description));
  }

  /// <inheritdoc />
  public void RemoveExternalSystem(ItemId id)
  {
    openSystem.Apply(new RemoveExternalSystemChange(id));
  }

  /// <inheritdoc />
  public void AddComponent(ItemId id, string name, string? description)
  {
    openSystem.Apply(new AddComponentChange(id, name, description));
  }

  /// <inheritdoc />
  public void EditComponent(ItemId currentId, ItemId id, string name, string? description)
  {
    openSystem.Apply(new EditComponentChange(currentId, id, name, description));
  }

  /// <inheritdoc />
  public void RemoveComponent(ItemId id) => openSystem.Apply(new RemoveComponentChange(id));

  /// <inheritdoc />
  public void AddBuildUnit(ItemId componentId, ItemId id, string name, string? description, CodePath? codePath)
  {
    openSystem.Apply(new AddBuildUnitChange(componentId, id, name, description, codePath));
  }

  /// <inheritdoc />
  public void EditBuildUnit(
    ItemId componentId,
    ItemId currentId,
    ItemId id,
    string name,
    string? description,
    CodePath? codePath)
  {
    EditBuildUnitChange change = new EditBuildUnitChange(componentId, currentId, id, name, description, codePath);
    openSystem.Apply(change);
  }

  /// <inheritdoc />
  public void RemoveBuildUnit(ItemId componentId, ItemId id)
  {
    openSystem.Apply(new RemoveBuildUnitChange(componentId, id));
  }

  /// <inheritdoc />
  public void AddIntegration(IntegrationRef link)
  {
    Integration integration = SystemMapper.ToDomain(link);
    openSystem.Apply(new AddIntegrationChange(integration));
  }

  /// <inheritdoc />
  public void RemoveIntegration(IntegrationRef link)
  {
    Integration integration = SystemMapper.ToDomain(link);
    openSystem.Apply(new RemoveIntegrationChange(integration));
  }

  /// <inheritdoc />
  public Task Save(string? folderPath) => openSystem.Save(folderPath);

  /// <inheritdoc />
  public Task SetMachineCodeLocation(string absolutePath) => openSystem.SetMachineCodeLocation(absolutePath);

  /// <inheritdoc />
  public Task SetSharedCodeLocation(string absolutePath) => openSystem.SetSharedCodeLocation(absolutePath);

  /// <inheritdoc />
  public Task PickCodeLocationSource(CodeLocationSource source) => openSystem.PickCodeLocationSource(source);

  private void OnOpenSystemChanged(object? sender, SystemChangedEventArgs args)
  {
    ItemIdChange? idChange = SystemMapper.IdChangeOf(args.Change);
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(idChange));
  }
}
