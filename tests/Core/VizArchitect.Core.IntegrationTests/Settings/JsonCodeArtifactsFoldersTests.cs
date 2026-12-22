using VizArchitect.Core.Settings;

namespace VizArchitect.Core.IntegrationTests.Settings;

public class JsonCodeArtifactsFoldersTests
{
  private const string ListFileName = "code-artifacts-folders.json";

  [Fact]
  public async Task Get_WithNoFile_IsNull()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonCodeArtifactsFolders folders = new JsonCodeArtifactsFolders(temp.PathOf(Path.Combine("settings", ListFileName)));

    // When
    string? folder = await folders.Get(temp.PathOf("shop.vas"));

    // Then
    Assert.Null(folder);
  }

  [Fact]
  public async Task Set_ThenGet_GivesTheFolder()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string systemFile = temp.PathOf(Path.Combine("shop", "shop.vas"));
    string artifactsFolder = temp.PathOf(Path.Combine("artifacts", "shop"));
    JsonCodeArtifactsFolders folders = new JsonCodeArtifactsFolders(temp.PathOf(ListFileName));

    // When
    await folders.Set(systemFile, artifactsFolder);

    // Then
    string? folder = await new JsonCodeArtifactsFolders(temp.PathOf(ListFileName)).Get(systemFile);
    Assert.Equal(artifactsFolder, folder);
  }

  [Fact]
  public async Task Rename_MovesTheEntryToTheNewSystemFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string oldFile = temp.PathOf("shop.vas");
    string newFile = temp.PathOf("store.vas");
    string artifactsFolder = temp.PathOf("shop-artifacts");
    JsonCodeArtifactsFolders folders = new JsonCodeArtifactsFolders(temp.PathOf(ListFileName));
    await folders.Set(oldFile, artifactsFolder);

    // When
    await folders.Rename(oldFile, newFile);

    // Then
    Assert.Null(await folders.Get(oldFile));
    Assert.Equal(artifactsFolder, await folders.Get(newFile));
  }

  [Fact]
  public async Task Remove_DropsTheEntry()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string systemFile = temp.PathOf("shop.vas");
    JsonCodeArtifactsFolders folders = new JsonCodeArtifactsFolders(temp.PathOf(ListFileName));
    await folders.Set(systemFile, temp.PathOf("shop-artifacts"));

    // When
    await folders.Remove(systemFile);

    // Then
    Assert.Null(await folders.Get(systemFile));
  }

  [Fact]
  public async Task All_ListsEveryEntry()
  {
    // Given
    using TempFolder temp = new TempFolder();
    JsonCodeArtifactsFolders folders = new JsonCodeArtifactsFolders(temp.PathOf(ListFileName));
    await folders.Set(temp.PathOf("shop.vas"), temp.PathOf("shop-artifacts"));
    await folders.Set(temp.PathOf("bank.vas"), temp.PathOf("bank-artifacts"));

    // When
    IReadOnlyDictionary<string, string> all = await folders.All();

    // Then
    Assert.Equal(2, all.Count);
    Assert.Equal(temp.PathOf("shop-artifacts"), all[temp.PathOf("shop.vas")]);
    Assert.Equal(temp.PathOf("bank-artifacts"), all[temp.PathOf("bank.vas")]);
  }

  [Fact]
  public async Task Get_UnreadableFile_ThrowsIOExceptionNamingTheFile()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string listFile = temp.PathOf(ListFileName);
    File.WriteAllText(listFile, "{ not json");
    JsonCodeArtifactsFolders folders = new JsonCodeArtifactsFolders(listFile);

    // When
    IOException thrown = await Assert.ThrowsAsync<IOException>(() => folders.Get(temp.PathOf("shop.vas")));

    // Then
    Assert.Contains(listFile, thrown.Message);
  }
}
