using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a build unit's ID, name, description, code path and language adapter, to add a build
/// unit to a component or edit one.
/// </summary>
public partial class BuildUnitDialogViewModel : ItemDetailsDialogViewModel
{
  private readonly IOpenSystem openSystem;
  private readonly ItemId componentId;
  private readonly ItemId? editedBuildUnitId;

  [ObservableProperty]
  private LanguageAdapterChoice selectedAdapter;

  [ObservableProperty]
  private ComponentChoice selectedComponent;

  private BuildUnitDialogViewModel(
    IOpenSystem openSystem,
    ItemId componentId,
    BuildUnitDto? editedBuildUnit,
    IDialogService dialogs,
    string title)
    : base(
      title,
      editedBuildUnit?.Id.Value ?? string.Empty,
      editedBuildUnit?.Name ?? string.Empty,
      editedBuildUnit?.Description)
  {
    this.openSystem = openSystem;
    this.componentId = componentId;
    editedBuildUnitId = editedBuildUnit?.Id;
    CodePath = new CodePathFieldViewModel(openSystem, dialogs, editedBuildUnit?.CodePath?.Value);
    LanguageAdapters = ChoicesFrom(openSystem.LanguageAdapters);
    selectedAdapter = FirstSelected(LanguageAdapters, editedBuildUnit);
    Components = openSystem.Current.Components.Select(component => new ComponentChoice(component.Id, component.Name)).ToList();
    selectedComponent = Components.First(choice => choice.Id == componentId);
    IsComponentShown = editedBuildUnit is not null;
  }

  /// <summary>
  /// The components the build unit can be in, to move it to another.
  /// </summary>
  public IReadOnlyList<ComponentChoice> Components { get; }

  /// <summary>
  /// Whether the component can be changed: when editing a build unit, with or without a plan.
  /// </summary>
  public bool IsComponentShown { get; }

  /// <summary>
  /// The language adapters to pick from, with "None" first.
  /// </summary>
  public IReadOnlyList<LanguageAdapterChoice> LanguageAdapters { get; }

  /// <summary>
  /// The code path field. Blank means no code path.
  /// </summary>
  public CodePathFieldViewModel CodePath { get; }

  /// <summary>
  /// The ID of the build unit added, once an Add dialog's OK has added it; otherwise null.
  /// </summary>
  public ItemId? AddedId { get; private set; }

  /// <summary>
  /// A dialog that adds a new build unit to the component with the given ID.
  /// </summary>
  public static BuildUnitDialogViewModel ForAdd(IOpenSystem openSystem, ItemId componentId, IDialogService dialogs)
  {
    return new BuildUnitDialogViewModel(openSystem, componentId, null, dialogs, DialogText.AddBuildUnitTitle);
  }

  /// <summary>
  /// A dialog that edits a build unit, filled in with what it has now.
  /// </summary>
  public static BuildUnitDialogViewModel ForEdit(IOpenSystem openSystem, BuildUnitDto buildUnit, IDialogService dialogs)
  {
    return new BuildUnitDialogViewModel(openSystem, buildUnit.ComponentId, buildUnit, dialogs, DialogText.EditBuildUnitTitle);
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    string? optionalDescription = OptionalText(Description);
    CodePath? codePath = CodePathOf(openSystem, CodePath.Text);
    ItemId? languageAdapterId = SelectedAdapter.Id;

    if (editedBuildUnitId is null)
    {
      openSystem.AddBuildUnit(componentId, id, Name, optionalDescription, codePath, languageAdapterId);
      AddedId = id;
      return;
    }

    openSystem.EditBuildUnit(componentId, editedBuildUnitId, id, Name, optionalDescription, codePath, languageAdapterId);
    if (IsComponentShown && SelectedComponent.Id != componentId)
    {
      BuildUnitRef edited = new BuildUnitRef(componentId, id);
      openSystem.MoveBuildUnits(new[] { edited }, SelectedComponent.Id);
    }
  }

  /// <summary>
  /// Turns the code path field's text into a code path, or null when it's blank.
  /// </summary>
  /// <exception cref="DomainRuleException">The path can't be a code path.</exception>
  internal static CodePath? CodePathOf(IOpenSystem openSystem, string text)
  {
    string? optionalText = OptionalText(text);
    if (optionalText is null)
    {
      return null;
    }

    return openSystem.CodePathFor(optionalText);
  }

  private static IReadOnlyList<LanguageAdapterChoice> ChoicesFrom(IReadOnlyList<LanguageAdapterDto> adapters)
  {
    List<LanguageAdapterChoice> choices = new List<LanguageAdapterChoice>
    {
      new LanguageAdapterChoice(null, DialogText.NoLanguageAdapter),
    };

    choices.AddRange(adapters.Select(adapter => new LanguageAdapterChoice(adapter.Id, adapter.Name)));
    return choices;
  }

  // A new build unit starts with the only adapter there is, if there's just one; an edited one
  // starts with its own.
  private static LanguageAdapterChoice FirstSelected(
    IReadOnlyList<LanguageAdapterChoice> choices,
    BuildUnitDto? editedBuildUnit)
  {
    if (editedBuildUnit is not null)
    {
      return choices.FirstOrDefault(choice => choice.Id == editedBuildUnit.LanguageAdapterId) ?? choices[0];
    }

    if (choices.Count == 2)
    {
      return choices[1];
    }

    return choices[0];
  }
}
