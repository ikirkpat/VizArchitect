using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// Where a palette draft goes once applied.
/// </summary>
/// <param name="ComponentId">For a build unit, the component that holds it; otherwise null.</param>
/// <param name="Owner">For a code item, its build unit or package; otherwise null.</param>
/// <param name="Parent">For a code item, the item it goes in, or null for the top.</param>
public sealed record PlanDraftPlace(ItemId? ComponentId, CodeOwnerRef? Owner, CodeKey? Parent)
{
  /// <summary>Somewhere that needs no place: the world or system level.</summary>
  public static PlanDraftPlace None { get; } = new PlanDraftPlace(null, null, null);

  /// <summary>On a component's level.</summary>
  public static PlanDraftPlace InComponent(ItemId componentId) => new PlanDraftPlace(componentId, null, null);

  /// <summary>In a build unit's or package's code, inside <paramref name="parent"/> or at the top.</summary>
  public static PlanDraftPlace InCode(CodeOwnerRef owner, CodeKey? parent) => new PlanDraftPlace(null, owner, parent);
}
