using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Asks for a package group's ID, name and description: a new group's, to put the chosen external
/// packages in, or a group's new ones.
/// </summary>
public class PackageGroupDialogViewModel : ItemDetailsDialogViewModel
{
  private readonly IOpenSystem openSystem;
  private readonly IReadOnlyList<string> packageNames;
  private readonly CodeScopeRef? home;
  private readonly ItemId? currentId;

  private PackageGroupDialogViewModel(
    IOpenSystem openSystem,
    IReadOnlyList<string> packageNames,
    CodeScopeRef? home,
    string title)
    : base(title, string.Empty, string.Empty, null)
  {
    this.openSystem = openSystem;
    this.packageNames = packageNames;
    this.home = home;
  }

  private PackageGroupDialogViewModel(IOpenSystem openSystem, PackageGroupDto group)
    : base(DialogText.EditPackageGroupTitle, group.Id.Value, group.Name, group.Description)
  {
    this.openSystem = openSystem;
    packageNames = group.PackageNames;
    currentId = group.Id;
  }

  /// <summary>
  /// A dialog that groups the packages with these names.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="packageNames">The names of the packages to group.</param>
  /// <param name="home">The map level the group is made on.</param>
  public static PackageGroupDialogViewModel ForAdd(IOpenSystem openSystem, IReadOnlyList<string> packageNames, CodeScopeRef? home)
  {
    return new PackageGroupDialogViewModel(openSystem, packageNames, home, DialogText.AddPackageGroupTitle);
  }

  /// <summary>
  /// A dialog that changes a package group's ID, name and description, filled in with them.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="group">The group to change.</param>
  public static PackageGroupDialogViewModel ForEdit(IOpenSystem openSystem, PackageGroupDto group)
  {
    return new PackageGroupDialogViewModel(openSystem, group);
  }

  /// <inheritdoc />
  protected override void Accept()
  {
    ItemId id = ItemId.Parse(IdText);
    if (currentId is ItemId editedId)
    {
      openSystem.EditPackageGroup(editedId, id, Name, OptionalText(Description));
      return;
    }

    openSystem.AddPackageGroup(id, Name, OptionalText(Description), packageNames, home);
  }
}
