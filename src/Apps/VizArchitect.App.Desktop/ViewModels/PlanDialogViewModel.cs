using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a plan's ID, title, description and links (one per line), to start a plan or edit the
/// open one.
/// </summary>
public partial class PlanDialogViewModel : RuleCheckedDialogViewModel
{
  private const char LineBreak = '\n';

  private readonly IOpenSystem openSystem;
  private readonly ItemId? editedId;

  [ObservableProperty]
  private string idText;

  [ObservableProperty]
  private string planTitle;

  [ObservableProperty]
  private string? description;

  [ObservableProperty]
  private string linksText;

  private PlanDialogViewModel(IOpenSystem openSystem, PlanDto? edited, string title)
  {
    this.openSystem = openSystem;
    editedId = edited?.Id;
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
  /// A dialog that starts a new plan, which opens once it's started.
  /// </summary>
  public static PlanDialogViewModel ForNew(IOpenSystem openSystem) => new PlanDialogViewModel(openSystem, null, DialogText.NewPlanTitle);

  /// <summary>
  /// A dialog that edits a plan, filled in with what it has now.
  /// </summary>
  public static PlanDialogViewModel ForEdit(IOpenSystem openSystem, PlanDto plan)
  {
    return new PlanDialogViewModel(openSystem, plan, DialogText.EditPlanTitle);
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

    if (editedId is null)
    {
      openSystem.StartPlan(id, PlanTitle, optionalDescription, links);
      return;
    }

    openSystem.EditPlan(editedId, id, PlanTitle, optionalDescription, links);
  }
}
