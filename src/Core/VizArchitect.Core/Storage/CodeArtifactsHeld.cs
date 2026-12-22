using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// What a folder holds of code artifacts, so a person picking it can be warned before it's used.
/// </summary>
/// <param name="HasData">Whether it holds any code artifact file.</param>
/// <param name="SavedForSystem">
/// The system its <c>code-artifacts.json</c> says the code artifacts were saved for, or null if it
/// has none.
/// </param>
public sealed record CodeArtifactsHeld(bool HasData, ItemId? SavedForSystem);
