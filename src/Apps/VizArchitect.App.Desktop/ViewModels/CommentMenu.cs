using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A level's Comment menu items, shown only while a plan is open: on the selected boxes and lines,
/// or, on empty space, inside the level shown. Comment asks for the text, then starts the thread.
/// It doesn't check the edit lock, since notes don't take it, so it works while read only.
/// </summary>
public sealed class CommentMenu
{
  private readonly IOpenSystem openSystem;
  private readonly IDialogService dialogs;

  /// <summary>
  /// Creates a level's Comment items.
  /// </summary>
  /// <param name="openSystem">The system shown.</param>
  /// <param name="dialogs">Asks for the comment's text, and shows a write that fails.</param>
  /// <param name="selectionPlace">Where a comment on the selection goes; null when nothing selected can be commented on.</param>
  /// <param name="insidePlace">Where a comment on empty space goes: inside the level shown.</param>
  public CommentMenu(IOpenSystem openSystem, IDialogService dialogs, Func<ThreadPlaceDto?> selectionPlace, Func<ThreadPlaceDto> insidePlace)
  {
    this.openSystem = openSystem;
    this.dialogs = dialogs;
    CommentOnSelectionCommand = new AsyncRelayCommand(() => Start(selectionPlace()));
    CommentInsideCommand = new AsyncRelayCommand(() => Start(insidePlace()));
  }

  /// <summary>Starts a thread on the selected boxes and lines.</summary>
  public IAsyncRelayCommand CommentOnSelectionCommand { get; }

  /// <summary>Starts a thread inside the level shown.</summary>
  public IAsyncRelayCommand CommentInsideCommand { get; }

  /// <summary>
  /// A box, line or selection menu's entries, with Comment last while a plan is open.
  /// </summary>
  public IReadOnlyList<MapMenuItemViewModel> WithSelectionItem(IReadOnlyList<MapMenuItemViewModel> items)
  {
    return With(items, CommentOnSelectionCommand);
  }

  /// <summary>
  /// The empty-space menu's entries, with Comment last while a plan is open.
  /// </summary>
  public IReadOnlyList<MapMenuItemViewModel> WithInsideItem(IReadOnlyList<MapMenuItemViewModel> items)
  {
    return With(items, CommentInsideCommand);
  }

  private IReadOnlyList<MapMenuItemViewModel> With(IReadOnlyList<MapMenuItemViewModel> items, IAsyncRelayCommand command)
  {
    if (openSystem.OpenPlanId is null)
    {
      return items;
    }

    MapMenuItemViewModel comment = new MapMenuItemViewModel(MapText.Comment, command);
    return items.Append(comment).ToList();
  }

  // Asks for the text, then writes the thread; a refused or failed write is shown.
  private async Task Start(ThreadPlaceDto? place)
  {
    if (place is null)
    {
      return;
    }

    string? text = await dialogs.AskComment();
    if (text is null)
    {
      return;
    }

    try
    {
      await openSystem.StartThread(place, text);
    }
    catch (Exception exception) when (exception is DomainRuleException or IOException or UnauthorizedAccessException)
    {
      await dialogs.ShowError(exception.Message);
    }
  }
}
