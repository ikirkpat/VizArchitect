using VizArchitect.Core.Planning.Entries;
using VizArchitect.Domain.Common;

namespace VizArchitect.Core.Planning;

/// <summary>
/// A proposed set of changes to the system, kept apart from its actual state. A system holds any
/// number of plans, and plans don't know about each other.
/// </summary>
public sealed class Plan
{
  /// <summary>
  /// Creates a plan. The rules are checked by <see cref="Systems.SoftwareSystem"/>, which holds it.
  /// </summary>
  /// <param name="id">Its ID, unique among the plans in the system folder's plans folder.</param>
  /// <param name="title">Its title.</param>
  /// <param name="description">An optional description.</param>
  /// <param name="links">Links to related work, such as tickets or documents.</param>
  /// <param name="createdAt">When it was started.</param>
  /// <param name="updatedAt">When it was last changed.</param>
  /// <param name="entries">The items it touches, one entry each; none when null.</param>
  /// <param name="place">Where its file is; <c>&lt;id&gt;.vap</c> in the plans folder when null.</param>
  public Plan(
    ItemId id,
    string title,
    string? description,
    IReadOnlyList<string> links,
    DateTimeOffset createdAt,
    DateTimeOffset updatedAt,
    IReadOnlyList<PlanEntry>? entries = null,
    PlanPlace? place = null)
  {
    Id = id;
    Title = title;
    Description = description;
    Links = links;
    CreatedAt = createdAt;
    UpdatedAt = updatedAt;
    Entries = entries ?? Array.Empty<PlanEntry>();
    Place = place ?? PlanPlace.InPlansFolderFor(id);
  }

  /// <summary>Its ID, unique among the plans in the system folder's plans folder.</summary>
  public ItemId Id { get; }

  /// <summary>Its title.</summary>
  public string Title { get; }

  /// <summary>An optional description.</summary>
  public string? Description { get; }

  /// <summary>Links to related work, such as tickets or documents.</summary>
  public IReadOnlyList<string> Links { get; }

  /// <summary>When it was started.</summary>
  public DateTimeOffset CreatedAt { get; }

  /// <summary>When it was last changed.</summary>
  public DateTimeOffset UpdatedAt { get; }

  /// <summary>
  /// The items the plan touches, one entry each.
  /// </summary>
  public IReadOnlyList<PlanEntry> Entries { get; }

  /// <summary>
  /// Where its file is: in the system folder's plans folder, or anywhere else.
  /// </summary>
  public PlanPlace Place { get; }

  /// <summary>
  /// The same plan with other entries, updated at <paramref name="updatedAt"/>.
  /// </summary>
  public Plan WithEntries(IReadOnlyList<PlanEntry> entries, DateTimeOffset updatedAt)
  {
    return new Plan(Id, Title, Description, Links, CreatedAt, updatedAt, entries, Place);
  }

  /// <summary>
  /// The same plan, with its file at another place.
  /// </summary>
  public Plan WithPlace(PlanPlace place)
  {
    return new Plan(Id, Title, Description, Links, CreatedAt, UpdatedAt, Entries, place);
  }
}
