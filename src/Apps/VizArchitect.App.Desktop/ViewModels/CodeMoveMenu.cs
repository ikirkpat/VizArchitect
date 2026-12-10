using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The move items of a code level's box menu: Cut picks a code item to move under the open plan,
/// and Paste moves it into a box. Dropping a code item's box onto another box moves it the same
/// way. The cut itself is the map's, shared by every level.
/// </summary>
public sealed class CodeMoveMenu
{
  private readonly IOpenSystem openSystem;
  private readonly IDialogService dialogs;
  private readonly MapActivity activity;
  private readonly Func<CodeCut?> currentCut;
  private readonly Action<CodeBoxRef, string> startCut;
  private readonly Action clearCut;

  /// <summary>
  /// Creates the menu part.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="dialogs">Shows refusals and asks about package references left unused.</param>
  /// <param name="activity">Checks a paste in the background, with the map busy meanwhile.</param>
  /// <param name="currentCut">The map's cut item, if any.</param>
  /// <param name="startCut">Makes a code item the map's cut item: its box and its name.</param>
  /// <param name="clearCut">Ends the map's cut, once the item is pasted.</param>
  public CodeMoveMenu(IOpenSystem openSystem, IDialogService dialogs, MapActivity activity, Func<CodeCut?> currentCut, Action<CodeBoxRef, string> startCut, Action clearCut)
  {
    this.openSystem = openSystem;
    this.dialogs = dialogs;
    this.activity = activity;
    this.currentCut = currentCut;
    this.startCut = startCut;
    this.clearCut = clearCut;
  }

  /// <summary>
  /// Whether a code item is cut, so Paste has something to move.
  /// </summary>
  public bool HasCut => currentCut() is not null;

  /// <summary>
  /// Cut for a code item's box, grayed out with no plan open; and Paste for any code box, grayed
  /// out unless something is cut and Core said it may go into that box. Nothing for other boxes.
  /// </summary>
  public IReadOnlyList<MapMenuItemViewModel> ItemsFor(MapBoxViewModel? box)
  {
    List<MapMenuItemViewModel> items = new List<MapMenuItemViewModel>();
    if (box?.Node is not CodeBoxRef target)
    {
      return items;
    }

    if (CanMove(box))
    {
      RelayCommand cut = new RelayCommand(() => Cut(box), () => openSystem.OpenPlanId is not null);
      items.Add(new MapMenuItemViewModel(MapText.Cut, cut));
    }

    AsyncRelayCommand paste = new AsyncRelayCommand(() => Paste(target), () => IsAllowedTarget(target));
    items.Add(new MapMenuItemViewModel(MapText.Paste, paste));
    return items;
  }

  /// <summary>
  /// Makes the box's code item the map's cut item. Does nothing for a box that isn't a code item's.
  /// </summary>
  public void Cut(MapBoxViewModel box)
  {
    if (!CanMove(box))
    {
      return;
    }

    startCut(box.Node!.Value, box.Name);
  }

  /// <summary>
  /// Moves the cut item into the target: shows why when Core refuses, asks about each package
  /// reference the move leaves unused, then moves it and ends the cut. The links are checked in
  /// the background; the move itself is made on the UI thread. Does nothing when nothing is cut.
  /// </summary>
  public async Task Paste(CodeBoxRef target)
  {
    if (currentCut() is not CodeCut cut)
    {
      return;
    }

    if (KnownRefusalOf(cut, target) is string knownReason)
    {
      await dialogs.ShowError(knownReason);
      return;
    }

    if (await Move(cut.Node, target))
    {
      clearCut();
    }
  }

  /// <summary>
  /// Moves a code item into the target, as Paste and a drop onto a box do: checks the move in the
  /// background, shows why when Core refuses, asks about each package reference the move leaves
  /// unused, then moves it on the UI thread. Gives whether it moved.
  /// </summary>
  public async Task<bool> Move(CodeBoxRef node, CodeBoxRef target)
  {
    try
    {
      CodeMoveCheckDto check = await activity.RunInBackground(() => openSystem.CodeMoveCheckFor(node, target));
      if (check.RefusedReason is not null)
      {
        await dialogs.ShowError(check.RefusedReason);
        return false;
      }

      bool removesUnusedLinks = await AskAboutUnusedLinks(check);
      openSystem.MoveCodeNode(node, target, removesUnusedLinks);
      return true;
    }
    catch (DomainRuleException exception)
    {
      await dialogs.ShowError(exception.Message);
      return false;
    }
  }

  /// <summary>
  /// Where Ctrl+V pastes: into the selected box, or into the level's scope when nothing is selected.
  /// </summary>
  public static CodeBoxRef? TargetOf(MapBoxViewModel? selected, CodeScopeRef scope)
  {
    return selected is null ? scope.Box : selected.Node;
  }

  /// <summary>
  /// Whether the box is a code item's, which can be moved: not a build unit's or package's.
  /// </summary>
  public static bool CanMove(MapBoxViewModel box) => box.Node?.Key is not null;

  private bool IsAllowedTarget(CodeBoxRef target)
  {
    CodeCut? cut = currentCut();
    if (openSystem.OpenPlanId is null || cut?.Targets is null)
    {
      return false;
    }

    return cut.Targets.RefusedReasons.TryGetValue(target, out string? reason) && reason is null;
  }

  // Why Core already said the item can't go there; null while that's still being checked, or for
  // a box it wasn't asked about, which the paste's own check answers.
  private static string? KnownRefusalOf(CodeCut cut, CodeBoxRef target)
  {
    if (cut.Targets is null || !cut.Targets.RefusedReasons.TryGetValue(target, out string? reason))
    {
      return null;
    }

    return reason;
  }

  // One question per link, since each names its two build units. The move removes every unused
  // link or none, so any Yes removes them.
  private async Task<bool> AskAboutUnusedLinks(CodeMoveCheckDto check)
  {
    bool removesUnusedLinks = false;
    foreach (CodeMoveLinkDto link in check.LinksLeftUnused)
    {
      string question = string.Format(CultureInfo.CurrentCulture, DialogText.RemoveUnusedReferenceQuestionFormat, link.SourceName, link.TargetName);
      bool isConfirmed = await dialogs.Confirm(DialogText.RemoveUnusedReferenceTitle, question, DialogText.RemoveUnusedReferenceConfirm);
      removesUnusedLinks = removesUnusedLinks || isConfirmed;
    }

    return removesUnusedLinks;
  }
}
