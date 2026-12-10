using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Dialogs;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The package group items of a level's menus: Group Packages, offered when every selected box is
/// a whole external package (lines in the selection don't count), and Edit, Rename and Ungroup on a
/// package group's box.
/// </summary>
public sealed class PackageGroupMenu
{
  private static readonly IReadOnlyList<MapMenuItemViewModel> NoItems = Array.Empty<MapMenuItemViewModel>();

  private readonly IOpenSystem openSystem;
  private readonly IDialogService dialogs;
  private readonly MapActivity activity;
  private readonly Func<CodeScopeRef?> home;
  private readonly Func<bool> canEdit;

  /// <summary>
  /// Creates the menu part.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="dialogs">Shows the group dialog.</param>
  /// <param name="activity">
  /// The map's activity: the group dialogs and Ungroup write in the background through it.
  /// </param>
  /// <param name="home">The level's scope, kept as a new group's home.</param>
  /// <param name="canEdit">Whether the level can make changes now.</param>
  public PackageGroupMenu(IOpenSystem openSystem, IDialogService dialogs, MapActivity activity, Func<CodeScopeRef?> home, Func<bool> canEdit)
  {
    this.openSystem = openSystem;
    this.dialogs = dialogs;
    this.activity = activity;
    this.home = home;
    this.canEdit = canEdit;
  }

  /// <summary>
  /// Group Packages for the selected packages, or nothing when a selected box isn't a whole package
  /// or the level can't make changes.
  /// </summary>
  public IReadOnlyList<MapMenuItemViewModel> GroupPackagesItems(MapSelection selection)
  {
    IReadOnlyList<MapBoxViewModel> boxes = selection.ShownBoxes();
    bool areAllPackages = boxes.Count > 0 && boxes.All(box => box.PackageName is not null);
    if (!areAllPackages || !canEdit())
    {
      return NoItems;
    }

    List<string> names = boxes.Select(box => box.PackageName!).ToList();
    AsyncRelayCommand command = new AsyncRelayCommand(() => GroupPackages(names));
    return new[] { new MapMenuItemViewModel(MapText.GroupPackages, command) };
  }

  /// <summary>
  /// Edit, Rename and Ungroup for the one selected box when it's a package group's, or nothing.
  /// </summary>
  public IReadOnlyList<MapMenuItemViewModel> GroupItems(MapSelection selection)
  {
    if (selection.SingleBox?.PackageGroupId is not ItemId groupId)
    {
      return NoItems;
    }

    AsyncRelayCommand edit = new AsyncRelayCommand(() => EditGroup(groupId), canEdit);
    AsyncRelayCommand rename = new AsyncRelayCommand(() => RenameGroup(groupId), canEdit);
    AsyncRelayCommand ungroup = new AsyncRelayCommand(() => Ungroup(groupId), canEdit);
    return new[]
    {
      new MapMenuItemViewModel(MapText.EditPackageGroup, edit),
      new MapMenuItemViewModel(MapText.RenamePackageGroup, rename),
      new MapMenuItemViewModel(MapText.Ungroup, ungroup),
    };
  }

  private async Task EditGroup(ItemId groupId)
  {
    if (GroupWithId(groupId) is PackageGroupDto group)
    {
      PackageGroupDialogViewModel dialog = PackageGroupDialogViewModel.ForEdit(openSystem, group);
      dialog.Activity = activity;
      await dialogs.ShowDialog(dialog);
    }
  }

  private async Task RenameGroup(ItemId groupId)
  {
    if (GroupWithId(groupId) is PackageGroupDto group)
    {
      RenamePackageGroupDialogViewModel dialog = new RenamePackageGroupDialogViewModel(openSystem, group);
      dialog.Activity = activity;
      await dialogs.ShowDialog(dialog);
    }
  }

  // Ungroup doesn't ask: the packages stay, and the change can be undone by grouping them again.
  private async Task Ungroup(ItemId groupId)
  {
    try
    {
      await activity.WriteInBackground(() => openSystem.RemovePackageGroup(groupId));
    }
    catch (DomainRuleException exception)
    {
      await dialogs.ShowError(exception.Message);
    }
  }

  private PackageGroupDto? GroupWithId(ItemId groupId)
  {
    return openSystem.Current.PackageGroups.FirstOrDefault(group => group.Id == groupId);
  }

  private async Task GroupPackages(IReadOnlyList<string> names)
  {
    PackageGroupDialogViewModel dialog = PackageGroupDialogViewModel.ForAdd(openSystem, names, home());
    dialog.Activity = activity;
    await dialogs.ShowDialog(dialog);
  }
}
