using CommunityToolkit.Mvvm.ComponentModel;
using VizArchitect.Domain.Common;

namespace VizArchitect.App.Desktop.ViewModels;

/// <summary>
/// A dialog whose OK applies something that may break a domain rule. If it does, the dialog stays
/// open and shows the reason, so the user can fix what they typed.
/// </summary>
public abstract partial class RuleCheckedDialogViewModel : ObservableObject
{
  [ObservableProperty]
  private string? errorMessage;

  /// <summary>
  /// The map's activity, which runs the dialog's write to the open system in the background, with
  /// the map busy; null runs it on the calling thread, for a dialog that writes nothing there.
  /// </summary>
  public MapActivity? Activity { get; set; }

  /// <summary>
  /// Tries what the dialog's OK does, in the background through <see cref="Activity"/> when it's
  /// set. Returns true if it worked and the dialog can close.
  /// </summary>
  public async Task<bool> Confirm()
  {
    try
    {
      if (Activity is null)
      {
        Accept();
      }
      else
      {
        await Activity.WriteInBackground(Accept);
      }
    }
    catch (DomainRuleException exception)
    {
      ErrorMessage = exception.Message;
      return false;
    }

    ErrorMessage = null;
    return true;
  }

  /// <summary>
  /// Does what the dialog's OK does.
  /// </summary>
  /// <exception cref="DomainRuleException">It would break a rule; nothing was changed.</exception>
  protected abstract void Accept();

  /// <summary>
  /// Turns an empty or blank optional field into null.
  /// </summary>
  protected static string? OptionalText(string? text)
  {
    if (string.IsNullOrWhiteSpace(text))
    {
      return null;
    }

    return text;
  }
}
