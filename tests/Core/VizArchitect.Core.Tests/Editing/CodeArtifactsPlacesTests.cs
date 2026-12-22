using VizArchitect.Core.Editing;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.Editing;

public class CodeArtifactsPlacesTests
{
  private static readonly string Root = Path.GetFullPath("/artifacts");
  private static readonly string SystemFolder = Path.GetFullPath("/systems/shop");
  private static readonly string SystemFile = Path.Combine(SystemFolder, "shop.vas");
  private static readonly ItemId ShopId = ItemId.Parse("shop");

  [Fact]
  public async Task PlacesFor_ThisSystemsFiles_IsTheSystemFolderAlone()
  {
    // Given
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    CodeArtifactsPlaces places = new CodeArtifactsPlaces(folders, new FakeDiskProbe(), Root);

    // When
    SystemPlaces found = await places.PlacesFor(SystemFolder, SystemFile, CodeArtifactsStorage.SystemFiles, ShopId);

    // Then
    Assert.Equal(SystemPlaces.Shared(SystemFolder), found);
    Assert.Empty(folders.Entries);
  }

  [Fact]
  public async Task PlacesFor_MachineWithAnEntry_UsesIt()
  {
    // Given
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    string picked = Path.GetFullPath("/elsewhere/shop-code");
    await folders.Set(SystemFile, picked);
    CodeArtifactsPlaces places = new CodeArtifactsPlaces(folders, new FakeDiskProbe(), Root);

    // When
    SystemPlaces found = await places.PlacesFor(SystemFolder, SystemFile, CodeArtifactsStorage.Machine, ShopId);

    // Then
    Assert.Equal(SystemPlaces.Apart(SystemFolder, picked), found);
  }

  [Fact]
  public async Task PlacesFor_MachineWithNoEntry_PicksTheDefaultAndRecordsIt()
  {
    // Given
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    CodeArtifactsPlaces places = new CodeArtifactsPlaces(folders, new FakeDiskProbe(), Root);

    // When
    SystemPlaces found = await places.PlacesFor(SystemFolder, SystemFile, CodeArtifactsStorage.Machine, ShopId);

    // Then
    string expected = Path.Combine(Root, "shop");
    Assert.Equal(SystemPlaces.Apart(SystemFolder, expected), found);
    Assert.Equal(expected, folders.Entries[SystemFile]);
  }

  [Fact]
  public async Task ProposedFolderFor_TakenOnDiskOrInTheList_AddsANumber()
  {
    // Given
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    FakeDiskProbe disk = new FakeDiskProbe();
    disk.AddFolder(Path.Combine(Root, "shop"));
    await folders.Set(Path.GetFullPath("/systems/other/shop.vas"), Path.Combine(Root, "shop-2"));
    CodeArtifactsPlaces places = new CodeArtifactsPlaces(folders, disk, Root);

    // When
    string proposed = await places.ProposedFolderFor(ShopId);

    // Then
    Assert.Equal(Path.Combine(Root, "shop-3"), proposed);
  }

  [Fact]
  public async Task FollowRename_MovesTheEntry()
  {
    // Given
    FakeCodeArtifactsFolders folders = new FakeCodeArtifactsFolders();
    string folder = Path.Combine(Root, "shop");
    await folders.Set(SystemFile, folder);
    CodeArtifactsPlaces places = new CodeArtifactsPlaces(folders, new FakeDiskProbe(), Root);
    string renamedFile = Path.Combine(SystemFolder, "store.vas");

    // When
    await places.FollowRename(SystemFile, renamedFile);

    // Then
    Assert.Equal(folder, folders.Entries[renamedFile]);
    Assert.False(folders.Entries.ContainsKey(SystemFile));
  }
}
