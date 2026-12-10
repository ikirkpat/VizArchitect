using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Rendering.Composition;
using Avalonia.Rendering.Composition.Animations;

namespace VizArchitect.App.Desktop.Views;

/// <summary>
/// The thin loading bar across the top of the map: a strip sliding along a solid track. The strip
/// is moved by the compositor on the render thread, not by a style animation on the UI thread, so
/// it keeps sliding while the UI thread is busy. It slides only while the bar is shown.
/// </summary>
public sealed class LoadingStrip : Border
{
  /// <summary>How long the strip takes to cross the bar once.</summary>
  public static readonly TimeSpan SlideTime = TimeSpan.FromMilliseconds(1200);

  private const string OffsetProperty = "Offset";
  private const double StripShare = 0.3;

  private static readonly IBrush TrackBrush = new SolidColorBrush(Color.FromRgb(0xC9, 0xDD, 0xF5));
  private static readonly IBrush StripBrush = new SolidColorBrush(Color.FromRgb(0x1E, 0x6F, 0xD9));

  private readonly Border strip = new Border
  {
    Background = StripBrush,
    HorizontalAlignment = HorizontalAlignment.Left,
  };

  /// <summary>
  /// Creates the bar, with its track and strip.
  /// </summary>
  public LoadingStrip()
  {
    Background = TrackBrush;
    ClipToBounds = true;
    Child = strip;
  }

  /// <summary>Whether the strip is sliding now: the bar is shown, on screen, and has a width.</summary>
  public bool IsSliding { get; private set; }

  /// <inheritdoc />
  protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs args)
  {
    base.OnAttachedToVisualTree(args);
    Restart();
  }

  /// <inheritdoc />
  protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs args)
  {
    base.OnDetachedFromVisualTree(args);
    Stop();
  }

  /// <inheritdoc />
  protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
  {
    base.OnPropertyChanged(change);
    if (change.Property == IsVisibleProperty || change.Property == BoundsProperty)
    {
      Restart();
    }
  }

  // The strip is a share of the bar's width, and starts again from the left when the bar shows or
  // its width changes.
  private void Restart()
  {
    Stop();
    double width = Bounds.Width;
    if (!IsVisible || width <= 0)
    {
      return;
    }

    double stripWidth = width * StripShare;
    strip.Width = stripWidth;
    CompositionVisual? visual = ElementComposition.GetElementVisual(strip);
    if (visual is null)
    {
      return;
    }

    Vector3KeyFrameAnimation slide = visual.Compositor.CreateVector3KeyFrameAnimation();
    slide.Target = OffsetProperty;
    slide.InsertKeyFrame(0f, new Vector3((float)-stripWidth, 0f, 0f));
    slide.InsertKeyFrame(1f, new Vector3((float)width, 0f, 0f));
    slide.Duration = SlideTime;
    slide.IterationBehavior = AnimationIterationBehavior.Forever;
    visual.StartAnimation(OffsetProperty, slide);
    IsSliding = true;
  }

  private void Stop()
  {
    if (!IsSliding)
    {
      return;
    }

    ElementComposition.GetElementVisual(strip)?.StopAnimation(OffsetProperty);
    IsSliding = false;
  }
}
