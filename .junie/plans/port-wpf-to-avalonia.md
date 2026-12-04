---
sessionId: session-261203-192028-uqgh
---

# Requirements

### Overview & Goals
Fix the bug where turning Blackout off (`F`) restores `WindowTop` correctly, and then the window drifts to the bottom of the primary screen (`WindowTop` shows 2070 instead of 1335).

### Scope
**In scope**
- Window position sync between `Views/MainWindow.axaml.cs` and `ViewModels/MainViewModel.cs`.
- The order in which Blackout restores the window.

**Out of scope**
- Saving the position to the config file.
- Multi-monitor placement beyond restoring the saved position.

### Functional Requirements
- When Blackout is turned off, the window returns to the exact size and position it had before Blackout. It does not drift afterwards.
- The stats panel (`D`) shows the real window position while the window is in Normal state.
- While the window is maximized or in Blackout, the maximized position (e.g. 1080) does not replace the saved position.
- Moving the window by hand still updates the displayed position.

# Technical Design

### Current Implementation
- `MainWindow.axaml.cs` syncs the position in both directions:
  - **Window to view model (L34–41):** `PositionChanged` writes `WindowLeft` and then `WindowTop`.
  - **View model to window (L21–25):** a `PropertyChanged` handler sets `Position = (WindowLeft, WindowTop)` on every change.
- `MainViewModel.ToggleBlackout` sets `WindowState = Normal` and `WindowDecorations = Full`, then calls `RestoreWindowPositions()`. That sets Left, Top, Height and Width one at a time.

### Root Cause
1. Setting `WindowLeft` first pushes a mixed position to the window: the restored Left with the maximized Top (1080).
2. The window manager applies the un-maximize and the title-bar change **asynchronously**, after the restore code has already run.
3. Each window change sends `PositionChanged`. The handler writes that value into the view model, which sets `Position` again.
4. On X11, the position you set (the inner window) and the position reported back (the outer frame) differ by the frame offset. Each round trip moves the window further, until the window manager clamps it at the bottom of the screen (2070).

### Key Decisions
- **Position flows one way:** from the window to the view model only. `WindowLeft`/`WindowTop` become display-only. This removes the loop.
- **Explicit restore request:** the view model raises a `RestorePositionRequested` event with the saved pixel position. This keeps `MainViewModel` free of Avalonia window types.
- **Deferred restore:** the window applies the position with `Dispatcher.UIThread.Post(..., DispatcherPriority.Background)`, so it runs after the pending un-maximize, title-bar and size changes.
- **Ignore positions while maximized:** `PositionChanged` doesn't write to the view model while `WindowState != Normal`, while `BlackoutSwitch` is on, or while a restore is still pending.

### Proposed Changes
- **`OLEDSaver/ViewModels/MainViewModel.cs`:**
  - Add `public event Action<double, double>? RestorePositionRequested;` (left, top).
  - Change `RestoreWindowPositions()` so it restores `WindowWidth`/`WindowHeight` and the saved `WindowLeft`/`WindowTop` values (for display), then raises `RestorePositionRequested(left, top)`.
  - In `ToggleBlackout`, set `BlackoutSwitch = false` before calling `RestoreWindowPositions()`, so the window knows Blackout has ended when the request arrives.
- **`OLEDSaver/Views/MainWindow.axaml.cs`:**
  - Remove the `PropertyChanged` handler that sets `Position`.
  - On `Opened`, subscribe to `RestorePositionRequested`. On `Closed`, unsubscribe.
  - Handler: set `_restorePending = true`, then post at `Background` priority: `Position = new PixelPoint((int)left, (int)top); _restorePending = false;`.
  - In `PositionChanged`, return early if `_restorePending`, `WindowState != WindowState.Normal`, or `vm.BlackoutSwitch`. Otherwise copy `args.Point` into the view model.

### Risks
- Some X11 window managers apply their own remembered geometry after un-maximize, even after a Background-priority post. If that happens, apply the position a second time once the first `PositionChanged` after the restore arrives, or after a short `DispatcherTimer` delay. Do this at most once, so there's no loop.
- `Position` is in physical pixels while `Width`/`Height` are logical. The saved values come from `PositionChanged` (pixels) and are applied back as pixels, so they stay consistent.

# Testing

### Validation Approach
- Run `dotnet build OLEDSaver/OLEDSaver.csproj` and expect 0 errors.
- Lint the two edited files in Rider.
- The window manager behaviour needs a desktop session. The user should confirm it at runtime.

### Key Scenarios
- Move the window to Top = 1335, press `F` twice, then `D`. The window is at 1335 and stays there.
- During Blackout, the stats panel doesn't overwrite the saved position.
- Dragging the window by hand afterwards updates the displayed position.

# Delivery Steps

### ✓ Step 1: Replace two-way position sync with an explicit restore request
`MainViewModel` no longer pushes the position into the window through property changes, so the feedback loop is gone.
- Add the `RestorePositionRequested` event to `MainViewModel`.
- Rework `RestoreWindowPositions()` to restore the size first and then raise the event with the saved Left/Top.
- In `ToggleBlackout`, clear `BlackoutSwitch` before the restore.
- In `MainWindow.axaml.cs`, remove the `PropertyChanged` handler that sets `Position`.

### ✓ Step 2: Apply the deferred restore and guard PositionChanged in MainWindow
Turning Blackout off puts the window back at its saved position, and it doesn't drift afterwards.
- Subscribe to `RestorePositionRequested` on `Opened` and unsubscribe on `Closed`.
- Apply `Position` with `Dispatcher.UIThread.Post` at `Background` priority, guarded by a `_restorePending` flag.
- Skip `PositionChanged` view-model updates while a restore is pending, while not in Normal state, or while in Blackout.
- Build and lint, and note the runtime scenario for the user to check.