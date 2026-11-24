# Components

Detail behind each box in the [Component Diagram](component-diagram.md).

## Startup (`Program.cs`, `App.axaml.cs`)

### Composition root

`Program.Main` (`src/Apps/VizArchitect.App.Desktop/Program.cs`) starts Avalonia with the classic
desktop lifetime. `Program.BuildAvaloniaApp` is also used by Avalonia's design-time previewer.

`App.CreateMainWindow` (`src/Apps/VizArchitect.App.Desktop/App.axaml.cs`) is the only place the
real pieces are chosen. It builds, with `new`:

- `JsonSystemFolderStore` and `JsonCodeLocationSettings` (from `VizArchitect.Core`). The settings
  file is `<ApplicationData>/VizArchitect/code-locations.json`, from
  `Environment.SpecialFolder.ApplicationData`.
- `SystemSessions`, given the store and settings.
- `AvaloniaDialogService`, given a function that returns the main window as the owner of every
  dialog.
- `MainWindowViewModel`, then `MainWindow` around it.

`App.axaml` loads the Fluent theme. There's no dependency injection container and no
configuration file.

## Views (`Views/`, `Map/`)

### Windows and dialogs

Avalonia XAML files with a small code-behind each, in `src/Apps/VizArchitect.App.Desktop/Views/`:

| File | Purpose |
|---|---|
| `MainWindow.axaml(.cs)` | The only main window: the File menu (New system, Open system, Save, Exit) and the map panel, shown once a system is open. The code-behind cancels the first close so the unsaved-work question can be asked. |
| `SystemMapView.axaml(.cs)` | The open system at the System level: the button row (Edit system, Code location, Add/Edit/Remove component), the `MapCanvas`, and the status bar (last refreshed, code location in use). |
| `ItemDetailsDialog.axaml(.cs)` | One dialog for ID, name and description, used for New system, Edit system, Add component and Edit component. |
| `CodeLocationDialog.axaml(.cs)` | Sets the code location: path, keep on this machine or share, and which to use when there are both. |
| `RuleCheckedDialog.cs` | Base window for the two dialogs above: OK closes only if the view model's `Confirm()` works. |
| `MessageDialog.axaml(.cs)` | Shows an error message. |
| `ConfirmDialog.axaml(.cs)` | Asks the user to confirm something (for example, removing a component); Cancel is the default button. Closes with true when confirmed. |
| `UnsavedChangesDialog.axaml(.cs)` | Asks Save / Discard / Cancel; closes with an `UnsavedChoice`. |

Windows and dialogs take their view model in the constructor, so the project turns off Avalonia
warning `AVLN3001` (see the comment in `VizArchitect.App.Desktop.csproj`). Compiled bindings are on
by default (`AvaloniaUseCompiledBindingsByDefault`).

### UI text

`WindowText.cs`, `MapText.cs` and `DialogText.cs` hold every piece of text the user sees as
`const` strings. XAML reads them with `{x:Static}`, and view models use them for titles and
messages.

### Map drawing (`Map/`)

- `MapCanvas.cs` is a single Avalonia `Control` that draws every component box itself and selects
  a box when it's clicked (two-way `SelectedBox` binding). Its comment says drawing all boxes in one
  control keeps large maps fast. `LaidOutBoxes` exposes where each box was drawn, used for
  hit-testing and by the UI tests.
- `BoxLayout.cs` places boxes so none overlap, using MSAGL's Sugiyama layout (the `Msagl` NuGet
  package, external). `LayoutBox.cs` is its input.

Boxes are laid out again whenever the `Boxes` collection changes. Positions aren't saved.

## View Models (`ViewModels/`)

All built on CommunityToolkit.Mvvm (`ObservableObject`, `[ObservableProperty]`,
`[RelayCommand]`), an external package.

### Main window and map

| Class | Purpose |
|---|---|
| `MainWindowViewModel` | The window title (with `* ` while there's unsaved work) and the File menu commands. Holds `SaveOpenSystem()`, which asks for a usable folder on the first save and shows save errors. Swaps in a new `SystemMapViewModel` when a system is created or opened. |
| `SystemMapViewModel` | The map: one `ComponentBoxViewModel` per component, the selected box, the status bar text, and the commands for the map's buttons. Reloads from `OpenSystem` on every `Changed` event. |
| `ComponentBoxViewModel` | One box: the component's ID (its layout key) and name. |
| `UnsavedWorkGuard` | Runs before leaving the open system (new, open, exit, close). Asks Save / Discard / Cancel when there's unsaved work, and uses `MainWindowViewModel.SaveOpenSystem` to save. |

### Dialog view models

| Class | Purpose |
|---|---|
| `RuleCheckedDialogViewModel` | Base class. `Confirm()` runs `Accept()`; a `DomainRuleException` keeps the dialog open and shows the message in `ErrorMessage`. |
| `ItemDetailsDialogViewModel` | Base class with `Title`, `IdText`, `Name`, `Description`. |
| `NewSystemDialogViewModel` | Calls `SystemSessions.CreateNew`; the result is `CreatedSystem`. |
| `SystemDetailsDialogViewModel` | Applies an `EditSystemDetailsChange`. |
| `ComponentDialogViewModel` | `ForAdd` / `ForEdit`; applies an `AddComponentChange` or `EditComponentChange`. |
| `CodeLocationDialogViewModel` | Only collects the choices and checks them. `SystemMapViewModel.SetCodeLocation` applies them after OK, since they may write the settings file. |

See the [request flow example](component-diagram.md#request-flow-example--add-a-component-then-file--save)
for how a dialog view model, `OpenSystem` and the map work together.

## Dialog service (`Dialogs/`)

- `IDialogService.cs` — everything that asks the user something in a separate window: the three
  folder pickers, the unsaved-work question, error messages, and `ShowDialog(object)` for the app's
  own dialogs. View models depend only on this interface.
- `AvaloniaDialogService.cs` — the real implementation. Folder pickers use Avalonia's
  `StorageProvider.OpenFolderPickerAsync`. `ShowDialog` picks the window for a view model by its
  type (`ItemDetailsDialogViewModel` → `ItemDetailsDialog`, `CodeLocationDialogViewModel` →
  `CodeLocationDialog`) and throws for any other type.
- `UnsavedChoice.cs` — Save, Discard or Cancel.

Tests replace the service with `ScriptedDialogService`
(`tests/Apps/VizArchitect.App.Desktop.Tests/Fakes/ScriptedDialogService.cs`), which hands back
answers the test queued.

## VizArchitect.Core (`src/Core/VizArchitect.Core`)

A separate module the app references by project reference. It's documented in the
[VizArchitect.Core module doc](../../modules/VizArchitect.Core.md); in short:

- **Editing** — `SystemSessions` creates a new system (nothing written) or opens one from a folder,
  and returns an `OpenSystem`. `OpenSystem` holds the system with every pending change applied,
  raises `Changed`, and saves only the files the pending changes touch. Change classes are in
  `Editing/Changes/`.
- **Systems** — `SoftwareSystem`, `Component`, `ItemId` and `ItemName`. Every domain rule is
  checked here and breaks with a `DomainRuleException` whose message is shown to the user.
- **Storage** — `JsonSystemFolderStore` reads and writes the system folder; `SafeFileWriter`
  writes each file through a temporary file and a move. A folder that can't be read throws
  `SystemFolderException`, which `MainWindowViewModel` shows as an error.
- **Settings** — `JsonCodeLocationSettings` reads and writes this machine's code location settings
  file.

## Data stores

- **System folder** — `system.json` plus `components/<component-id>.json`, in a folder the user
  picks. Written only on File → Save. See
  [External Dependencies](../../external-dependencies.md#system-folder).
- **Machine settings** — `<app-data>/VizArchitect/code-locations.json`, keyed by each system
  folder's full path. See
  [External Dependencies](../../external-dependencies.md#machine-code-location-settings-code-locationsjson).

## External packages

Avalonia 12.2 (`Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Avalonia.Skia`),
CommunityToolkit.Mvvm 8.4 and MSAGL (`Msagl` 1.2.1) are NuGet packages outside this repo, with
versions set in `Directory.Packages.props`.
