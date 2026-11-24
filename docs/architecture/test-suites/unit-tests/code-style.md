# Code Style

Applies on top of [Code Style](../../../conventions/code-style.md) and
[C# Code Style](../../../conventions/csharp-code-style.md) — those still govern all code here. This
doc covers only what's different or additional in this suite's code.

- **Fakes are plain hand-written classes, never a mocking library.** A fake is named
  `Fake<Port>` when it mainly records what it was sent, and `Scripted<Port>` when the test queues
  answers for it. It exposes what it recorded as read-only properties the test can assert on.
- **Fakes stay dumb.** A fake records calls and hands back what the test told it to; it doesn't
  re-implement the real adapter's logic. Real behavior of an adapter is tested in the integration
  suite.
- **Values used in both Given and Then go in a local variable**, and Then refers to the variable,
  not a repeated literal, so the link between setup and check is easy to see.
- **Async tests return `Task` (or `ValueTask`)**, never `async void`, or xUnit won't wait for them.
  Where an API takes a `CancellationToken`, pass `TestContext.Current.CancellationToken`, as the
  xUnit v3 analyzers ask, so a cancelled test run stops promptly.
