using VizArchitect.Core.Storage;

namespace VizArchitect.Core.IntegrationTests.Storage;

public class FolderCheckTests
{
  [Fact]
  public void CheckFolder_WithOnlyTheLockFile_IsUsable()
  {
    // Given
    using TempFolder temp = new TempFolder();
    File.WriteAllText(temp.PathOf(JsonSystemFolderStore.EditLockFileName), "{}");
    JsonSystemFolderStore store = new JsonSystemFolderStore();

    // When
    FolderCheck check = store.CheckFolder(temp.Path);

    // Then
    Assert.True(check.IsUsable);
  }
}
