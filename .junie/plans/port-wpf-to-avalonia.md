---
sessionId: session-261203-192028-uqgh
---

# Requirements

### Overview & Goals
Finish porting the WPF `OLEDSaverWPF` app to the Avalonia `OLEDSaver` project (Avalonia 12.2.1, .NET 10, CommunityToolkit.Mvvm) so that it builds and behaves the same on every platform.

### Scope
**In scope**
- Fix the 19 build errors in `MainViewModel.cs`.
- Make one consistent namespace: rename `OLEDSaverr` to `OLEDSaver`.
- Port `ConfigSettingsProvider`.
- Fix `MainWindow.axaml` and its code-behind.

**Out of scope**
- New features.
- Removing the WPF project.
- Packaging.

### Functional Requirements
- Keyboard shortcuts work: C exits, D toggles the UI, M toggles maximize, S toggles the title bar, F toggles blackout.
- The right-click menu runs the same commands, and its check marks show the current state.
- Blackout maximizes the window with no title bar and hides the UI. Turning it off restores the previous size and position.
- The stats panel shows the version, display resolution, and window size and position, and updates on resize.
- Settings load from and save to `OLEDSaverConfig.json`.

# Technical Design

### Key Decisions
- **Commands:** use CommunityToolkit `[RelayCommand]`, replacing Prism-style `DelegateCommand`. Method names are chosen so the generated names match the XAML (`ToggleGUI`, `ToggleBlackout`, `ExitApplication`, …).
- **Properties:** use `[ObservableProperty]` partial properties, replacing `RaisePropertyChanged`. This is the same style `Greeting` already uses.
- **Title bar:** `WindowStyle` becomes `Avalonia.Controls.WindowDecorations` (`Full` / `None`).
- **Screen size:** `SystemParameters` is replaced by `Screens.Primary`, read in `MainWindow.axaml.cs` on `Opened` and passed to `MainViewModel.SetDisplayInfo(w, h)`.
- **Window position:** `Top`/`Left` can't be bound in Avalonia (`Position` is a `PixelPoint`). It is synced in code-behind through `PositionChanged` and the view model's `PropertyChanged`.
- **JSON:** `System.Text.Json` replaces Newtonsoft, so no new package is needed.
- **Exit:** `Environment.Exit` is replaced by `IClassicDesktopStyleApplicationLifetime.Shutdown()`.

### Proposed Changes
- **Namespace:** rename `OLEDSaverr` to `OLEDSaver` in `App.axaml(.cs)`, `ViewLocator.cs`, `ViewModelBase.cs` and `Views/MainWindow.axaml(.cs)`, and remove the `MainViewModel` alias.
- **`OLEDSaver/ViewModels/MainViewModel.cs`:**
  - Convert the properties and commands as described above.
  - Add `SetDisplayInfo(double, double)`.
  - Handle a nullable `CurrentAppVersion`.
- **New `OLEDSaver/Providers/ConfigSettingsProvider.cs`:** ported from WPF, using System.Text.Json.
- **Config path:** use `AppContext.BaseDirectory`.
- **`Views/MainWindow.axaml`:**
  - Add `Width`/`Height` (TwoWay), `WindowDecorations`, `WindowState`, `WindowStartupLocation` and `Background="Black"`.
  - Change `KeyBinding` to `Gesture="X"`.
  - Use `IsVisible="{Binding DisplayGui}"` in place of `Visibility` and the converter.
  - Give menu items `ToggleType="CheckBox"` and `IsChecked` with `Mode=OneWay`.
- **`Views/MainWindow.axaml.cs`:** add `Opened`, `SizeChanged` (runs `UpdateDisplayInfoCommand`) and `PositionChanged` handlers, plus the position-restore sync.

### Risks
- If `MenuItem.IsChecked` binds TwoWay, it fights the toggle commands; `Mode=OneWay` avoids this.
- Screen bounds are in pixels, so divide by `Scaling` to get logical size.

# Testing

### Validation Approach
- Build with `dotnet build OLEDSaver/OLEDSaver.csproj` and expect zero errors.
- Lint the edited files in Rider.
- The window behaviour (shortcuts, blackout) needs a desktop session to check. The agent will confirm it compiles; the user should check the runtime behaviour.

### Key Scenarios
- The compiled bindings in `MainWindow.axaml` resolve against `MainViewModel` with no errors.
- Save, then load, round-trips `WindowConfigSettingsModel` through JSON.

# Delivery Steps

### ✓ Step 1: Unify namespaces and port ConfigSettingsProvider
The project uses only the `OLEDSaver` namespace and the provider exists.
- Rename `OLEDSaverr` to `OLEDSaver` in `App.axaml(.cs)`, `ViewLocator.cs`, `ViewModelBase.cs`, `MainWindow.axaml(.cs)` and `Title`.
- Remove the alias in `App.axaml.cs`.
- Add `Providers/ConfigSettingsProvider.cs`, ported from WPF and using System.Text.Json.

### ✓ Step 2: Convert MainViewModel to CommunityToolkit and Avalonia APIs
`MainViewModel.cs` compiles.
- Change the properties to `[ObservableProperty]` partials and delete the backing fields.
- Change the commands to `[RelayCommand]` methods whose generated names match the XAML.
- Replace `WindowStyle` with `WindowDecorations`.
- Replace `SystemParameters` with a public `SetDisplayInfo(w, h)`.
- Shut down through the desktop lifetime.
- Use `AppContext.BaseDirectory` for the config path.
- Validate the view-model changes; run the clean solution build after Step 3 because the AXAML port is intentionally deferred.

### ✓ Step 3: Fix MainWindow.axaml and code-behind
The window behaves like the WPF version and the solution builds clean.
- Add the window size, decorations, state, startup location and background bindings.
- Change `KeyBinding` to `Gesture`.
- Use `IsVisible` in place of the converter.
- Make menu items checkable with OneWay `IsChecked`.
- In code-behind, add the `Opened` (screen info), `SizeChanged` (update info) and `PositionChanged` handlers.
- Restore the window position when the view model's `WindowTop`/`WindowLeft` change.
- Run a final build and lint.