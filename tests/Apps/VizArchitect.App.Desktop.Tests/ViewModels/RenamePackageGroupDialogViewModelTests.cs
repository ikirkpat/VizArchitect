using VizArchitect.App.Desktop.Text;
using VizArchitect.App.Desktop.ViewModels;
using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.Tests.ViewModels;

public class RenamePackageGroupDialogViewModelTests
{
  [Fact]
  public async Task Accept_KeepsTheDescription()
  {
    // Given
    FakeOpenSystem openSystem = FakeOpenSystem.NewSystem();
    openSystem.StartWithExternalPackages(new ExternalPackageDto("serilog@3.1.0", "Serilog", "3.1.0", false));
    openSystem.StartWithPackageGroups(new PackageGroupDto(ItemId.Parse("logging"), "Logging", "Where logs go", new[] { "Serilog" }));
    RenamePackageGroupDialogViewModel dialog = new RenamePackageGroupDialogViewModel(openSystem, openSystem.Current.PackageGroups[0]);
    dialog.Name = "Log writers";

    // When
    bool isClosing = await dialog.Confirm();

    // Then
    Assert.True(isClosing);
    Assert.Equal(DialogText.RenamePackageGroupTitle, dialog.Title);
    PackageGroupDto group = Assert.Single(openSystem.Current.PackageGroups);
    Assert.Equal(ItemId.Parse("logging"), group.Id);
    Assert.Equal("Log writers", group.Name);
    Assert.Equal("Where logs go", group.Description);
  }
}
