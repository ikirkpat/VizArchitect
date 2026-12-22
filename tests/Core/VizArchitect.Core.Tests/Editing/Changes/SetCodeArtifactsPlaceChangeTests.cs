using VizArchitect.Core.Editing.Changes;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing.Changes;

public class SetCodeArtifactsPlaceChangeTests
{
  private static readonly string PickedFolder = Path.GetFullPath("/elsewhere/shop-code");

  [Fact]
  public void ApplyTo_AnotherStorage_SetsItAndWritesTheSystemFile()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    SetCodeArtifactsPlaceChange change = new SetCodeArtifactsPlaceChange(CodeArtifactsStorage.SystemFiles, null);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(CodeArtifactsStorage.SystemFiles, system.CodeArtifactsStorage);
    Assert.Equal(new[] { ItemRef.TheSystem }, change.FilesToWrite);
    Assert.Empty(change.FilesToDelete);
    Assert.Equal(ChangeAction.Edited, change.Summary!.Action);
  }

  [Fact]
  public void ApplyTo_TheSameStorage_WritesNothing()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    SetCodeArtifactsPlaceChange change = new SetCodeArtifactsPlaceChange(CodeArtifactsStorage.Machine, PickedFolder);

    // When
    change.ApplyTo(system);

    // Then
    Assert.Equal(CodeArtifactsStorage.Machine, system.CodeArtifactsStorage);
    Assert.Empty(change.FilesToWrite);
    Assert.Equal(PickedFolder, change.MachineFolder);
  }

  [Theory]
  [InlineData(null)]
  [InlineData("")]
  [InlineData("relative/folder")]
  public void New_MachineWithoutAFullPath_ThrowsDomainRuleException(string? folder)
  {
    // Given
    CodeArtifactsStorage storage = CodeArtifactsStorage.Machine;

    // When / Then
    Assert.Throws<DomainRuleException>(() => new SetCodeArtifactsPlaceChange(storage, folder));
  }
}
