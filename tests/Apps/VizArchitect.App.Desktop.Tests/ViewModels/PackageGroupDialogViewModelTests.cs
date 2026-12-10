using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class PackageGroupDialogViewModelTests
{
  private static readonly ItemId LoggingId = ItemId.Parse("logging");
  private static readonly CodeScopeRef Home = CodeScopeRef.ForComponent(ItemId.Parse("orders"));

  [Fact]
  public async Task ForAdd_Accept_CallsAddPackageGroupWithTheNamesAndHome()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithLoggingPackages();
    PackageGroupDialogViewModel dialog = PackageGroupDialogViewModel.ForAdd(openSystem, new[] { "Serilog", "NLog" }, Home);
    dialog.IdText = "logging";
    dialog.Name = "Logging";

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.True(isClosing);
    Assert.Equal(DialogText.AddPackageGroupTitle, dialog.Title);
    PackageGroupDto group = Assert.Single(openSystem.Current.PackageGroups);
    Assert.Equal(new PackageGroupDto(LoggingId, "Logging", null, group.PackageNames), group);
    Assert.Equal(new[] { "Serilog", "NLog" }, group.PackageNames);
    Assert.Equal(Home, openSystem.LastGroupHome);
  }

  [Fact]
  public async Task Accept_WhenARuleBreaks_KeepsTheDialogOpenWithTheMessage()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithLoggingPackages();
    string reason = "Another package group already has the ID \"logging\".";
    openSystem.FailNextWith(reason);
    PackageGroupDialogViewModel dialog = PackageGroupDialogViewModel.ForAdd(openSystem, new[] { "Serilog" }, Home);
    dialog.IdText = "logging";
    dialog.Name = "Logging";

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.False(isClosing);
    Assert.Equal(reason, dialog.ErrorMessage);
    Assert.Empty(openSystem.Current.PackageGroups);
  }

  [Fact]
  public async Task ForEdit_Accept_CallsEditPackageGroup()
  {
    // Given
    FakeOpenSystem openSystem = SystemWithLoggingPackages();
    openSystem.StartWithPackageGroups(new PackageGroupDto(LoggingId, "Logging", null, new[] { "Serilog" }));
    PackageGroupDialogViewModel dialog = PackageGroupDialogViewModel.ForEdit(openSystem, openSystem.Current.PackageGroups[0]);
    dialog.IdText = "log-writers";
    dialog.Description = "Where logs go";

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.True(isClosing);
    Assert.Equal(DialogText.EditPackageGroupTitle, dialog.Title);
    Assert.Contains(nameof(IOpenSystem.EditPackageGroup), openSystem.Calls);
    PackageGroupDto group = Assert.Single(openSystem.Current.PackageGroups);
    Assert.Equal(ItemId.Parse("log-writers"), group.Id);
    Assert.Equal("Logging", group.Name);
    Assert.Equal("Where logs go", group.Description);
    Assert.Equal(new[] { "Serilog" }, group.PackageNames);
  }

  private static FakeOpenSystem SystemWithLoggingPackages()
  {
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.StartWithExternalPackages(
      new ExternalPackageDto("serilog@3.1.0", "Serilog", "3.1.0", false),
      new ExternalPackageDto("nlog@5.2.0", "NLog", "5.2.0", false));
    return openSystem;
  }
}
