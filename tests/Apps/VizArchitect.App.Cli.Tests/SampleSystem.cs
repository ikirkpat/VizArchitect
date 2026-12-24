using VizArchitect.App.Fakes;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Cli.Tests;

/// <summary>
/// A saved system the CLI's tests read and change: the "shop" system, with a "core" component
/// holding the "api" and "data" build units, a "billing" component with none, and the "payments"
/// external system.
/// </summary>
public static class SampleSystem
{
  /// <summary>The "core" component's ID.</summary>
  public static readonly ItemId CoreId = ItemId.Parse("core");

  /// <summary>The "billing" component's ID.</summary>
  public static readonly ItemId BillingId = ItemId.Parse("billing");

  /// <summary>The "api" build unit's ID, in "core".</summary>
  public static readonly ItemId ApiId = ItemId.Parse("api");

  /// <summary>The "data" build unit's ID, in "core".</summary>
  public static readonly ItemId DataId = ItemId.Parse("data");

  /// <summary>The "payments" external system's ID.</summary>
  public static readonly ItemId PaymentsId = ItemId.Parse("payments");

  /// <summary>Why "data"'s code couldn't be read.</summary>
  public const string DataCodeProblem = "The code path doesn't exist.";

  /// <summary>When "api"'s code was last read.</summary>
  public static readonly DateTimeOffset ApiGeneratedAt = new DateTimeOffset(2026, 11, 1, 9, 30, 0, TimeSpan.Zero);

  /// <summary>
  /// Puts the sample system in the run's working folder and returns it.
  /// </summary>
  public static FakeOpenSystem PutIn(FakeSystemSessions sessions)
  {
    FakeOpenSystem openSystem = New();
    sessions.PutSystem(CliRun.DefaultSystemFile, openSystem);
    return openSystem;
  }

  /// <summary>
  /// The plan <see cref="PutInWithAPlan"/> gives the sample system.
  /// </summary>
  public static readonly ItemId PlanId = ItemId.Parse("add-payments");

  /// <summary>
  /// Puts the sample system in the run's working folder with the plan <see cref="PlanId"/>, for
  /// commands run with <c>--plan add-payments</c>.
  /// </summary>
  public static FakeOpenSystem PutInWithAPlan(FakeSystemSessions sessions)
  {
    FakeOpenSystem openSystem = PutIn(sessions);
    openSystem.StartWithPlans(new PlanDto(PlanId, "Add payments", null, Array.Empty<string>(), DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, FakePlans.InPlansFolder(PlanId), null));
    return openSystem;
  }

  /// <summary>
  /// The sample system, saved in the run's working folder, with no unsaved work.
  /// </summary>
  public static FakeOpenSystem New()
  {
    BuildUnitDto api = new BuildUnitDto(ApiId, "API", null, CodePath.Parse("src/Api"), CoreId, ItemId.Parse("csharp"), true, ApiGeneratedAt, null, false);
    BuildUnitDto data = new BuildUnitDto(DataId, "Data", "Storage", CodePath.Parse("src/Data"), CoreId, null, false, null, DataCodeProblem, false);
    ComponentDto core = new ComponentDto(CoreId, "Core", "The shop's core", new[] { api, data });
    ComponentDto billing = new ComponentDto(BillingId, "Billing", null, Array.Empty<BuildUnitDto>());
    ExternalSystemDto payments = new ExternalSystemDto(PaymentsId, "Payments", "Takes card payments");

    SystemDto system = new SystemDto(
      ItemId.Parse("shop"),
      "Shop",
      null,
      null,
      null,
      new[] { core, billing },
      Array.Empty<IntegrationDto>(),
      new[] { payments },
      Array.Empty<ExternalPackageDto>(), Array.Empty<PackageGroupDto>(),
      Array.Empty<RegionDto>(),
      CodeGrouping.Namespace);

    return new FakeOpenSystem(system, CliRun.DefaultWorkingFolder, false);
  }

  /// <summary>
  /// The saved link from "api" to "data": package manager → package.
  /// </summary>
  public static IntegrationRef ApiToData()
  {
    LinkEndRef api = LinkEndRef.ForBuildUnit(CoreId, ApiId);
    LinkEndRef data = LinkEndRef.ForBuildUnit(CoreId, DataId);
    return new IntegrationRef(api, ItemId.Parse("package-manager"), data, ItemId.Parse("package"), ItemId.Parse("package-reference"));
  }
}
