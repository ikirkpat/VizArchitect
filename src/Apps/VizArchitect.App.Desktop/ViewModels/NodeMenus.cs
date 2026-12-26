using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The menu items that change a component, a build unit or an external system, and the commands they
/// run on the one a level has selected. Each level decides where they go in its menus.
/// </summary>
public sealed class NodeMenus
{
  private readonly IOpenSystem openSystem;
  private readonly IDialogService dialogs;
  private readonly MapActivity activity;
  private readonly Func<CodeOwnerRef?> selected;
  private readonly Func<CodeOwnerRef?> removable;
  private readonly Func<bool> canEdit;
  private readonly Func<bool> canRemove;
  private readonly Func<IReadOnlyList<BuildUnitRef>, Task> generateCode;

  /// <summary>
  /// Creates the menu items of a level.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="dialogs">Shows the dialogs, and asks before anything is removed.</param>
  /// <param name="activity">Runs the writes in the background.</param>
  /// <param name="selected">The one selected item the level can edit; null for none.</param>
  /// <param name="removable">The one selected item the level can remove; null for none.</param>
  /// <param name="canEdit">Whether the level can make changes now.</param>
  /// <param name="canRemove">Whether the level can remove items now.</param>
  /// <param name="generateCode">Generates build units' code; null on a level without build units.</param>
  public NodeMenus(
    IOpenSystem openSystem,
    IDialogService dialogs,
    MapActivity activity,
    Func<CodeOwnerRef?> selected,
    Func<CodeOwnerRef?> removable,
    Func<bool> canEdit,
    Func<bool> canRemove,
    Func<IReadOnlyList<BuildUnitRef>, Task>? generateCode = null)
  {
    this.openSystem = openSystem;
    this.dialogs = dialogs;
    this.activity = activity;
    this.selected = selected;
    this.removable = removable;
    this.canEdit = canEdit;
    this.canRemove = canRemove;
    this.generateCode = generateCode ?? (buildUnits => Task.CompletedTask);

    EditComponentCommand = new AsyncRelayCommand(EditComponent, () => ComponentOf(selected()) is not null && canEdit());
    RenameComponentCommand = new AsyncRelayCommand(RenameComponent, () => ComponentOf(selected()) is not null && canEdit());
    RemoveComponentCommand = new AsyncRelayCommand(RemoveComponent, () => ComponentOf(removable()) is not null && canRemove());
    EditBuildUnitCommand = new AsyncRelayCommand(EditBuildUnit, CanEditBuildUnit);
    RenameBuildUnitCommand = new AsyncRelayCommand(RenameBuildUnit, CanEditBuildUnit);
    EditCodeCommand = new AsyncRelayCommand(EditCode, CanEditBuildUnit);
    GenerateCodeCommand = new AsyncRelayCommand(GenerateCode, CanEditBuildUnit);
    RemoveBuildUnitCommand = new AsyncRelayCommand(RemoveBuildUnit, () => BuildUnitOf(removable()) is not null && canRemove());
    EditExternalSystemCommand = new AsyncRelayCommand(EditExternalSystem, () => ExternalSystemOf(selected()) is not null && canEdit());
    RenameExternalSystemCommand = new AsyncRelayCommand(RenameExternalSystem, () => ExternalSystemOf(selected()) is not null && canEdit());
    RemoveExternalSystemCommand = new AsyncRelayCommand(RemoveExternalSystem, () => ExternalSystemOf(removable()) is not null && canRemove());
  }

  /// <summary>Edits the selected component in a dialog.</summary>
  public IAsyncRelayCommand EditComponentCommand { get; }

  /// <summary>Renames the selected component in a dialog.</summary>
  public IAsyncRelayCommand RenameComponentCommand { get; }

  /// <summary>Removes the selected component, after asking.</summary>
  public IAsyncRelayCommand RemoveComponentCommand { get; }

  /// <summary>Edits the selected build unit in a dialog.</summary>
  public IAsyncRelayCommand EditBuildUnitCommand { get; }

  /// <summary>Renames the selected build unit in a dialog.</summary>
  public IAsyncRelayCommand RenameBuildUnitCommand { get; }

  /// <summary>Changes where the selected build unit's code is, in a dialog.</summary>
  public IAsyncRelayCommand EditCodeCommand { get; }

  /// <summary>Generates or refreshes the selected build unit's code.</summary>
  public IAsyncRelayCommand GenerateCodeCommand { get; }

  /// <summary>Removes the selected build unit, after asking.</summary>
  public IAsyncRelayCommand RemoveBuildUnitCommand { get; }

  /// <summary>Edits the selected external system in a dialog.</summary>
  public IAsyncRelayCommand EditExternalSystemCommand { get; }

  /// <summary>Renames the selected external system in a dialog.</summary>
  public IAsyncRelayCommand RenameExternalSystemCommand { get; }

  /// <summary>Removes the selected external system, after asking.</summary>
  public IAsyncRelayCommand RemoveExternalSystemCommand { get; }

  /// <summary>Edit and Rename for a component.</summary>
  public IReadOnlyList<MapMenuItemViewModel> ComponentEditItems() => new[]
  {
    new MapMenuItemViewModel(MapText.EditComponent, EditComponentCommand),
    new MapMenuItemViewModel(MapText.RenameComponent, RenameComponentCommand),
  };

  /// <summary>Remove for a component.</summary>
  public MapMenuItemViewModel ComponentRemoveItem() => new MapMenuItemViewModel(MapText.RemoveComponent, RemoveComponentCommand);

  /// <summary>
  /// Edit, Rename, Edit Code and Generate Code for a build unit. Generate Code becomes Refresh Code
  /// once the selected build unit has been generated.
  /// </summary>
  public IReadOnlyList<MapMenuItemViewModel> BuildUnitEditItems()
  {
    string generateHeader = BuildUnitOf(selected())?.HasCode == true ? MapText.RefreshCode : MapText.GenerateCode;
    return new[]
    {
      new MapMenuItemViewModel(MapText.EditBuildUnit, EditBuildUnitCommand),
      new MapMenuItemViewModel(MapText.RenameBuildUnit, RenameBuildUnitCommand),
      new MapMenuItemViewModel(MapText.EditCode, EditCodeCommand),
      new MapMenuItemViewModel(generateHeader, GenerateCodeCommand),
    };
  }

  /// <summary>Remove for a build unit.</summary>
  public MapMenuItemViewModel BuildUnitRemoveItem() => new MapMenuItemViewModel(MapText.RemoveBuildUnit, RemoveBuildUnitCommand);

  /// <summary>Edit and Rename for an external system.</summary>
  public IReadOnlyList<MapMenuItemViewModel> ExternalSystemEditItems() => new[]
  {
    new MapMenuItemViewModel(MapText.EditExternalSystem, EditExternalSystemCommand),
    new MapMenuItemViewModel(MapText.RenameExternalSystem, RenameExternalSystemCommand),
  };

  /// <summary>Remove for an external system.</summary>
  public MapMenuItemViewModel ExternalSystemRemoveItem()
  {
    return new MapMenuItemViewModel(MapText.RemoveExternalSystem, RemoveExternalSystemCommand);
  }

  /// <summary>
  /// Tells the commands to check again whether they can run.
  /// </summary>
  public void NotifyCanExecuteChanged()
  {
    EditComponentCommand.NotifyCanExecuteChanged();
    RenameComponentCommand.NotifyCanExecuteChanged();
    RemoveComponentCommand.NotifyCanExecuteChanged();
    EditBuildUnitCommand.NotifyCanExecuteChanged();
    RenameBuildUnitCommand.NotifyCanExecuteChanged();
    EditCodeCommand.NotifyCanExecuteChanged();
    GenerateCodeCommand.NotifyCanExecuteChanged();
    RemoveBuildUnitCommand.NotifyCanExecuteChanged();
    EditExternalSystemCommand.NotifyCanExecuteChanged();
    RenameExternalSystemCommand.NotifyCanExecuteChanged();
    RemoveExternalSystemCommand.NotifyCanExecuteChanged();
  }

  /// <summary>
  /// Asks whether to generate a build unit's code now, once it has a language adapter and a new code
  /// path. Does nothing otherwise.
  /// </summary>
  /// <param name="buildUnitRef">The build unit.</param>
  /// <param name="previousCodePath">The code path it had before; null for none.</param>
  public async Task OfferToGenerate(BuildUnitRef buildUnitRef, CodePath? previousCodePath)
  {
    BuildUnitDto? buildUnit = BuildUnitOf(CodeOwnerRef.ForBuildUnit(buildUnitRef.ComponentId, buildUnitRef.Id));
    if (buildUnit?.LanguageAdapterId is null || buildUnit.CodePath is null || buildUnit.CodePath == previousCodePath)
    {
      return;
    }

    bool isConfirmed = await dialogs.Confirm(DialogText.GenerateNowTitle, DialogText.GenerateNowQuestion, DialogText.Generate);
    if (!isConfirmed)
    {
      return;
    }

    await generateCode(new[] { buildUnitRef });
  }

  private async Task EditComponent()
  {
    ComponentDialogViewModel dialog = ComponentDialogViewModel.ForEdit(openSystem, ComponentOf(selected())!);
    dialog.Activity = activity;
    await dialogs.ShowDialog(dialog);
  }

  private async Task RenameComponent()
  {
    RenameComponentDialogViewModel dialog = new RenameComponentDialogViewModel(openSystem, ComponentOf(selected())!);
    dialog.Activity = activity;
    await dialogs.ShowDialog(dialog);
  }

  private async Task RemoveComponent()
  {
    ComponentDto component = ComponentOf(removable())!;
    string question = string.Format(CultureInfo.CurrentCulture, DialogText.RemoveComponentQuestionFormat, component.Name);
    bool isConfirmed = await dialogs.Confirm(DialogText.RemoveComponentTitle, question, DialogText.Remove);
    if (!isConfirmed)
    {
      return;
    }

    await activity.WriteInBackground(() => openSystem.RemoveComponent(component.Id));
  }

  private bool CanEditBuildUnit() => BuildUnitOf(selected()) is not null && canEdit();

  private async Task EditBuildUnit()
  {
    BuildUnitDto buildUnit = BuildUnitOf(selected())!;
    BuildUnitDialogViewModel dialog = BuildUnitDialogViewModel.ForEdit(openSystem, buildUnit, dialogs);
    dialog.Activity = activity;
    bool isEdited = await dialogs.ShowDialog(dialog);
    if (!isEdited)
    {
      return;
    }

    ItemId editedId = ItemId.Parse(dialog.IdText);
    await OfferToGenerate(new BuildUnitRef(buildUnit.ComponentId, editedId), buildUnit.CodePath);
  }

  private async Task RenameBuildUnit()
  {
    RenameBuildUnitDialogViewModel dialog = new RenameBuildUnitDialogViewModel(openSystem, BuildUnitOf(selected())!);
    dialog.Activity = activity;
    await dialogs.ShowDialog(dialog);
  }

  private async Task EditCode()
  {
    BuildUnitDto buildUnit = BuildUnitOf(selected())!;
    CodePathDialogViewModel dialog = new CodePathDialogViewModel(openSystem, buildUnit, dialogs);
    dialog.Activity = activity;
    bool isEdited = await dialogs.ShowDialog(dialog);
    if (!isEdited)
    {
      return;
    }

    await OfferToGenerate(new BuildUnitRef(buildUnit.ComponentId, buildUnit.Id), buildUnit.CodePath);
  }

  private async Task GenerateCode()
  {
    BuildUnitDto buildUnit = BuildUnitOf(selected())!;
    BuildUnitRef buildUnitRef = new BuildUnitRef(buildUnit.ComponentId, buildUnit.Id);
    await generateCode(new[] { buildUnitRef });
  }

  private async Task RemoveBuildUnit()
  {
    BuildUnitDto buildUnit = BuildUnitOf(removable())!;
    IEnumerable<IntegrationDto> links = openSystem.Current.Integrations.Where(integration => Touches(integration.Link, buildUnit));
    string question = RemoveQuestionFor(buildUnit.Name, DialogText.RemoveBuildUnitQuestionFormat, links.ToList());
    bool isConfirmed = await dialogs.Confirm(DialogText.RemoveBuildUnitTitle, question, DialogText.Remove);
    if (!isConfirmed)
    {
      return;
    }

    await activity.WriteInBackground(() => openSystem.RemoveBuildUnit(buildUnit.ComponentId, buildUnit.Id));
  }

  private static bool Touches(IntegrationRef link, BuildUnitDto buildUnit)
  {
    bool isSource = link.Source.ComponentId == buildUnit.ComponentId && link.Source.Id == buildUnit.Id;
    bool isTarget = link.Target.ComponentId == buildUnit.ComponentId && link.Target.Id == buildUnit.Id;
    return isSource || isTarget;
  }

  private async Task EditExternalSystem()
  {
    ExternalSystemDialogViewModel dialog = ExternalSystemDialogViewModel.ForEdit(openSystem, ExternalSystemOf(selected())!);
    dialog.Activity = activity;
    await dialogs.ShowDialog(dialog);
  }

  private async Task RenameExternalSystem()
  {
    RenameExternalSystemDialogViewModel dialog = new RenameExternalSystemDialogViewModel(openSystem, ExternalSystemOf(selected())!);
    dialog.Activity = activity;
    await dialogs.ShowDialog(dialog);
  }

  private async Task RemoveExternalSystem()
  {
    ExternalSystemDto externalSystem = ExternalSystemOf(removable())!;
    LinkEndRef end = LinkEndRef.ForExternalSystem(externalSystem.Id);
    IEnumerable<IntegrationDto> links = openSystem.Current.Integrations
      .Where(integration => integration.Link.Source == end || integration.Link.Target == end);
    string question = RemoveQuestionFor(externalSystem.Name, DialogText.RemoveExternalSystemQuestionFormat, links.ToList());
    bool isConfirmed = await dialogs.Confirm(DialogText.RemoveExternalSystemTitle, question, DialogText.Remove);
    if (!isConfirmed)
    {
      return;
    }

    await activity.WriteInBackground(() => openSystem.RemoveExternalSystem(externalSystem.Id));
  }

  // The remove question names the item and, if it has links either way, says how many of each
  // pattern go with it.
  private static string RemoveQuestionFor(string name, string questionFormat, IReadOnlyList<IntegrationDto> links)
  {
    if (links.Count == 0)
    {
      return string.Format(CultureInfo.CurrentCulture, questionFormat, name);
    }

    string heading = string.Format(CultureInfo.CurrentCulture, DialogText.RemoveWithLinksQuestionFormat, name);
    IEnumerable<string> lines = links
      .GroupBy(link => link.PatternName)
      .Select(pattern => string.Format(CultureInfo.CurrentCulture, DialogText.LinkCountLineFormat, pattern.Key, pattern.Count()));
    return string.Join(Environment.NewLine, lines.Prepend(heading));
  }

  private ComponentDto? ComponentOf(CodeOwnerRef? item)
  {
    return item is { BuildUnit: null, ComponentId: ItemId id }
      ? openSystem.Current.Components.FirstOrDefault(component => component.Id == id)
      : null;
  }

  private BuildUnitDto? BuildUnitOf(CodeOwnerRef? item)
  {
    if (item?.BuildUnit is not BuildUnitRef buildUnitRef)
    {
      return null;
    }

    return openSystem.Current.Components
      .Where(component => component.Id == buildUnitRef.ComponentId)
      .SelectMany(component => component.BuildUnits)
      .FirstOrDefault(buildUnit => buildUnit.Id == buildUnitRef.Id);
  }

  private ExternalSystemDto? ExternalSystemOf(CodeOwnerRef? item)
  {
    return item?.ExternalSystemId is ItemId id
      ? openSystem.Current.ExternalSystems.FirstOrDefault(externalSystem => externalSystem.Id == id)
      : null;
  }
}
