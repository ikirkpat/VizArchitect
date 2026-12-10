using VizArchitect.Core.Storage;

namespace VizArchitect.Core.Tests.Storage;

public class FolderStampTests
{
  private static readonly FolderStampEntry SystemFile = new FolderStampEntry("shop.vas", 10, DateTime.UnixEpoch);

  [Fact]
  public void PathOf_FileInsideTheFolder_IsItsPathFromTheFolderWithSlashes()
  {
    // Given
    string folderPath = Path.GetFullPath("/systems/shop");
    string planFile = Path.Combine(folderPath, "plans", "cache.vap");

    // When
    string path = FolderStamp.PathOf(folderPath, planFile);

    // Then
    Assert.Equal("plans/cache.vap", path);
  }

  [Fact]
  public void PathOf_FileElsewhere_IsItsFullPath()
  {
    // Given
    string folderPath = Path.GetFullPath("/systems/shop");
    string planFile = Path.GetFullPath("/archive/cache.vap");

    // When
    string path = FolderStamp.PathOf(folderPath, planFile);

    // Then
    Assert.Equal(FolderStamp.FullPathOf(planFile), path);
    Assert.EndsWith("archive/cache.vap", path, StringComparison.Ordinal);
  }

  [Fact]
  public void DiffersOnlyIn_OnlyThatFileChanged_IsTrue()
  {
    // Given
    FolderStamp before = FolderStamp.Of(new[] { SystemFile, PlanFileOfSize(5) });
    FolderStamp after = FolderStamp.Of(new[] { SystemFile, PlanFileOfSize(9) });

    // When
    bool differsOnlyInPlan = after.DiffersOnlyIn(before, "plans/cache.vap");

    // Then
    Assert.True(differsOnlyInPlan);
  }

  [Fact]
  public void DiffersOnlyIn_AnotherFileChangedToo_IsFalse()
  {
    // Given
    FolderStamp before = FolderStamp.Of(new[] { SystemFile, PlanFileOfSize(5) });
    FolderStampEntry systemFileWritten = SystemFile with { Size = 11 };
    FolderStamp after = FolderStamp.Of(new[] { systemFileWritten, PlanFileOfSize(9) });

    // When
    bool differsOnlyInPlan = after.DiffersOnlyIn(before, "plans/cache.vap");

    // Then
    Assert.False(differsOnlyInPlan);
  }

  [Fact]
  public void DiffersOnlyIn_NothingChanged_IsFalse()
  {
    // Given
    FolderStamp stamp = FolderStamp.Of(new[] { SystemFile, PlanFileOfSize(5) });

    // When
    bool differsOnlyInPlan = stamp.DiffersOnlyIn(stamp, "plans/cache.vap");

    // Then
    Assert.False(differsOnlyInPlan);
  }

  private static FolderStampEntry PlanFileOfSize(long size) => new FolderStampEntry("plans/cache.vap", size, DateTime.UnixEpoch);
}
