using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a plan's ID, title, description and links (one per line), to start a plan or edit the
/// open one. A new plan can also be given a file to save to, anywhere; by default it goes in the
/// system's plans folder.
/// </summary>
public partial class PlanDialogViewModel : RuleCheckedDialogViewModel
{
  private const char LineBreak = '\n';

  private readonly IOpenSystem openSystem;
  private readonly IDialogService? dialogs;
  private readonly PlanRef? edited;

  [ObservableProperty]
  private string idText;

  [ObservableProperty]
  private string planTitle;

  [ObservableProperty]
  private string? description;

  [ObservableProperty]
  private string linksText;

  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(SaveToText))]
  private string? saveToPath;

  private PlanDialogViewModel(IOpenSystem openSystem, IDialogService? dialogs, PlanDto? edited, string title)
  {
    this.openSystem = openSystem;
    this.dialogs = dialogs;
    this.edited = edited?.Ref;
    Title = title;
    idText = edited?.Id.Value ?? string.Empty;
    planTitle = edited?.Title ?? string.Empty;
    description = edited?.Description;
    linksText = string.Join(LineBreak, edited?.Links ?? Array.Empty<string>());
  }

  /// <summary>
  /// The dialog's title.
  /// </summary>
  public string Title { get; }

  /// <summary>
  /// Whether the dialog starts a new plan, which can be given a file to save to.
  /// </summary>
  public bool IsNew => edited is null;

  /// <summary>
  /// Where the new plan's file goes, as the dialog shows it.
  /// </summary>
  public string SaveToText => SaveToPath ?? DialogText.PlansFolderSaveTo;

  /// <summary>
  /// A dialog that starts a new plan, which opens once it's started.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="dialogs">Asks where to save the plan's file.</param>
  public static PlanDialogViewModel ForNew(IOpenSystem openSystem, IDialogService dialogs)
  {
    return new PlanDialogViewModel(openSystem, dialogs, null, DialogText.NewPlanTitle);
  }

  /// <summary>
  /// A dialog that edits a plan, filled in with what it has now.
  /// </summary>
  public static PlanDialogViewModel ForEdit(IOpenSystem openSystem, PlanDto plan)
  {
    return new PlanDialogViewModel(openSystem, null, plan, DialogText.EditPlanTitle);
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    string? optionalDescription = OptionalText(Description);
    List<string> links = LinksText
      .Split(LineBreak)
      .Select(link => link.Trim())
      .Where(link => link.Length > 0)
      .ToList();

    if (edited is not PlanRef plan)
    {
      openSystem.StartPlan(id, PlanTitle, optionalDescription, links, SaveToPath);
      return;
    }

    openSystem.EditPlan(plan, id, PlanTitle, optionalDescription, links);
  }

  // Picks the new plan's file, named after its ID, starting where the last pick was or in the
  // system's folder. Backing out keeps what was there. Only a new plan has the choice.
  [RelayCommand(CanExecute = nameof(IsNew))]
  private async Task BrowseSaveTo()
  {
    string suggestedName = IdText.Trim() + PlanFileFormat.Extension;
    string? startFolder = Path.GetDirectoryName(SaveToPath) ?? openSystem.FolderPath;
    string? picked = await dialogs!.PickPlanFileToSave(suggestedName, startFolder);
    if (picked is null)
    {
      return;
    }

    SaveToPath = picked;
  }
}
