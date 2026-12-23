# D4 option A: Avalonia's package

## Changes

| Layer | File | Change |
|---|---|---|
| Build | `Directory.Packages.props`, `VizArchitect.App.Desktop.csproj` [CHANGED] | `Avalonia.Controls.ColorPicker` 12.2.0 |
| Desktop / Startup | `App.axaml` [CHANGED] | includes the package's Fluent styles |
| Desktop / Views | `RegionColorField.axaml` [NEW] | pastel buttons, ring-shaped `ColorSpectrum` (hue and saturation), `ColorSlider` for brightness |
| Desktop / ViewModels | `RegionColorFieldViewModel.cs` [NEW] | the picked color and the pastels |

## Trade-offs

- ✅ Little code to own; mouse, keyboard and accessibility come with it.
- ✅ Same version number as the other Avalonia packages, so they're updated together.
- ⚠️ One more package in the installers.
- ⚠️ Its look follows the package's styles, not ours.
- ⚠️ Not tried in this app yet. Check early that the ring and slider stay in step.

## Class diagram

```mermaid
classDiagram
  class RegionColorField {
    <<view, NEW>>
    ColorSpectrum (ring)
    ColorSlider (brightness)
  }
  class RegionColorFieldViewModel {
    [NEW]
    Pastels
    Color
  }
  class RegionDialogViewModel {
    [NEW]
  }
  RegionColorField ..> RegionColorFieldViewModel
  RegionDialogViewModel *-- RegionColorFieldViewModel
```

## Flow: pick a custom color

```mermaid
flowchart LR
  subgraph Views
    W[Ring and slider from the package] --> C[Convert to RegionColor]
  end
  subgraph ViewModels
    V[RegionColorFieldViewModel.Color] --> A[Accept]
  end
  subgraph Core
    S[SetRegionColor]
  end
  C --> V
  A --> S
```
