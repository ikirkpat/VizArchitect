# Code Style

Applies on top of [Code Style](../../../conventions/code-style.md) and
[C# Code Style](../../../conventions/csharp-code-style.md) — those still govern all code here. This
doc covers only what's different or additional in this suite's code.

- **Every `MiReadCopy` goes in an `await using`**, so the system is closed and its temporary
  folder deleted even when the test fails.
- **Targets are `TimeSpan` fields, not inline numbers**, so each target has one name and the
  failure message reads it back.
