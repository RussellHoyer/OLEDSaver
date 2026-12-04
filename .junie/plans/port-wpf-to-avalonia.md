---
sessionId: session-261203-192028-uqgh
---

# Requirements

### Overview & Goals
Add Serilog debug logging across the Avalonia `OLEDSaver` project. The logs should be detailed enough to diagnose the window position/state behaviour that is erratic on Windows 11, and to record config load/save results and unhandled exceptions. The WPF project has been removed; only `OLEDSaver` is in scope.

### Scope
**In scope**
- Logger bootstrap and shutdown flush in `Program.cs`, using the already-referenced `Serilog` 4.4.1 and `Serilog.Sinks.File` 7.0.0.
- Global unhandled-exception logging.
- Logging in `App.axaml.cs`, `ViewModels/MainViewModel.cs`, `Views/MainWindow.axaml.cs`, `Providers/ConfigSettingsProvider.cs` and `ViewLocator.cs`.
- Forwarding Avalonia's own internal warnings and errors into the same log file.

**Out of scope**
- Changing the window behaviour itself. This change only makes it observable.
- New NuGet packages, dependency injection, and log settings in the config file.

### Functional Requirements
- Every run writes to a daily rolling file at `%LOCALAPPDATA%/OLEDSaver/logs/oledsaver-YYYYMMDD.log` (on Linux, `~/.local/share/OLEDSaver/logs`). Seven files are kept. The full path is logged at startup.
- The minimum level is `Debug` in Debug builds and `Information` in Release builds.
- Each line includes a timestamp in milliseconds, the level, the source class (`SourceContext`), the thread id and the message.
- The startup header records the app version, OS description, framework, process architecture and base directory.
- Every window event that matters for the Windows bug is logged with its values: `Opened`, `PositionChanged`, `SizeChanged`, the WindowState and WindowDecorations changes, `ScalingChanged`, the restore request, the deferred `Position` apply, and the actual position after the apply.
- Every command is logged with the state before and after it runs.
- Config load and save results are logged, including the `(Success, Message)` values that are currently discarded and any exceptions.
- Unhandled and unobserved task exceptions are logged as `Fatal`/`Error`, and the log is flushed when the app exits.

# Technical Design

### Current Implementation
- `Program.Main` calls `BuildAvaloniaApp().StartWithClassicDesktopLifetime(args)`. It has no try/finally and uses Avalonia's `.LogToTrace()`.
- `App.OnFrameworkInitializationCompleted` constructs `MainWindow` and `MainViewModel` directly, with no DI container.
- `MainViewModel` uses `[ObservableProperty]`/`[RelayCommand]` and raises `RestorePositionRequested(left, top)`. It ignores the tuples returned by `ConfigSettingsProvider`.
- `MainWindow.axaml.cs` handles `Opened`/`Closed`/`SizeChanged`/`PositionChanged`. Its `OnRestorePositionRequested` posts the `Position` apply at `DispatcherPriority.Background`, guarded by `_restorePending`.
- `ConfigSettingsProvider.LoadConfigSettings` throws on a missing file. `SaveConfigSettings` catches exceptions and returns them as a message.

### Key Decisions
- **Static Serilog logger with per-class contexts:** each class gets `private static readonly ILogger Log = Serilog.Log.ForContext<T>();`. This fits the project, which has no DI, and needs no extra packages.
- **Bootstrap in `Program.Main`:** configure `Log.Logger` before Avalonia starts, wrap the start in `try/catch/finally`, log `Fatal` on a crash, and call `Log.CloseAndFlush()` in `finally`.
- **Log location in LocalApplicationData:** the app folder (for example under `Program Files`) may not be writable on Windows. The directory is created at startup and its path is logged.
- **File sink only:** console and debug sinks would need extra packages, so only the file sink is used.
- **Structured properties for state:** for example `"PositionChanged {X},{Y} state={WindowState} blackout={Blackout} pending={Pending} skipped={Skipped}"`. Skipped events are logged too, so the guard logic can be seen.
- **Avalonia bridge:** a small `Logging/SerilogAvaloniaSink : Avalonia.Logging.ILogSink` replaces `.LogToTrace()`. It is limited to `Warning`+ so that layout and binding noise doesn't flood the file.
- **Message templates, not interpolated strings:** this keeps logging cheap and properties structured.

### Proposed Changes
- **`Program.cs`:**
  - Add `ConfigureLogging()` with:
    - `MinimumLevel` set to Debug under `#if DEBUG` and Information otherwise.
    - `Enrich.FromLogContext()`.
    - A thread id enricher. The `Serilog.Enrichers.Thread` package isn't referenced, so this is a small custom class.
    - `WriteTo.File(path, rollingInterval: Day, retainedFileCountLimit: 7, outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] ({ThreadId}) {SourceContext}: {Message:lj}{NewLine}{Exception}")`.
  - Log the startup header.
  - Register `AppDomain.CurrentDomain.UnhandledException` and `TaskScheduler.UnobservedTaskException`.
  - Wrap the start in try/catch/finally.
  - Replace `.LogToTrace()` with the Serilog Avalonia sink.
- **`App.axaml.cs`:** log framework initialization, the lifetime type, and creation of the window and view model. Log `desktop.ShutdownRequested`/`Exit` with the exit code.
- **`ViewModels/MainViewModel.cs`:**
  - Log the constructor, including the config path and default dimensions.
  - For each command (`ToggleBlackout`, `ToggleGUI`, `ToggleWindowStyle`, `ToggleWindowState`, `ExitApplication`, `UpdateDisplayInfo`), log the relevant state before and after it runs.
  - Log `SaveWindowPositions` (the saved values).
  - Log `RestoreWindowPositions`: the restored values, whether each came from the saved dictionary or a fallback, and whether `RestorePositionRequested` has subscribers.
  - Log `SetDisplayInfo` inputs.
  - Log `Save/LoadConfigSettings` results, and wrap `Load` in try/catch so a missing file is logged as a `Warning` instead of crashing the command.
- **`Views/MainWindow.axaml.cs`:**
  - `Opened`: log all `Screens.All` entries (bounds, working area, scaling, primary), the chosen primary screen, the initial `Position`/`ClientSize`/`WindowState`/`DesktopScaling`, and the OS platform.
  - `PositionChanged`: log every event, including whether it was skipped and why.
  - `SizeChanged`: log the old and new size and the WindowState.
  - Override `OnPropertyChanged` (or subscribe to `PropertyChanged`) for `WindowStateProperty`/`WindowDecorationsProperty` and log the old and new values.
  - Add a `ScalingChanged` handler and log its value, for DPI issues on Windows.
  - Restore: log when the request is received, and when the dispatcher apply runs (the requested position vs the actual `Position` read right after setting it).
  - Add one extra `Dispatcher.UIThread.Post(..., Background)` that reads back and logs the settled position. This is diagnostics only and never re-applies the position.
  - `Closed`: log it.
- **`Providers/ConfigSettingsProvider.cs`:** log the file path, whether the file exists, its byte count, the deserialize/serialize result, and exceptions (as `Error` with the exception). The public behaviour and return tuples stay unchanged.
- **`ViewLocator.cs`:** log a `Warning` when no view is found for a view model type.

### File Structure
- Modified: `OLEDSaver/Program.cs`, `OLEDSaver/App.axaml.cs`, `OLEDSaver/ViewModels/MainViewModel.cs`, `OLEDSaver/Views/MainWindow.axaml.cs`, `OLEDSaver/Providers/ConfigSettingsProvider.cs`, `OLEDSaver/ViewLocator.cs`.
- Added: `OLEDSaver/Logging/SerilogAvaloniaSink.cs` (the Avalonia `ILogSink` bridge) and `OLEDSaver/Logging/ThreadIdEnricher.cs`.

### Risks
- `PositionChanged` and `SizeChanged` can fire very often while dragging. They are logged at `Debug`, so Release builds stay quiet. Debug logs may be large, but that is intended for troubleshooting.
- The `ILogSink` signature or the `AppBuilder` hookup (`LogToSink`, `Logger.Sink`) may differ in Avalonia 12. If so, the agent checks the API in the referenced assembly and adapts, or keeps `.LogToTrace()` as a fallback.
- File sink writes are synchronous. That is acceptable for the event volume here; no async sink package is added.

# Testing

### Validation Approach
- Run `dotnet build OLEDSaver/OLEDSaver.csproj` and expect 0 errors and no new warnings.
- Lint the edited and added files in Rider.
- Start the app briefly where possible and check that the log file is created with the startup header. The interactive Windows scenarios are for the user to run.

### Key Scenarios
- After a launch, the log contains the startup header, the screen list and the initial window geometry.
- Toggling Blackout with `F` twice logs the save, the maximize, the restore request, the deferred apply (requested vs actual), the settled read-back, and any `PositionChanged` events that were skipped or accepted.
- Loading config when no config file exists logs a warning and doesn't crash.
- An unhandled exception is written as `Fatal`, and the file is flushed on exit.

# Delivery Steps

### ✓ Step 1: Bootstrap Serilog and global exception logging
Every run writes a rolling log file with a startup header, and the log is flushed on exit or crash.
- Add `ConfigureLogging()` to `Program.cs`: Debug/Information level by build, a file sink under LocalApplicationData with daily rolling and 7 files kept, and the output template.
- Add `Logging/ThreadIdEnricher.cs`.
- Add `Logging/SerilogAvaloniaSink.cs`, limited to Warning and above, and use it in place of `.LogToTrace()`.
- Wrap the start in try/catch/finally with `Log.Fatal` and `Log.CloseAndFlush()`.
- Register the unhandled and unobserved task exception handlers.
- Log the startup header and the `App.axaml.cs` lifetime and shutdown events.
- Build to confirm it compiles.

### ✓ Step 2: Add diagnostic logging to MainWindow window events
The log shows every position, size, state, decoration and scaling change, plus the full restore sequence.
- In `MainWindow.axaml.cs`, log screens and initial geometry on `Opened`.
- Log each `PositionChanged` event, including whether it was skipped and why.
- Log `SizeChanged`, `WindowState`/`WindowDecorations` property changes and `ScalingChanged`.
- Log the restore request, the deferred apply (requested vs actual), and the settled position read back afterwards.
- Log `Closed`.

### * Step 3: Add logging to MainViewModel, ConfigSettingsProvider and ViewLocator
Commands, the blackout save/restore and config I/O are logged, and missing-config failures are handled.
- In `MainViewModel.cs`, log the constructor, each command's state before and after, the saved and restored positions (including where each value came from), and `SetDisplayInfo`.
- Log the `Save/LoadConfigSettings` result tuples, and catch and log a load failure as a warning.
- In `ConfigSettingsProvider.cs`, log the path, file existence, sizes, the deserialize/serialize outcome and exceptions.
- In `ViewLocator.cs`, log a warning when no view is found.
- Run the final build and lint, and check that the log file is created.