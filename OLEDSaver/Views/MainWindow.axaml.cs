using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using OLEDSaver.ViewModels;
using Serilog;

namespace OLEDSaver.Views;

public partial class MainWindow : Window
{
    private static readonly ILogger Log = Serilog.Log.ForContext<MainWindow>();

    private MainViewModel? _viewModel;
    private bool _restorePending;

    public MainWindow()
    {
        Log.Debug("Constructing MainWindow");
        InitializeComponent();

        Opened += (_, _) =>
        {
            var platform = OperatingSystem.IsWindows()
                ? "Windows"
                : OperatingSystem.IsLinux()
                    ? "Linux"
                    : OperatingSystem.IsMacOS()
                        ? "macOS"
                        : "Other";
            Log.Information("MainWindow opened on {Platform}: {OSDescription}", platform,
                RuntimeInformation.OSDescription);

            var screens = Screens.All;
            Log.Information("Detected {ScreenCount} screens", screens.Count);
            for (var index = 0; index < screens.Count; index++)
            {
                var detectedScreen = screens[index];
                Log.Information(
                    "Screen {ScreenIndex}: bounds={Bounds} workingArea={WorkingArea} scaling={Scaling} primary={IsPrimary}",
                    index,
                    detectedScreen.Bounds,
                    detectedScreen.WorkingArea,
                    detectedScreen.Scaling,
                    detectedScreen.IsPrimary);
            }

            Log.Information(
                "Initial window geometry: position={Position} clientSize={ClientSize} state={WindowState} desktopScaling={DesktopScaling}",
                Position,
                ClientSize,
                WindowState,
                DesktopScaling);

            if (DataContext is not MainViewModel viewModel)
            {
                Log.Warning("MainWindow opened without a MainViewModel DataContext");
                return;
            }

            _viewModel = viewModel;
            viewModel.RestorePositionRequested += OnRestorePositionRequested;

            if (Screens.Primary is { } primaryScreen)
            {
                Log.Information(
                    "Selected primary screen: bounds={Bounds} workingArea={WorkingArea} scaling={Scaling}",
                    primaryScreen.Bounds,
                    primaryScreen.WorkingArea,
                    primaryScreen.Scaling);
                viewModel.SetDisplayInfo(
                    primaryScreen.Bounds.Width / primaryScreen.Scaling,
                    primaryScreen.Bounds.Height / primaryScreen.Scaling);
            }
            else
                Log.Warning("No primary screen is available when MainWindow opened");
        };

        Closed += (_, _) =>
        {
            Log.Information("MainWindow closed at position={Position} clientSize={ClientSize} state={WindowState}",
                Position, ClientSize, WindowState);

            if (_viewModel is null)
                return;

            _viewModel.RestorePositionRequested -= OnRestorePositionRequested;
            _viewModel = null;
        };

        SizeChanged += (_, args) =>
        {
            Log.Debug("SizeChanged old={OldSize} new={NewSize} state={WindowState}",
                args.PreviousSize, args.NewSize, WindowState);

            if (DataContext is MainViewModel viewModel)
                viewModel.UpdateDisplayInfoCommand.Execute(null);
        };

        PositionChanged += OnPositionChanged;
        ScalingChanged += (_, _) =>
            Log.Debug("ScalingChanged renderScaling={RenderScaling} desktopScaling={DesktopScaling}",
                RenderScaling, DesktopScaling);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == Window.WindowStateProperty)
            Log.Information("WindowState changed from {OldValue} to {NewValue}", change.OldValue, change.NewValue);
        else if (change.Property == Window.WindowDecorationsProperty)
            Log.Information("WindowDecorations changed from {OldValue} to {NewValue}", change.OldValue,
                change.NewValue);
    }

    private void OnPositionChanged(object? sender, PixelPointEventArgs args)
    {
        var viewModel = DataContext as MainViewModel;
        var skipReason = _restorePending
            ? "restore pending"
            : WindowState != WindowState.Normal
                ? "window state is not normal"
                : viewModel is null
                    ? "view model unavailable"
                    : viewModel.BlackoutSwitch
                        ? "blackout active"
                        : null;

        Log.Debug(
            "PositionChanged {X},{Y} state={WindowState} blackout={Blackout} pending={Pending} skipped={Skipped} reason={Reason}",
            args.Point.X,
            args.Point.Y,
            WindowState,
            viewModel?.BlackoutSwitch,
            _restorePending,
            skipReason is not null,
            skipReason);

        if (skipReason is not null || viewModel is null)
            return;

        viewModel.WindowLeft = args.Point.X;
        viewModel.WindowTop = args.Point.Y;
    }

    private void OnRestorePositionRequested(double left, double top)
    {
        Log.Information(
            "Restore position requested: requested={X},{Y} current={Position} state={WindowState} pending={Pending}",
            left,
            top,
            Position,
            WindowState,
            _restorePending);
        _restorePending = true;
        Dispatcher.UIThread.Post(() =>
        {
            Log.Information(
                "Applying deferred restore position: requested={X},{Y} current={Position} state={WindowState}",
                left, top, Position, WindowState);
            Position = new PixelPoint((int)left, (int)top);
            Log.Information("Deferred restore position applied: requested={X},{Y} actual={Position}", left, top,
                Position);
            _restorePending = false;

            Dispatcher.UIThread.Post(() =>
                    Log.Information(
                        "Settled restore position read-back: requested={X},{Y} actual={Position} state={WindowState}",
                        left, top, Position, WindowState),
                DispatcherPriority.Background);
        }, DispatcherPriority.Background);
    }
}