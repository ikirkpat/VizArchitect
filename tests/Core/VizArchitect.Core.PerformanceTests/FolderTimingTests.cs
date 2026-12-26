using System.Diagnostics;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.PerformanceTests;

/// <summary>
/// How long Core takes to read and write a system folder the size of MiRead. The targets are for a
/// Release build, so run these with <c>-c Release -- xUnit.Explicit=only</c>.
/// </summary>
[Trait("Category", "Performance")]
public class FolderTimingTests
{
  // A quarter above loading the sample with every flow inside its build unit's code file
  // (about 1,220 ms), rounded up to 100 ms.
  private static readonly TimeSpan LoadTarget = TimeSpan.FromMilliseconds(1600);

  // A quarter above saving the business build unit with every flow inside its code file
  // (about 115 ms), rounded up to 100 ms.
  private static readonly TimeSpan SaveCodeTarget = TimeSpan.FromMilliseconds(200);

  [Fact(Explicit = true)]
  public async Task Load_TheMiReadSystemFolder_StaysUnderTheTarget()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.Open();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SystemPlaces miReadPlaces = SystemPlaces.Shared(miRead.FolderPath);
    await store.Load(miReadPlaces);

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    SoftwareSystem system = await store.Load(miReadPlaces);
    stopwatch.Stop();

    // Then
    Assert.NotEmpty(system.Components);
    Assert.True(stopwatch.Elapsed <= LoadTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {LoadTarget.TotalMilliseconds} ms.");
  }

  [Fact(Explicit = true)]
  public async Task Save_TheBiggestBuildUnitsCode_StaysUnderTheTarget()
  {
    // Given
    await using MiReadCopy miRead = await MiReadCopy.Open();
    JsonSystemFolderStore store = new JsonSystemFolderStore();
    SystemPlaces miReadPlaces = SystemPlaces.Shared(miRead.FolderPath);
    SoftwareSystem system = await store.Load(miReadPlaces);
    ItemRef[] businessCode = new[] { ItemRef.ForBuildUnitCode(MiReadCopy.CoreComponentId, MiReadCopy.BusinessBuildUnitId) };
    await store.Save(system, miReadPlaces, businessCode, Array.Empty<ItemRef>());

    // When
    Stopwatch stopwatch = Stopwatch.StartNew();
    await store.Save(system, miReadPlaces, businessCode, Array.Empty<ItemRef>());
    stopwatch.Stop();

    // Then
    Assert.True(stopwatch.Elapsed <= SaveCodeTarget, $"Took {stopwatch.ElapsedMilliseconds} ms; the target is {SaveCodeTarget.TotalMilliseconds} ms.");
  }
}
