using VizArchitect.Core.Storage;
using VizArchitect.Core.Systems;

namespace VizArchitect.Core.Editing;

/// <summary>
/// A system read from its folder, with the folder's stamp as of that read.
/// </summary>
/// <param name="System">The system.</param>
/// <param name="Stamp">The folder's stamp just after the read.</param>
public sealed record StampedSystem(SoftwareSystem System, FolderStamp Stamp);
