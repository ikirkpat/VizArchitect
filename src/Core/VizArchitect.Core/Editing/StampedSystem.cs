using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Editing;

/// <summary>
/// A system read from its folder, with the places it was read from and their stamp as of that read.
/// </summary>
/// <param name="System">The system.</param>
/// <param name="Stamp">The places' stamp just after the read.</param>
/// <param name="Places">Where it was read from: its system folder, and where its code artifacts are.</param>
public sealed record StampedSystem(SoftwareSystem System, FolderStamp Stamp, SystemPlaces Places);
