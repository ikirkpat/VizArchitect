# Code Style

Applies on top of [Code Style](../../../conventions/code-style.md) and
[C# Code Style](../../../conventions/csharp-code-style.md) — those still govern all code here.
This doc covers only what's different or additional in this suite's code.

- **Every test uses `[AvaloniaFact]` or `[AvaloniaTheory]`**, never `[Fact]` or `[Theory]`. Only
  the Avalonia attributes run the test on the headless UI thread.
