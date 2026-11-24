# Architecture doc changes

Run these once the code exists. Each skill also adds its rows to `services.md`,
`service-level-diagram.md` and `external-dependencies.md` (the system folder and the machine
settings file are its data stores), so those aren't drafted here.

## New service

```text
/mich-docs-init-component-architecture "VizArchitect.App.Desktop" src/Apps/VizArchitect.App.Desktop
```

## New shared module

```text
/mich-docs-init-module-architecture "VizArchitect.Core" src/Core/VizArchitect.Core
```

## New test suites (D6)

```text
/mich-docs-init-test-suite "Unit tests: xUnit tests of one class at a time, with fakes for ports (Core domain rules, OpenSystem and pending changes, desktop view models with a fake dialog service). Projects: tests/Core/VizArchitect.Core.Tests, tests/Apps/VizArchitect.App.Desktop.Tests."
/mich-docs-init-test-suite "Integration tests: xUnit tests of Core's JSON folder store and machine settings against real files in a temporary directory, covering save-and-open round trips. Project: tests/Core/VizArchitect.Core.IntegrationTests."
/mich-docs-init-test-suite "Headless UI tests: xUnit tests that drive the real Avalonia windows with Avalonia.Headless.XUnit (File menu states, dialogs, title mark, save/discard/cancel prompt). Project: tests/Apps/VizArchitect.App.Desktop.UiTests."
```

## Outside `docs/architecture/`

Not required by this step, but worth doing alongside: the design notes for D3 (App.Desktop) and D4
(Core) in `docs/product/design-notes.md` should point to the new docs once they exist, as their
intro says.
