using VizArchitect.Core.Storage;

namespace VizArchitect.Core.IntegrationTests.Storage;

public class FileSystemDiskProbeTests
{
  [Fact]
  public void IsFile_FileInATempFolder_IsTrue()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string filePath = temp.PathOf("Order.cs");
    File.WriteAllText(filePath, "class Order {}");
    FileSystemDiskProbe disk = new FileSystemDiskProbe();

    // When
    bool isFile = disk.IsFile(filePath);

    // Then
    Assert.True(isFile);
  }

  [Fact]
  public void IsFolder_FolderInATempFolder_IsTrue()
  {
    // Given
    using TempFolder temp = new TempFolder();
    string folderPath = temp.PathOf("src");
    Directory.CreateDirectory(folderPath);
    FileSystemDiskProbe disk = new FileSystemDiskProbe();

    // When
    bool isFolder = disk.IsFolder(folderPath);

    // Then
    Assert.True(isFolder);
  }

  [Fact]
  public void IsFile_MissingPath_IsFalse()
  {
    // Given
    using TempFolder temp = new TempFolder();
    FileSystemDiskProbe disk = new FileSystemDiskProbe();

    // When
    bool isFile = disk.IsFile(temp.PathOf("Missing.cs"));

    // Then
    Assert.False(isFile);
  }
}
