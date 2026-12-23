# D4: Where does the custom color picker come from?

## Decision (2026-12-23)

Decided: A. Avalonia's package.

## What this decision is solving

Color… and the region's dialog offer the pastel colors, plus a custom choice with a color wheel and a
brightness slider (request 7). The app has no color picker today.

| Today | Where |
|---|---|
| The app uses four Avalonia packages, all at 12.2.0; none has a color picker | `Directory.Packages.props:3` |
| Special controls are drawn by hand (tab bar, loading strip, map) | `src/Apps/VizArchitect.App.Desktop/Views/MapTabBar.cs`, `Views/LoadingStrip.cs` |
| A field used by several dialogs is its own view model and user control | `Views/CodePathField.axaml`, `ViewModels/CodePathFieldViewModel.cs` |

## What's fixed no matter which option

- A shared `RegionColorField` (view) and `RegionColorFieldViewModel` show the pastels and the custom
  picker, used by the region dialog and the Color… dialog.
- The view model holds the color as `RegionColor`, not an Avalonia color, so it stays unit testable.
- Core owns the pastel list and the random pick, since both apps need them. The lighter and darker
  tones are only for drawing, so they're worked out in the desktop app's `Map/`.

## The question

> "Should the wheel and brightness slider be Avalonia's own color picker package, or a control drawn
> in this app?"

## Why it matters

The [desktop conventions](../../../../../docs/architecture/components/vizarchitect-app-desktop/conventions.md)
don't limit packages, and they keep view models free of Avalonia types either way. It's a trade
between a new package to ship and keep up to date, and more code to own and test.

## Options

| Option | File | Summary |
|---|---|---|
| A. Avalonia's package | [avalonia-package.md](avalonia-package.md) | Add `Avalonia.Controls.ColorPicker` 12.2.0; use its ring-shaped `ColorSpectrum` and a `ColorSlider`. |
| B. Our own control | [own-control.md](own-control.md) | A `ColorWheel` control drawn in `Views/`, with a normal slider for brightness. |

## Recommendation

**A. Avalonia's package.** It comes from the same team and version as the rest of the UI, and already
handles the mouse, the keyboard and screen readers. **B** would be better if the installer's size or
the look of the picker mattered more than the work of building one.
