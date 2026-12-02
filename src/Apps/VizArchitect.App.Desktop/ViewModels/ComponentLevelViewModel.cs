using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One component's level of the map: a box per build unit in it, and a line per link between them.
/// </summary>
public partial class ComponentLevelViewModel : MapLevelViewModel
{
  private readonly Func<IReadOnlyList<BuildUnitRef>, Task> generateCode;
  private readonly Action<CodeScopeRef> openCode;
  private readonly Func<CodeShowOptions> showOptions;

  /// <summary>
  /// Creates the level of the component with the given ID.
  /// </summary>
  /// <param name="openSystem">The system shown.</param>
  /// <param name="componentId">The component shown.</param>
  /// <param name="dialogs">Asks the user things.</param>
  /// <param name="generateCode">Generates build units' code, showing the map as busy.</param>
  /// <param name="openCode">Shows a code level, such as a build unit's.</param>
  /// <param name="showOptions">What the View menu says to show: platform libraries, external packages.</param>
  /// <param name="openInEditor">Opens a build unit's code in the code editor, or shows why it can't be opened.</param>
  public ComponentLevelViewModel(
    IOpenSystem openSystem,
    ItemId componentId,
    IDialogService dialogs,
    Func<IReadOnlyList<BuildUnitRef>, Task> generateCode,
    Action<CodeScopeRef> openCode,
    Func<CodeShowOptions> showOptions,
    Func<CodeSpotDto, Task> openInEditor)
    : base(openSystem, dialogs, openInEditor)
  {
    ComponentId = componentId;
    this.generateCode = generateCode;
    this.openCode = openCode;
    this.showOptions = showOptions;

    MapMenuItems = new[]
    {
      new MapMenuItemViewModel(MapText.AddBuildUnit, AddBuildUnitCommand),
    };

    Reload(null);
  }

  /// <summary>
  /// The ID of the component shown.
  /// </summary>
  public ItemId ComponentId { get; private set; }

  /// <inheritdoc />
  public override IReadOnlyList<MapMenuItemViewModel> MapMenuItems { get; }

  /// <inheritdoc />
  /// <remarks>
  /// Generate Code becomes Refresh Code once the selected build unit has been generated.
  /// </remarks>
  protected override IReadOnlyList<MapMenuItemViewModel> LevelBoxMenuItems
  {
    get
    {
      string generateHeader = SelectedBuildUnitOrNull()?.HasCode == true ? MapText.RefreshCode : MapText.GenerateCode;

      List<MapMenuItemViewModel> items = new List<MapMenuItemViewModel>
      {
        new MapMenuItemViewModel(MapText.Open, OpenSelectedBuildUnitCommand),
        new MapMenuItemViewModel(MapText.EditBuildUnit, EditBuildUnitCommand),
        new MapMenuItemViewModel(MapText.RenameBuildUnit, RenameBuildUnitCommand),
        new MapMenuItemViewModel(MapText.EditCode, EditCodeCommand),
        new MapMenuItemViewModel(generateHeader, GenerateCodeCommand),
        ExpandOrCollapseMenuItem(),
      };

      items.AddRange(OpenInEditorMenuItems());
      items.Add(HideMenuItem());
      items.Add(ShowConnectionsToMenuItem());
      items.Add(ShowConnectionsFromMenuItem());
      items.Add(new MapMenuItemViewModel(MapText.RemoveBuildUnit, RemoveBuildUnitCommand));
      return items;
    }
  }

  /// <inheritdoc />
  /// <remarks>Remove for a hand-made link; Refresh for a mismatched code line; Show Breakdown for a rolled-up one.</remarks>
  protected override IReadOnlyList<MapMenuItemViewModel> LevelLineMenuItems
  {
    get
    {
      List<MapMenuItemViewModel> items = new List<MapMenuItemViewModel>();
      bool isCodeLine = SelectedLine is not null && SelectedLine.Link is null;
      if (!isCodeLine)
      {
        items.Add(new MapMenuItemViewModel(MapText.RemoveIntegration, RemoveIntegrationCommand));
      }

      items.AddRange(RefreshMenuItems());
      items.AddRange(BreakdownMenuItems());
      return items;
    }
  }

  /// <inheritdoc />
  public override CodeScopeRef? FindScope => CodeScopeRef.ForComponent(ComponentId);

  /// <inheritdoc />
  public override string EmptyHint => MapText.EmptyComponentHint;

  /// <inheritdoc />
  public override int Depth => 2;

  /// <inheritdoc />
  public override IRelayCommand<MapBoxViewModel?> OpenBoxCommand => OpenBuildUnitCommand;

  /// <inheritdoc />
  public override IAsyncRelayCommand RemoveSelectedCommand => RemoveSelectedItemCommand;

  /// <inheritdoc />
  protected override IReadOnlyList<SourcePointDto> ItemSourcePointsOf(MapBoxViewModel box)
  {
    return OpenSystem.SourcePointsOn(ItemKind.BuildUnit);
  }

  /// <summary>
  /// Keeps showing the component after its ID changed to <paramref name="newId"/>.
  /// </summary>
  public void FollowIdChange(ItemId newId)
  {
    ComponentId = newId;
    Reload(null);
  }

  /// <inheritdoc />
  protected override LinkEndRef LinkEndOf(MapBoxViewModel box) => LinkEndRef.ForBuildUnit(ComponentId, box.Id!);

  /// <inheritdoc />
  protected override PlanDraftPlace DraftPlaceFor(PaletteItemViewModel item, MapBoxViewModel? into) => PlanDraftPlace.InComponent(ComponentId);

  /// <inheritdoc />
  protected override async Task<LinkEndRef?> AddItemForLink()
  {
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(OpenSystem, ComponentId, Dialogs);
    bool isAdded = await Dialogs.ShowDialog(dialog);
    if (!isAdded || dialog.AddedId is null)
    {
      return null;
    }

    return LinkEndRef.ForBuildUnit(ComponentId, dialog.AddedId);
  }

  /// <inheritdoc />
  protected override PlanItemRef? PlanItemOf(MapBoxViewModel box)
  {
    if (box.Node is CodeBoxRef node)
    {
      return PlanItemRefs.OfCodeBox(node, box.CodeKind);
    }

    return PlanItemRef.ForBuildUnit(ComponentId, box.Id!);
  }

  /// <inheritdoc />
  protected override void Reload(ItemIdChange? idChange)
  {
    CodeMapDto codeMap = ComponentCodeMap();
    List<MapBoxViewModel> boxes = new List<MapBoxViewModel>();
    foreach (BuildUnitDto buildUnit in BuildUnits())
    {
      string? previousKey = PreviousKeyOf(buildUnit, idChange);
      BoxStatus status = BoxStatus.Of(buildUnit.LastGeneratedAt, buildUnit.CodeProblem, buildUnit.IsMarkedNew);
      MapBoxViewModel box = new MapBoxViewModel(buildUnit.Id, buildUnit.Name, previousKey, BoxOwnership.Owned, status, buildUnit.PlanStatus);
      CodeBoxDto? codeBox = codeMap.Boxes.FirstOrDefault(candidate => IsBuildUnit(candidate.Ref, buildUnit.Id));
      boxes.Add(codeBox is null ? box : box.WithCode(codeBox));
    }

    IEnumerable<MapBoxViewModel> codeBoxes = codeMap.Boxes
      .Where(box => !IsOwnBuildUnit(box.Ref))
      .Select(MapBoxViewModel.ForCode);

    IEnumerable<MapLineViewModel> codeLines = codeMap.Lines.Select(line => LineFor(line, KeyOfCodeBox));
    ReplaceBoxes(boxes.Concat(codeBoxes));
    ReplaceLines(codeLines);
  }

  // The component's build units, the packages their code uses, and every line (rolled-up code
  // lines and saved links, merged where they join the same boxes), as Core works them out. Empty if
  // the component is gone.
  private CodeMapDto ComponentCodeMap()
  {
    CodeShowOptions options = showOptions();

    CodeMapRequest request = new CodeMapRequest(
      CodeScopeRef.ForComponent(ComponentId),
      Expanded.ToList(),
      options.ShowsPlatformLibraries,
      options.ShowsExternalPackages,
      Collapsed: Collapsed.ToList());

    try
    {
      return OpenSystem.CodeMapFor(request);
    }
    catch (DomainRuleException)
    {
      return new CodeMapDto(Array.Empty<CodeBoxDto>(), Array.Empty<CodeLineDto>(), Array.Empty<CodeCrumbDto>());
    }
  }

  private bool IsBuildUnit(CodeBoxRef box, ItemId buildUnitId)
  {
    return IsOwnBuildUnit(box) && box.Owner.BuildUnit!.Value.Id == buildUnitId;
  }

  // A code box that stands for one of this component's own build units, which already have boxes.
  private bool IsOwnBuildUnit(CodeBoxRef box)
  {
    return box.Key is null && box.Owner.BuildUnit?.ComponentId == ComponentId;
  }

  // On this level, a build unit of the component is drawn as its own box, keyed by its ID.
  private string KeyOfCodeBox(CodeBoxRef box)
  {
    if (IsOwnBuildUnit(box))
    {
      return box.Owner.BuildUnit!.Value.Id.Value;
    }

    return MapBoxViewModel.KeyOf(box);
  }

  /// <inheritdoc />
  protected override void OnSelectionChanged()
  {
    OpenSelectedBuildUnitCommand.NotifyCanExecuteChanged();
    EditBuildUnitCommand.NotifyCanExecuteChanged();
    RenameBuildUnitCommand.NotifyCanExecuteChanged();
    EditCodeCommand.NotifyCanExecuteChanged();
    GenerateCodeCommand.NotifyCanExecuteChanged();
    RemoveBuildUnitCommand.NotifyCanExecuteChanged();
    RemoveSelectedItemCommand.NotifyCanExecuteChanged();
    AddBuildUnitCommand.NotifyCanExecuteChanged();
    OnPropertyChanged(nameof(BoxMenuItems));
  }

  [RelayCommand(CanExecute = nameof(CanAddBuildUnit))]
  private async Task AddBuildUnit()
  {
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForAdd(OpenSystem, ComponentId, Dialogs);
    bool isAdded = await Dialogs.ShowDialog(dialog);
    if (!isAdded || dialog.AddedId is null)
    {
      return;
    }

    await OfferToGenerate(dialog.AddedId, null);
  }

  // Once a build unit has a language adapter and a new code path, the user is asked whether to
  // generate its code now.
  private async Task OfferToGenerate(ItemId buildUnitId, CodePath? previousCodePath)
  {
    BuildUnitDto? buildUnit = BuildUnits().FirstOrDefault(candidate => candidate.Id == buildUnitId);
    if (buildUnit?.LanguageAdapterId is null || buildUnit.CodePath is null || buildUnit.CodePath == previousCodePath)
    {
      return;
    }

    bool isConfirmed = await Dialogs.Confirm(DialogText.GenerateNowTitle, DialogText.GenerateNowQuestion, DialogText.Generate);
    if (!isConfirmed)
    {
      return;
    }

    BuildUnitRef buildUnitRef = new BuildUnitRef(ComponentId, buildUnitId);
    await generateCode(new[] { buildUnitRef });
  }

  // A build unit opens to its code level: its top namespaces or folders. A box from elsewhere (a
  // package, or another component or its build unit) opens to its own level.
  [RelayCommand]
  private void OpenBuildUnit(MapBoxViewModel? box)
  {
    if (box?.Id is ItemId buildUnitId)
    {
      CodeOwnerRef owner = CodeOwnerRef.ForBuildUnit(ComponentId, buildUnitId);
      openCode(CodeScopeRef.ForBox(CodeBoxRef.ForOwner(owner)));
      return;
    }

    if (box?.Node is CodeBoxRef node && box.CanExpand)
    {
      openCode(CodeScopeRef.ForBox(node));
    }
  }

  [RelayCommand(CanExecute = nameof(HasSelectedBox))]
  private void OpenSelectedBuildUnit() => OpenBuildUnit(SelectedBox);

  [RelayCommand(CanExecute = nameof(CanEditSelectedBuildUnit))]
  private async Task EditBuildUnit()
  {
    BuildUnitDto buildUnit = SelectedBuildUnit();
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForEdit(OpenSystem, buildUnit, Dialogs);
    bool isEdited = await Dialogs.ShowDialog(dialog);
    if (!isEdited)
    {
      return;
    }

    ItemId editedId = ItemId.Parse(dialog.IdText);
    await OfferToGenerate(editedId, buildUnit.CodePath);
  }

  [RelayCommand(CanExecute = nameof(CanEditSelectedBuildUnit))]
  private async Task RenameBuildUnit()
  {
    BuildUnitDto buildUnit = SelectedBuildUnit();
    RenameBuildUnitDialogViewModel dialog = new RenameBuildUnitDialogViewModel(OpenSystem, buildUnit);
    await Dialogs.ShowDialog(dialog);
  }

  [RelayCommand(CanExecute = nameof(CanEditSelectedBuildUnit))]
  private async Task EditCode()
  {
    BuildUnitDto buildUnit = SelectedBuildUnit();
    CodePathDialogViewModel dialog = new CodePathDialogViewModel(OpenSystem, buildUnit, Dialogs);
    bool isEdited = await Dialogs.ShowDialog(dialog);
    if (!isEdited)
    {
      return;
    }

    await OfferToGenerate(buildUnit.Id, buildUnit.CodePath);
  }

  /// <inheritdoc />
  protected override Task GenerateBuildUnit(BuildUnitRef buildUnit) => generateCode(new[] { buildUnit });

  [RelayCommand(CanExecute = nameof(CanEditSelectedBuildUnit))]
  private async Task GenerateCode()
  {
    BuildUnitDto buildUnit = SelectedBuildUnit();
    BuildUnitRef buildUnitRef = new BuildUnitRef(ComponentId, buildUnit.Id);
    await generateCode(new[] { buildUnitRef });
  }

  [RelayCommand(CanExecute = nameof(CanRemoveSelected))]
  private async Task RemoveBuildUnit()
  {
    BuildUnitDto buildUnit = SelectedBuildUnit();
    string question = RemoveQuestionFor(buildUnit);
    bool isConfirmed = await Dialogs.Confirm(DialogText.RemoveBuildUnitTitle, question, DialogText.Remove);
    if (!isConfirmed)
    {
      return;
    }

    OpenSystem.RemoveBuildUnit(ComponentId, buildUnit.Id);
  }

  // Delete and Backspace remove whichever is selected: a line straight away, a build unit after
  // asking.
  [RelayCommand(CanExecute = nameof(CanRemoveSelectedItem))]
  private async Task RemoveSelectedItem()
  {
    if (SelectedLine is not null)
    {
      await RemoveIntegration();
      return;
    }

    await RemoveBuildUnit();
  }

  // The remove question names the build unit and, if it has links either way, says how many of
  // each pattern go with it.
  private string RemoveQuestionFor(BuildUnitDto buildUnit)
  {
    List<IntegrationDto> links = OpenSystem.Current.Integrations
      .Where(integration => Touches(integration.Link, buildUnit.Id))
      .ToList();

    if (links.Count == 0)
    {
      return string.Format(CultureInfo.CurrentCulture, DialogText.RemoveBuildUnitQuestionFormat, buildUnit.Name);
    }

    string heading = string.Format(CultureInfo.CurrentCulture, DialogText.RemoveWithLinksQuestionFormat, buildUnit.Name);
    IEnumerable<string> lines = new[] { heading }.Concat(LinkCountLines(links));
    return string.Join(Environment.NewLine, lines);
  }

  private bool Touches(IntegrationRef link, ItemId buildUnitId)
  {
    bool isSource = link.Source.ComponentId == ComponentId && link.Source.Id == buildUnitId;
    bool isTarget = link.Target.ComponentId == ComponentId && link.Target.Id == buildUnitId;
    return isSource || isTarget;
  }

  // A build unit whose ID just changed gets a new box key; the map keeps it where it was by its
  // previous key.
  private static string? PreviousKeyOf(BuildUnitDto buildUnit, ItemIdChange? idChange)
  {
    if (idChange is not { Kind: ItemKind.BuildUnit } buildUnitIdChange)
    {
      return null;
    }

    bool isInThisComponent = buildUnitIdChange.ComponentId == buildUnit.ComponentId;
    bool isThisBuildUnit = buildUnitIdChange.Id == buildUnit.Id;
    if (!isInThisComponent || !isThisBuildUnit)
    {
      return null;
    }

    return buildUnitIdChange.PreviousId.Value;
  }

  private bool HasSelectedBox() => SelectedBox is not null;

  // Only this component's own build units can be edited, generated or removed here.
  private bool HasSelectedBuildUnit() => SelectedBuildUnitOrNull() is not null;

  private bool CanAddBuildUnit() => CanEdit();

  private bool CanEditSelectedBuildUnit() => HasSelectedBuildUnit() && CanEdit();

  private bool CanRemoveSelected() => CanEditSelectedBuildUnit() && Linking is null;

  private bool CanRemoveSelectedItem()
  {
    bool hasSelection = HasSelectedBuildUnit() || SelectedLine is not null;
    return hasSelection && Linking is null && CanEdit();
  }

  private BuildUnitDto? SelectedBuildUnitOrNull()
  {
    if (SelectedBox?.Id is null)
    {
      return null;
    }

    return BuildUnits().FirstOrDefault(buildUnit => buildUnit.Id == SelectedBox.Id);
  }

  private BuildUnitDto SelectedBuildUnit()
  {
    ItemId selectedId = SelectedBox!.Id!;
    return BuildUnits().Single(buildUnit => buildUnit.Id == selectedId);
  }

  private IReadOnlyList<BuildUnitDto> BuildUnits()
  {
    ComponentDto? component = OpenSystem.Current.Components.FirstOrDefault(candidate => candidate.Id == ComponentId);
    if (component is null)
    {
      return Array.Empty<BuildUnitDto>();
    }

    return component.BuildUnits;
  }
}
