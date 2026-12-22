using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Api;

/// <summary>
/// What a folder already holds of code artifacts, so a person picking it can be warned.
/// </summary>
/// <param name="HasData">Whether it holds any code artifact file.</param>
/// <param name="SavedForSystem">The system they were saved for, as the folder says, or null if it doesn't say.</param>
public sealed record CodeArtifactsFolderCheckDto(bool HasData, ItemId? SavedForSystem);
