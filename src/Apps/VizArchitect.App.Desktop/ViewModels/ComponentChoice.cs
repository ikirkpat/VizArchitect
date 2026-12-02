using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One component in a list to pick from.
/// </summary>
/// <param name="Id">The component's ID.</param>
/// <param name="Name">What's shown for it.</param>
public sealed record ComponentChoice(ItemId Id, string Name);
