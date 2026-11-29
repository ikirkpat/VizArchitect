using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// One entry in the build unit dialog's language adapter picker.
/// </summary>
/// <param name="Id">The adapter's ID, or null for "None".</param>
/// <param name="Name">The name shown in the picker.</param>
public sealed record LanguageAdapterChoice(ItemId? Id, string Name);
