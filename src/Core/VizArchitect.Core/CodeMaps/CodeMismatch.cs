using VizArchitect.Core.Systems;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// A line whose far end isn't in the other build unit's code as it was last generated.
/// </summary>
/// <param name="BuildUnit">The other build unit.</param>
/// <param name="BuildUnitName">Its name, or its ID when it's gone.</param>
/// <param name="LastGeneratedAt">When its code was last generated, or null if it never was.</param>
/// <param name="CanRefresh">Whether it's still there to refresh.</param>
public sealed record CodeMismatch(BuildUnitKey BuildUnit, string BuildUnitName, DateTimeOffset? LastGeneratedAt, bool CanRefresh);
