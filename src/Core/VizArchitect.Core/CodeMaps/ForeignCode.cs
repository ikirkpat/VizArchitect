using VizArchitect.Core.Systems;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.CodeMaps;

/// <summary>
/// The build units and packages outside a code level that its links reach, in the order first
/// reached, with the nodes touched in each.
/// </summary>
internal sealed class ForeignCode
{
  private readonly List<CodeOwner> owners = new List<CodeOwner>();
  private readonly Dictionary<CodeOwner, List<CodeKey>> touched = new Dictionary<CodeOwner, List<CodeKey>>();

  /// <summary>The owners reached, in the order first reached.</summary>
  public IReadOnlyList<CodeOwner> Owners => owners;

  /// <summary>Notes that a link reaches this owner, at this node if there is one.</summary>
  public void Touch(CodeOwner owner, CodeKey? key)
  {
    if (!touched.TryGetValue(owner, out List<CodeKey>? keys))
    {
      keys = new List<CodeKey>();
      touched[owner] = keys;
      owners.Add(owner);
    }

    if (key is not null && !keys.Contains(key))
    {
      keys.Add(key);
    }
  }

  /// <summary>The nodes touched in an owner.</summary>
  public IReadOnlyList<CodeKey> TouchedIn(CodeOwner owner) => touched[owner];
}
