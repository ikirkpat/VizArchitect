using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Storage;

/// <summary>
/// What a system file says about where its system's code artifacts are saved, read without reading
/// the rest of the system.
/// </summary>
/// <param name="SystemId">The system's ID, which a default code artifacts folder is named after.</param>
/// <param name="Storage">Where the system's code artifacts are saved.</param>
public sealed record CodeArtifactsChoice(ItemId SystemId, CodeArtifactsStorage Storage);
