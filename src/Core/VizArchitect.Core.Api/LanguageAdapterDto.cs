using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// A language adapter a build unit can use to read its code.
/// </summary>
/// <param name="Id">The adapter's ID, saved on the build unit.</param>
/// <param name="Name">The name the user sees, such as "C#".</param>
public readonly record struct LanguageAdapterDto(ItemId Id, string Name);
