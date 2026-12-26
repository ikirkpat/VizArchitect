using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The palette: the kinds of item the level shown can hold, to drag onto the map. It shows only
/// while a plan is open, since only a plan adds items this way, and not while another app holds
/// the edit lock.
/// </summary>
public partial class PaletteViewModel : ObservableObject
{
  private readonly IOpenSystem openSystem;
  private readonly Func<CodeGrouping> grouping;

  [ObservableProperty]
  private bool isShown;

  /// <summary>
  /// Creates the palette for an open system.
  /// </summary>
  /// <param name="openSystem">The system planned.</param>
  /// <param name="grouping">How the window groups build units' code, so only that grouping is offered.</param>
  public PaletteViewModel(IOpenSystem openSystem, Func<CodeGrouping> grouping)
  {
    this.openSystem = openSystem;
    this.grouping = grouping;
  }

  /// <summary>
  /// The entries for the level shown, in the order they're offered.
  /// </summary>
  public ObservableCollection<PaletteItemViewModel> Items { get; } = new ObservableCollection<PaletteItemViewModel>();

  /// <summary>
  /// Re-reads the entries for <paramref name="level"/>: none, and hidden, with no plan open or
  /// while read only.
  /// </summary>
  public void Reload(MapLevelViewModel level)
  {
    Items.Clear();
    if (openSystem.OpenPlanId is null || !openSystem.CanEdit)
    {
      IsShown = false;
      return;
    }

    foreach (PaletteItemViewModel item in ItemsFor(level))
    {
      Items.Add(item);
    }

    if (level.ScopeRef is not null)
    {
      Items.Add(new PaletteItemViewModel(PaletteItemKind.Region, MapText.PaletteRegion));
    }

    IsShown = true;
  }

  // Everything but the region, which every level that holds regions offers.
  private IEnumerable<PaletteItemViewModel> ItemsFor(MapLevelViewModel level)
  {
    switch (level)
    {
      case WorldLevelViewModel:
        return new[] { new PaletteItemViewModel(PaletteItemKind.ExternalSystem, MapText.PaletteExternalSystem) };
      case SystemLevelViewModel:
        return new[] { new PaletteItemViewModel(PaletteItemKind.Component, MapText.PaletteComponent) };
      case ComponentLevelViewModel:
        return new[]
        {
          new PaletteItemViewModel(PaletteItemKind.BuildUnit, MapText.PaletteBuildUnit),
          new PaletteItemViewModel(PaletteItemKind.ExternalPackage, MapText.PaletteExternalPackage),
        };
      case RegionLevelViewModel:
        return Array.Empty<PaletteItemViewModel>();
      case CodeLevelViewModel codeLevel when codeLevel.Scope.Box is CodeBoxRef box:
        return CodeItemsFor(box.Owner);
      case MethodFlowLevelViewModel:
        return new[]
        {
          new PaletteItemViewModel(PaletteItemKind.MemberUse, MapText.PaletteMemberUse),
          new PaletteItemViewModel(PaletteItemKind.Decision, MapText.PaletteDecision),
          new PaletteItemViewModel(PaletteItemKind.Loop, MapText.PaletteLoop),
          new PaletteItemViewModel(PaletteItemKind.TryBlock, MapText.PaletteTryBlock),
          new PaletteItemViewModel(PaletteItemKind.Exit, MapText.PaletteExit),
        };
      default:
        return Array.Empty<PaletteItemViewModel>();
    }
  }

  // The planning help's kinds, each label its own entry. Only the grouping in use is offered, and a
  // package holds only types and their members.
  private IEnumerable<PaletteItemViewModel> CodeItemsFor(CodeOwnerRef owner)
  {
    PlanningHelpDto help = openSystem.PlanningHelpFor(owner);
    CodeNodeKind unusedGrouping = grouping() == CodeGrouping.Folder ? CodeNodeKind.Namespace : CodeNodeKind.Folder;
    bool isPackage = owner.PackageKey is not null;

    return help.Kinds
      .Where(kind => kind.Kind != unusedGrouping)
      .Where(kind => !isPackage || kind.Kind == CodeNodeKind.Type || kind.Kind == CodeNodeKind.Member)
      .SelectMany(kind => kind.Labels.Select(label => new PaletteItemViewModel(PaletteItemKind.Code, label, kind.Kind)));
  }
}
