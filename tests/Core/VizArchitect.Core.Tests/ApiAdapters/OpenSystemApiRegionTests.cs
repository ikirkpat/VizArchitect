using VizArchitect.CodePort;
using VizArchitect.Core.Api;
using VizArchitect.Core.ApiAdapters;
using VizArchitect.Core.Editing;
using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;
using VizArchitect.Core.Tests.Fakes;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Tests.ApiAdapters;

public class OpenSystemApiRegionTests
{
  private const string FolderPath = "/systems/shop";
  private static readonly ItemId DomainId = ItemId.Parse("domain");
  private static readonly CodeScopeRef SystemLevel = CodeScopeRef.ForSystem();

  [Fact]
  public void AddRegion_WithNoColor_PicksOneUnusedOnThatLevel()
  {
    // Given
    OpenSystemApi api = NewApi(new FakeEditLockStore());
    foreach (RegionColor pastel in api.RegionPastels.Skip(1))
    {
      ItemId id = ItemId.Parse("region-" + pastel.Value[1..].ToLowerInvariant());
      AddCircle(api, id, id.Value, pastel, SystemLevel);
    }

    AddCircle(api, ItemId.Parse("elsewhere"), "Elsewhere", api.RegionPastels[0], CodeScopeRef.ForWorld());

    // When
    RegionColor suggested = api.RegionColorFor(SystemLevel);
    AddCircle(api, DomainId, "Domain", null, SystemLevel);

    // Then
    Assert.Equal(api.RegionPastels[0], suggested);
    Assert.Equal(api.RegionPastels[0], api.Current.Regions.Single(region => region.Id == DomainId).Color);
  }

  [Fact]
  public void AddRegion_WithAnArrangement_PutsItThereOnThatLevel()
  {
    // Given
    OpenSystemApi api = NewApi(new FakeEditLockStore());
    RegionArrangementDto arrangement = new RegionArrangementDto(X: 120, Y: -40);

    // When
    api.AddRegion(DomainId, "Domain", null, RegionShape.Circle, false, null, null, null, SystemLevel, arrangement);

    // Then
    RegionPlacementOnLevelDto level = Assert.Single(Assert.Single(api.Current.Regions).Levels);
    Assert.Equal(new RegionPlacementOnLevelDto(SystemLevel, arrangement, null), level);
  }

  [Fact]
  public void AddRegion_RaisesChangedWithAnAddedSummary()
  {
    // Given
    OpenSystemApi api = NewApi(new FakeEditLockStore());
    List<ChangeSummaryDto?> summaries = new List<ChangeSummaryDto?>();
    api.Changed += (sender, args) => summaries.Add(args.Summary);

    // When
    AddCircle(api, DomainId, "Domain", null, SystemLevel);

    // Then
    ChangeSummaryDto summary = Assert.Single(summaries)!;
    Assert.Equal(ChangeAction.Added, summary.Action);
    Assert.Equal(ItemKind.Region, summary.ItemKind);
    Assert.Equal(new[] { "Domain" }, summary.ItemNames);
  }

  [Fact]
  public void AddRegion_WithoutTheEditLock_ThrowsAndChangesNothing()
  {
    // Given
    FakeEditLockStore lockStore = new FakeEditLockStore();
    DateTimeOffset now = FakeClock.AtTen().Now;
    lockStore.Put(FolderPath, new EditLockRecord(EditLockRecord.SessionHolder, "session-1", "build-box", now, now));
    OpenSystemApi api = NewApi(lockStore);

    // When / Then
    Assert.Throws<EditLockedException>(() => AddCircle(api, DomainId, "Domain", null, SystemLevel));
    Assert.Empty(api.Current.Regions);
    Assert.False(api.HasUnsavedChanges);
  }

  [Fact]
  public async Task AddRegion_ThenSave_WritesItsFile()
  {
    // Given
    FakeSystemFolderStore store = new FakeSystemFolderStore();
    OpenSystemApi api = NewApi(new FakeEditLockStore(), store);
    AddCircle(api, DomainId, "Domain", null, SystemLevel);

    // When
    await api.Save(null);

    // Then
    Assert.Contains(ItemRef.ForRegion(DomainId), store.SaveCalls.Single().FilesToWrite);
  }

  private static void AddCircle(OpenSystemApi api, ItemId id, string name, RegionColor? color, CodeScopeRef level)
  {
    api.AddRegion(id, name, null, RegionShape.Circle, false, color, null, null, level, null);
  }

  private static OpenSystemApi NewApi(FakeEditLockStore lockStore, FakeSystemFolderStore? store = null)
  {
    SoftwareSystem system = new SoftwareSystem(ItemId.Parse("shop"), "Shop", null);
    OpenSystemPorts ports = CorePorts.With(store ?? new FakeSystemFolderStore(), new FakeCodeLocationSettings(), lockStore, FakeClock.AtTen());
    OpenSystem openSystem = new OpenSystem(system, FolderPath, ports, Editor.Desktop());

    return new OpenSystemApi(openSystem, Array.Empty<ICodeAdapter>(), new FakeDiskProbe());
  }
}
