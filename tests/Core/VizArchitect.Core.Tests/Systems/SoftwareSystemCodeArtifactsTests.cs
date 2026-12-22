using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Systems;

public class SoftwareSystemCodeArtifactsTests
{
  [Fact]
  public void New_StartsWithThisMachineOnly()
  {
    // Given
    ItemId id = ItemId.Parse("shop");

    // When
    SoftwareSystem system = new SoftwareSystem(id, "Shop", null);

    // Then
    Assert.Equal(CodeArtifactsStorage.Machine, system.CodeArtifactsStorage);
  }

  [Fact]
  public void SetCodeArtifactsStorage_ChangesTheChoice()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);

    // When
    system.SetCodeArtifactsStorage(CodeArtifactsStorage.SystemFiles);

    // Then
    Assert.Equal(CodeArtifactsStorage.SystemFiles, system.CodeArtifactsStorage);
  }

  [Fact]
  public void Restore_KeepsTheSavedChoice()
  {
    // Given
    ItemId id = ItemId.Parse("shop");
    Component[] components = Array.Empty<Component>();

    // When
    SoftwareSystem system = SoftwareSystem.Restore(
      id,
      "Shop",
      null,
      null,
      null,
      components,
      codeArtifactsStorage: CodeArtifactsStorage.Machine);

    // Then
    Assert.Equal(CodeArtifactsStorage.Machine, system.CodeArtifactsStorage);
  }

  [Fact]
  public void Restore_WithNoChoice_KeepsThisSystemsFiles()
  {
    // Given
    ItemId id = ItemId.Parse("shop");
    Component[] components = Array.Empty<Component>();

    // When
    SoftwareSystem system = SoftwareSystem.Restore(id, "Shop", null, null, null, components);

    // Then
    Assert.Equal(CodeArtifactsStorage.SystemFiles, system.CodeArtifactsStorage);
  }

  [Fact]
  public void Copy_KeepsTheChoice()
  {
    // Given
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    system.SetCodeArtifactsStorage(CodeArtifactsStorage.SystemFiles);

    // When
    SoftwareSystem copy = system.Copy();

    // Then
    Assert.Equal(CodeArtifactsStorage.SystemFiles, copy.CodeArtifactsStorage);
  }
}
