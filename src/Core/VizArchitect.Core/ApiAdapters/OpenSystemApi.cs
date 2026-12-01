using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.CodeMaps;
using VizArchitect.Core.CodeSpots;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Finding;
using VizArchitect.Core.Generating;
using VizArchitect.Core.Storage;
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
  private readonly IReadOnlyList<ICodeAdapter> codeAdapters;
  private readonly IDiskProbe disk;
  private readonly CodeGeneration generation;
  private CodeIndex? codeIndex;
  private CodeSpotFinder? spotFinder;

  /// <summary>
  /// Wraps an open system.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="codeAdapters">Every language adapter build units can use.</param>
  /// <param name="disk">What's on this machine's disk, for where each code map box's code is.</param>
  public OpenSystemApi(OpenSystem openSystem, IReadOnlyList<ICodeAdapter> codeAdapters, IDiskProbe disk)
  {
    this.openSystem = openSystem;
    this.codeAdapters = codeAdapters;
    this.disk = disk;
    generation = new CodeGeneration(codeAdapters, () => DateTimeOffset.Now);
    openSystem.Changed += OnOpenSystemChanged;
    openSystem.FolderChanged += OnFolderChanged;
  }

  /// <inheritdoc />
  public event EventHandler<OpenSystemChangedEventArgs>? Changed;

  /// <inheritdoc />
  public event EventHandler? FolderChanged;

  /// <inheritdoc />
  public SystemDto Current => SystemMapper.ToDto(openSystem.System, openSystem.MarkedNew);

  /// <inheritdoc />
  public bool IsGenerating => openSystem.IsGenerating;

  /// <inheritdoc />
  public IReadOnlyList<IntegrationPatternDto> IntegrationPatterns
  {
    get
    {
      return IntegrationCatalog.BuiltIn.Patterns
        .Select(pattern => new IntegrationPatternDto(pattern.Id, pattern.Name))
        .ToList();
    }
  }

  /// <inheritdoc />
  public CodeMapDto CodeMapFor(CodeMapRequest request)
  {
    codeIndex ??= new CodeIndex(openSystem.System);
    CodeMapQuery query = CodeMapMapper.ToQuery(request, openSystem.System.CodeGrouping);
    CodeMap map = CodeMapBuilder.Build(openSystem.System, codeIndex, query, openSystem.MarkedNew);
    CodeMapDto mapDto = CodeMapMapper.ToDto(map);

    spotFinder ??= new CodeSpotFinder(openSystem.System, openSystem.CodeLocation, disk);
    return spotFinder.WithSpots(mapDto);
  }

  /// <inheritdoc />
  public IReadOnlyList<FoundItemDto> Find(FindRequest request)
  {
    codeIndex ??= new CodeIndex(openSystem.System);
    CodeScope? scope = null;
    if (request.Scope is CodeScopeRef scopeRef)
    {
      scope = CodeMapMapper.ToDomain(scopeRef);
    }

    IReadOnlyList<FoundItem> found = ItemFinder.Find(openSystem.System, codeIndex, request.Search, scope, request.SearchesEntireSystem);
    return found.Select(CodeMapMapper.ToDto).ToList();
  }

  /// <inheritdoc />
  public string? FolderPath => openSystem.FolderPath;

  /// <inheritdoc />
  public bool HasUnsavedChanges => openSystem.HasUnsavedChanges;

  /// <inheritdoc />
  public EditLockDto? EditLock => SystemMapper.EditLockOf(openSystem);

  /// <inheritdoc />
  public bool CanEdit => openSystem.CanEdit;

  /// <inheritdoc />
  public string? CodeLocation => openSystem.CodeLocation;

  /// <inheritdoc />
  public CodeLocationsDto CodeLocations => SystemMapper.CodeLocationsOf(openSystem);

  /// <inheritdoc />
  public IReadOnlyList<LanguageAdapterDto> LanguageAdapters
  {
    get
    {
      return codeAdapters
        .Select(adapter => new LanguageAdapterDto(adapter.Id, adapter.Name))
        .ToList();
    }
  }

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
  public void SetCodeGrouping(CodeGrouping grouping) => openSystem.Apply(new SetCodeGroupingChange(grouping));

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
  public void AddBuildUnit(
    ItemId componentId,
    ItemId id,
    string name,
    string? description,
    CodePath? codePath,
    ItemId? languageAdapterId)
  {
    RequireKnownAdapter(languageAdapterId);

    AddBuildUnitChange change = new AddBuildUnitChange(componentId, id, name, description, codePath, languageAdapterId);
    openSystem.Apply(change);
  }

  /// <inheritdoc />
  public void EditBuildUnit(
    ItemId componentId,
    ItemId currentId,
    ItemId id,
    string name,
    string? description,
    CodePath? codePath,
    ItemId? languageAdapterId)
  {
    RequireKnownAdapter(languageAdapterId);

    EditBuildUnitChange change = new EditBuildUnitChange(
      componentId,
      currentId,
      id,
      name,
      description,
      codePath,
      languageAdapterId);

    openSystem.Apply(change);
  }

  /// <inheritdoc />
  public Task GenerateCode(IReadOnlyList<BuildUnitRef> buildUnits)
  {
    List<BuildUnitKey> keys = buildUnits.Select(SystemMapper.ToDomain).ToList();
    return generation.Run(openSystem, keys);
  }

  /// <inheritdoc />
  public Task RefreshAllCode() => generation.RunAll(openSystem);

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

  /// <inheritdoc />
  public void TakeOverEditLock() => openSystem.TakeOverEditLock();

  /// <inheritdoc />
  public void Close() => openSystem.Close();

  private void RequireKnownAdapter(ItemId? languageAdapterId)
  {
    if (languageAdapterId is null)
    {
      return;
    }

    if (!codeAdapters.Any(adapter => adapter.Id == languageAdapterId))
    {
      throw new DomainRuleException($"There's no language adapter with the ID \"{languageAdapterId}\".");
    }
  }

  private void OnFolderChanged(object? sender, EventArgs args) => FolderChanged?.Invoke(this, args);

  // The code index and spot finder are rebuilt on the next read after any change, code location
  // changes included.
  private void OnOpenSystemChanged(object? sender, SystemChangedEventArgs args)
  {
    codeIndex = null;
    spotFinder = null;
    ItemIdChange? idChange = SystemMapper.IdChangeOf(args.Change);
    Changed?.Invoke(this, new OpenSystemChangedEventArgs(idChange));
  }
}
