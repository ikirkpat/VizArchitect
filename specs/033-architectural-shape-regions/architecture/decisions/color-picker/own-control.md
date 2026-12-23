# D4 option B: Our own control

## Changes

| Layer | File | Change |
|---|---|---|
| Desktop / Views | `ColorWheel.cs` [NEW] | draws the hue and saturation wheel, follows the pointer and arrow keys |
| Desktop / Map | `ColorWheelGeometry.cs` [NEW] | pointer spot to color and back; unit tested |
| Desktop / Views | `RegionColorField.axaml` [NEW] | pastel buttons, `ColorWheel`, a normal `Slider` for brightness |
| Desktop / ViewModels | `RegionColorFieldViewModel.cs` [NEW] | the picked color and the pastels |

## Trade-offs

- ✅ No new package; the picker looks and acts exactly as we want.
- ✅ Follows the app's habit of drawing its own special controls.
- ⚠️ We write and test the drawing, pointer handling, keyboard use and accessibility ourselves.
- ⚠️ More work for a small part of the feature.

## Class diagram

```mermaid
classDiagram
  class ColorWheel {
    <<control, NEW>>
  }
  class ColorWheelGeometry {
    [NEW]
    ColorAt(spot)
    SpotOf(color)
  }
  class RegionColorField {
    <<view, NEW>>
  }
  class RegionColorFieldViewModel {
    [NEW]
    Pastels
    Color
  }
  RegionColorField *-- ColorWheel
  ColorWheel ..> ColorWheelGeometry
  RegionColorField ..> RegionColorFieldViewModel
```

## Flow: pick a custom color

```mermaid
flowchart LR
  subgraph Views
    W[ColorWheel press or drag] --> G[ColorWheelGeometry.ColorAt]
    B[Brightness slider]
  end
  subgraph ViewModels
    V[RegionColorFieldViewModel.Color] --> A[Accept]
  end
  subgraph Core
    S[SetRegionColor]
  end
  G --> V
  B --> V
  A --> S
```
