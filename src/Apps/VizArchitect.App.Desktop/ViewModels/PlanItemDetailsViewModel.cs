using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VizArchitect.App.Desktop.Text;
using VizArchitect.Core.Api;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// The details panel: the fields of a palette draft not yet sent to Core, or of the code item,
/// package or method flow step selected under a plan. Apply sends the draft or the changes; Core's
/// refusal shows in <see cref="Error"/>. Escape, or selecting something else, drops a draft.
/// </summary>
public partial class PlanItemDetailsViewModel : ObservableObject
{
  private readonly IOpenSystem openSystem;
  private readonly MapActivity activity;
  private PaletteItemViewModel? draftItem;
  private PlanDraftPlace draftPlace = PlanDraftPlace.None;
  private MapBoxViewModel? selected;
  private FlowNodeDto? selectedStep;
  private string shownParentText = string.Empty;

  [ObservableProperty]
  [NotifyPropertyChangedFor(nameof(IsDraft))]
  [NotifyPropertyChangedFor(nameof(HasId))]
  [NotifyPropertyChangedFor(nameof(HasVersion))]
  [NotifyPropertyChangedFor(nameof(HasKind))]
  [NotifyPropertyChangedFor(nameof(HasDescription))]
  [NotifyPropertyChangedFor(nameof(HasParent))]
  [NotifyPropertyChangedFor(nameof(IsStep))]
  [NotifyPropertyChangedFor(nameof(HasName))]
  [NotifyPropertyChangedFor(nameof(HasStepText))]
  [NotifyPropertyChangedFor(nameof(HasUses))]
  private bool isShown;

  [ObservableProperty]
  private string title = string.Empty;

  [ObservableProperty]
  private string idText = string.Empty;

  [ObservableProperty]
  private string name = string.Empty;

  [ObservableProperty]
  private string? description;

  [ObservableProperty]
  private string? kindLabel;

  [ObservableProperty]
  private string version = string.Empty;

  [ObservableProperty]
  private string parentText = string.Empty;

  [ObservableProperty]
  private string? error;

  [ObservableProperty]
  private string? stepText;

  /// <summary>A region draft's own fields; null for anything else.</summary>
  [ObservableProperty]
  private RegionDraftFieldsViewModel? region;

  /// <summary>
  /// Creates the panel for an open system.
  /// </summary>
  /// <param name="openSystem">The open system.</param>
  /// <param name="activity">The map's activity, which runs Apply's writes in the background.</param>
  public PlanItemDetailsViewModel(IOpenSystem openSystem, MapActivity activity)
  {
    this.openSystem = openSystem;
    this.activity = activity;
    UsesPicker = new FlowUsesPicker(openSystem);
  }

  /// <summary>Whether it shows a draft from the palette, rather than an item on the map.</summary>
  public bool IsDraft => IsShown && draftItem is not null;

  /// <summary>Whether the item needs an ID: a component, build unit, external system or region draft.</summary>
  public bool HasId => IsDraft && draftItem!.Kind is PaletteItemKind.Component or PaletteItemKind.BuildUnit or PaletteItemKind.ExternalSystem or PaletteItemKind.Region;

  /// <summary>Whether the item is a package, with a version.</summary>
  public bool HasVersion => IsShown && ShownKind == PaletteItemKind.ExternalPackage;

  /// <summary>Whether the item is a code item, with a kind label and detail fields.</summary>
  public bool HasKind => IsShown && ShownKind == PaletteItemKind.Code;

  /// <summary>Whether the item has a description: anything but a package or a flow step.</summary>
  public bool HasDescription => IsShown && !IsStep && ShownKind != PaletteItemKind.ExternalPackage;

  /// <summary>Whether it shows a method flow step, selected or drafted.</summary>
  public bool IsStep => IsShown && (selectedStep is not null || draftItem?.Kind == PaletteItemKind.MemberUse);

  /// <summary>Whether the item has a name of its own to type: anything but a flow step.</summary>
  public bool HasName => IsShown && !IsStep;

  /// <summary>Whether the step has text: a decision's or loop's condition, or an exit's keyword.</summary>
  public bool HasStepText => IsStep && StepKind is FlowNodeKind.Decision or FlowNodeKind.Loop or FlowNodeKind.Exit;

  /// <summary>Whether the step uses a member, picked with <see cref="UsesPicker"/>.</summary>
  public bool HasUses => IsStep && StepKind == FlowNodeKind.MemberUse;

  /// <summary>Picks the member a member use uses.</summary>
  public FlowUsesPicker UsesPicker { get; }

  /// <summary>Whether the item is a code item on the map, which can move to another parent.</summary>
  public bool HasParent => IsShown && !IsDraft && ShownKind == PaletteItemKind.Code;

  /// <summary>The labels the code item's kind can take.</summary>
  public ObservableCollection<string> KindLabels { get; } = new ObservableCollection<string>();

  /// <summary>The code item's detail fields, from the planning help.</summary>
  public ObservableCollection<PlanDetailFieldViewModel> Details { get; } = new ObservableCollection<PlanDetailFieldViewModel>();

  // A step is edited as the kind it has in the code, not the kind it's drawn as: a member use
  // drawn as a decision over implementations is still a member use.
  private FlowNodeKind? StepKind => selectedStep?.StepKind ?? selectedStep?.Kind ?? (draftItem?.Kind == PaletteItemKind.MemberUse ? FlowNodeKind.MemberUse : null);

  private PaletteItemKind? ShownKind
  {
    get
    {
      if (draftItem is not null)
      {
        return draftItem.Kind;
      }

      if (selected?.Node is not CodeBoxRef node)
      {
        return null;
      }

      return node.Key is null ? PaletteItemKind.ExternalPackage : PaletteItemKind.Code;
    }
  }

  /// <summary>
  /// Shows a new draft of <paramref name="item"/>, to go at <paramref name="place"/> once applied.
  /// </summary>
  public void StartDraft(PaletteItemViewModel item, PlanDraftPlace place)
  {
    Clear();
    draftItem = item;
    draftPlace = place;
    Title = string.Format(CultureInfo.CurrentCulture, MapText.NewItemFormat, item.Label);
    if (item.Kind == PaletteItemKind.Code)
    {
      ShowKind(place.Owner!.Value, item.CodeKind!.Value, item.Label, null);
    }
    else if (item.Kind == PaletteItemKind.Region)
    {
      Region = new RegionDraftFieldsViewModel(openSystem, place.RegionLevel!.Value);
    }

    IsShown = true;
  }

  /// <summary>
  /// Shows the selected box's fields when it's a code item or package a plan can change, and
  /// hides the panel otherwise. A draft is dropped either way.
  /// </summary>
  public void Select(MapBoxViewModel? box)
  {
    Clear();
    if (openSystem.OpenPlanId is not null && box?.FlowNode is FlowNodeDto flowNode && flowNode.Step is not null)
    {
      ShowStep(flowNode);
      return;
    }

    if (openSystem.OpenPlanId is null || box?.Node is not CodeBoxRef node || !CanShow(node))
    {
      IsShown = false;
      return;
    }

    selected = box;
    Title = box.Name;
    if (node.Key is null)
    {
      ShowPackage(node.Owner.PackageKey!);
    }
    else
    {
      ShowCode(box, node);
    }

    IsShown = true;
  }

  [RelayCommand(CanExecute = nameof(CanApply))]
  private async Task Apply()
  {
    try
    {
      if (draftItem is not null)
      {
        await activity.WriteInBackground(DraftWriteOf(draftItem));
        Clear();
        IsShown = false;
        return;
      }

      if (selectedStep is not null)
      {
        await activity.WriteInBackground(StepWriteOf(selectedStep));
        Error = null;
        return;
      }

      await ApplyToSelected();
      Error = null;
    }
    catch (DomainRuleException exception)
    {
      Error = exception.Message;
    }
  }

  [RelayCommand]
  private void Escape()
  {
    if (draftItem is null)
    {
      return;
    }

    Clear();
    IsShown = false;
  }

  partial void OnKindLabelChanged(string? value)
  {
    if (value is null || CodeOwner() is not CodeOwnerRef owner || CodeKindShown() is not CodeNodeKind kind)
    {
      return;
    }

    Dictionary<string, string> values = Details.ToDictionary(field => field.Name, field => field.Value);
    ShowDetailFields(owner, kind, values);
  }

  private static bool CanShow(CodeBoxRef node)
  {
    return node.Key is not null || node.Owner.PackageKey is not null;
  }

  private void Clear()
  {
    draftItem = null;
    draftPlace = PlanDraftPlace.None;
    selected = null;
    selectedStep = null;
    StepText = null;
    Region = null;
    UsesPicker.Clear();
    shownParentText = string.Empty;
    IdText = string.Empty;
    Name = string.Empty;
    Description = null;
    Version = string.Empty;
    ParentText = string.Empty;
    Error = null;
    KindLabels.Clear();
    Details.Clear();
    KindLabel = null;
  }

  private void ShowStep(FlowNodeDto step)
  {
    selectedStep = step;
    Title = step.Name;
    StepText = step.Text;
    IsShown = true;
  }

  // A step keeps its place when it's edited; only what it uses and its text change. The write is
  // built here, from what the panel shows, and run in the background.
  private Action StepWriteOf(FlowNodeDto step)
  {
    FlowStepRef stepRef = step.Step!.Value;
    FlowNodeKind kind = step.StepKind ?? step.Kind;
    CodeBoxRef? uses = kind == FlowNodeKind.MemberUse ? UsesPicker.Picked ?? step.Box : null;
    string? name = kind == FlowNodeKind.InnerFunction ? step.Name : null;
    FlowStepDraft draft = new FlowStepDraft(stepRef.Member, kind, uses, OptionalTextOf(StepText), name, new FlowPlace(null, 0, null));
    return () => openSystem.EditFlowStep(stepRef, draft);
  }

  private void ShowPackage(string key)
  {
    ExternalPackageDto? package = openSystem.Current.ExternalPackages.FirstOrDefault(candidate => candidate.Key == key);
    Name = package?.Name ?? string.Empty;
    Version = package?.Version ?? string.Empty;
  }

  private void ShowCode(MapBoxViewModel box, CodeBoxRef node)
  {
    Name = box.Name;
    Description = box.Description;
    shownParentText = ParentKeyOf(node)?.Value ?? string.Empty;
    ParentText = shownParentText;
    if (box.CodeKind is CodeNodeKind kind)
    {
      ShowKind(node.Owner, kind, box.KindLabel ?? string.Empty, box.Details);
    }
  }

  private void ShowKind(CodeOwnerRef owner, CodeNodeKind kind, string label, IReadOnlyDictionary<string, string>? values)
  {
    PlanningKindDto? help = HelpFor(owner, kind);
    foreach (string offered in help?.Labels ?? new[] { label })
    {
      KindLabels.Add(offered);
    }

    ShowDetailFields(owner, kind, values ?? new Dictionary<string, string>());
    KindLabel = label;
  }

  private void ShowDetailFields(CodeOwnerRef owner, CodeNodeKind kind, IReadOnlyDictionary<string, string> values)
  {
    Details.Clear();
    PlanningKindDto? help = HelpFor(owner, kind);
    foreach (PlanningDetailDto detail in help?.Details ?? Array.Empty<PlanningDetailDto>())
    {
      string value = values.TryGetValue(detail.Name, out string? given) ? given : string.Empty;
      Details.Add(new PlanDetailFieldViewModel(detail.Name, detail.Label, detail.IsList, value));
    }
  }

  private PlanningKindDto? HelpFor(CodeOwnerRef owner, CodeNodeKind kind)
  {
    return openSystem.PlanningHelpFor(owner).Kinds.FirstOrDefault(candidate => candidate.Kind == kind);
  }

  // The node's parent in the grouping: the level it's a box on, one step up its map path.
  private CodeKey? ParentKeyOf(CodeBoxRef node)
  {
    CodeMapDto map = openSystem.CodeMapFor(new CodeMapRequest(CodeScopeRef.ForBox(node), Array.Empty<CodeBoxRef>(), false));
    if (map.Path.Count < 2)
    {
      return null;
    }

    return map.Path[map.Path.Count - 2].Scope.Box?.Key;
  }

  private CodeOwnerRef? CodeOwner() => draftItem is not null ? draftPlace.Owner : selected?.Node?.Owner;

  private CodeNodeKind? CodeKindShown() => draftItem is not null ? draftItem.CodeKind : selected?.CodeKind;

  // The draft's write, built here from what the panel shows, to run in the background.
  private Action DraftWriteOf(PaletteItemViewModel item)
  {
    string name = Name;
    string version = Version;
    string? shownDescription = OptionalTextOf(Description);
    switch (item.Kind)
    {
      case PaletteItemKind.ExternalSystem:
      {
        ItemId id = ItemId.Parse(IdText);
        return () => openSystem.AddExternalSystem(id, name, shownDescription);
      }

      case PaletteItemKind.Component:
      {
        ItemId id = ItemId.Parse(IdText);
        return () => openSystem.AddComponent(id, name, shownDescription);
      }

      case PaletteItemKind.BuildUnit:
      {
        ItemId id = ItemId.Parse(IdText);
        ItemId componentId = draftPlace.ComponentId!;
        return () => openSystem.AddBuildUnit(componentId, id, name, shownDescription, null, null);
      }

      case PaletteItemKind.Region:
      {
        ItemId id = ItemId.Parse(IdText);
        CodeScopeRef level = draftPlace.RegionLevel!.Value;
        MapDropSpot? spot = draftPlace.RegionSpot;
        NewRegion newRegion = new NewRegion(id, name, shownDescription, Region!.SelectedShape.Shape, Region.IsHollow, Region.Color.Color);
        return () => newRegion.AddTo(openSystem, level, spot);
      }

      case PaletteItemKind.ExternalPackage:
        return () => openSystem.AddExternalPackage(name, version);
      case PaletteItemKind.MemberUse:
      {
        FlowStepDraft draft = new FlowStepDraft(draftPlace.FlowMember!.Value, FlowNodeKind.MemberUse, UsesPicker.Picked, null, null, draftPlace.FlowPlace!.Value);
        return () => openSystem.AddFlowStep(draft);
      }

      default:
      {
        CodeOwnerRef owner = draftPlace.Owner!.Value;
        CodeKey? parent = draftPlace.Parent;
        CodeNodeKind kind = item.CodeKind!.Value;
        string label = KindLabel ?? item.Label;
        IReadOnlyDictionary<string, string> details = DetailValues();
        return () => openSystem.AddCodeNode(owner, parent, kind, label, name, shownDescription, details);
      }
    }
  }

  // The Parent field names a node of the item's own build unit or package; blank is its top.
  private CodeBoxRef ParentBoxOf(CodeBoxRef node)
  {
    if (string.IsNullOrWhiteSpace(ParentText))
    {
      return CodeBoxRef.ForOwner(node.Owner);
    }

    CodeKey parent = CodeKey.Parse(ParentText.Trim());
    return CodeBoxRef.ForNode(node.Owner, parent);
  }

  // A move goes first, since an edit can give the item a new key. Each write is built here, from
  // what the panel shows, and run in the background.
  private async Task ApplyToSelected()
  {
    CodeBoxRef node = selected!.Node!.Value;
    string name = Name;
    if (node.Key is null)
    {
      string packageKey = node.Owner.PackageKey!;
      string version = Version;
      await activity.WriteInBackground(() => openSystem.EditExternalPackage(packageKey, name, version));
      return;
    }

    string parentText = ParentText.Trim();
    if (parentText != shownParentText)
    {
      CodeBoxRef parent = ParentBoxOf(node);
      await activity.WriteInBackground(() => openSystem.MoveCodeNode(node, parent));
      shownParentText = parentText;
    }

    if (ChangesFields())
    {
      string label = KindLabel ?? string.Empty;
      string? description = OptionalTextOf(Description);
      IReadOnlyDictionary<string, string> details = DetailValues();
      await activity.WriteInBackground(() => openSystem.EditCodeNode(node, label, name, description, details));
    }
  }

  private bool ChangesFields()
  {
    IReadOnlyDictionary<string, string> shownDetails = selected!.Details ?? new Dictionary<string, string>();
    bool changesDetails = Details.Any(field => field.Value != (shownDetails.TryGetValue(field.Name, out string? shown) ? shown : string.Empty));
    return Name != selected.Name
      || KindLabel != selected.KindLabel
      || OptionalTextOf(Description) != selected.Description
      || changesDetails;
  }

  private Dictionary<string, string> DetailValues()
  {
    return Details
      .Where(field => !string.IsNullOrWhiteSpace(field.Value))
      .ToDictionary(field => field.Name, field => field.Value.Trim());
  }

  private static string? OptionalTextOf(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

  // Off while another app holds the edit lock.
  private bool CanApply() => openSystem.CanEdit;
}
