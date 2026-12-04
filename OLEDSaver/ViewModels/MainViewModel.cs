using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OLEDSaver.Models;
using OLEDSaver.Providers;
using Serilog;

namespace OLEDSaver.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private static readonly ILogger Log = Serilog.Log.ForContext<MainViewModel>();

    private readonly string _configSettingsFilepath;
    private readonly ConfigSettingsProvider _configSettingsProvider;
    private WindowConfigSettingsModel _windowConfigSettings;
    private readonly Dictionary<string, object> _displayPositions = new();

    public event Action<double, double>? RestorePositionRequested;

    public MainViewModel()
    {
        // property init
        _windowConfigSettings = new WindowConfigSettingsModel();
        _configSettingsProvider = new ConfigSettingsProvider();
        _configSettingsFilepath = Path.Combine(AppContext.BaseDirectory, "OLEDSaverConfig.json");

        SetWindowDimensions();
        Log.Information(
            "MainViewModel initialized: configPath={ConfigPath} defaultWidth={WindowWidth} defaultHeight={WindowHeight}",
            _configSettingsFilepath, WindowWidth, WindowHeight);
    }

    #region Bindable Properties

    [ObservableProperty] public partial double WindowWidth { get; set; }
    [ObservableProperty] public partial double WindowHeight { get; set; }
    [ObservableProperty] public partial double WindowTop { get; set; }
    [ObservableProperty] public partial double WindowLeft { get; set; }

    [ObservableProperty]
    public partial WindowDecorations WindowDecorations { get; set; } = Avalonia.Controls.WindowDecorations.Full;

    [ObservableProperty] public partial WindowState WindowState { get; set; } = Avalonia.Controls.WindowState.Normal;

    [ObservableProperty]
    public partial WindowStartupLocation WindowStartupLocation { get; set; } =
        Avalonia.Controls.WindowStartupLocation.CenterScreen;

    [ObservableProperty] public partial bool DisplayGui { get; set; } = true;
    [ObservableProperty] public partial bool AppBarVisible { get; set; } = true;
    [ObservableProperty] public partial bool BlackoutSwitch { get; set; }
    [ObservableProperty] public partial double DisplayWidth { get; set; }
    [ObservableProperty] public partial double DisplayHeight { get; set; }
    [ObservableProperty] public partial string WindowResolutionText { get; set; } = "Current dimensions: ";
    [ObservableProperty] public partial string DisplayResolutionText { get; set; } = "Display dimensions: ";

    public string CurrentAppVersion => Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? string.Empty;

    #endregion

    #region Methods

    private void SetWindowDimensions()
    {
        WindowWidth = _windowConfigSettings.OriginalWidth;
        WindowHeight = _windowConfigSettings.OriginalHeight;
    }

    [RelayCommand]
    private void ToggleBlackout()
    {
        LogCommandState(nameof(ToggleBlackout), "before");
        try
        {
            if (BlackoutSwitch)
            {
                WindowState = WindowState.Normal;
                WindowDecorations = Avalonia.Controls.WindowDecorations.Full;
                BlackoutSwitch = false;
                RestoreWindowPositions();
                AppBarVisible = true;
                DisplayGui = true;
            }
            else
            {
                SaveWindowPositions();
                WindowState = WindowState.Maximized;
                WindowDecorations = Avalonia.Controls.WindowDecorations.None;
                AppBarVisible = false;
                DisplayGui = false;
                BlackoutSwitch = true;
            }
        }
        finally
        {
            LogCommandState(nameof(ToggleBlackout), "after");
        }
    }

    private void RestoreWindowPositions()
    {
        var hasSavedLeft = _displayPositions.TryGetValue("windowLeft", out var windowLeft);
        var hasSavedTop = _displayPositions.TryGetValue("windowTop", out var windowTop);
        var hasSavedHeight = _displayPositions.TryGetValue("windowHeight", out var windowHeight);
        var hasSavedWidth = _displayPositions.TryGetValue("windowWidth", out var windowWidth);

        var left = hasSavedLeft
            ? (double)windowLeft!
            : WindowLeft;
        var top = hasSavedTop
            ? (double)windowTop!
            : WindowTop;
        var height = hasSavedHeight
            ? (double)windowHeight!
            : WindowHeight;
        var width = hasSavedWidth
            ? (double)windowWidth!
            : WindowWidth;

        Log.Information(
            "Restoring window position: left={Left} from={LeftSource} top={Top} from={TopSource} width={Width} from={WidthSource} height={Height} from={HeightSource} restoreSubscribers={HasSubscribers}",
            left,
            hasSavedLeft ? "saved" : "fallback",
            top,
            hasSavedTop ? "saved" : "fallback",
            width,
            hasSavedWidth ? "saved" : "fallback",
            height,
            hasSavedHeight ? "saved" : "fallback",
            RestorePositionRequested is not null);

        WindowHeight = height;
        WindowWidth = width;
        WindowLeft = left;
        WindowTop = top;
        RestorePositionRequested?.Invoke(left, top);
    }

    private void SaveWindowPositions()
    {
        Log.Information("Saving window position: left={Left} top={Top} width={Width} height={Height}",
            WindowLeft, WindowTop, WindowWidth, WindowHeight);
        _displayPositions["windowLeft"] = WindowLeft;
        _displayPositions["windowTop"] = WindowTop;
        _displayPositions["windowHeight"] = WindowHeight;
        _displayPositions["windowWidth"] = WindowWidth;
    }

    [RelayCommand]
    private void ExitApplication()
    {
        LogCommandState(nameof(ExitApplication), "before");
        try
        {
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                desktop.Shutdown();
        }
        finally
        {
            LogCommandState(nameof(ExitApplication), "after");
        }
    }

    [RelayCommand]
    private void ToggleGUI()
    {
        LogCommandState(nameof(ToggleGUI), "before");
        try
        {
            DisplayGui = !DisplayGui;
        }
        finally
        {
            LogCommandState(nameof(ToggleGUI), "after");
        }
    }

    [RelayCommand]
    private void ToggleWindowStyle()
    {
        LogCommandState(nameof(ToggleWindowStyle), "before");
        try
        {
            if (WindowDecorations == Avalonia.Controls.WindowDecorations.Full)
            {
                WindowDecorations = Avalonia.Controls.WindowDecorations.None;
                AppBarVisible = false;
            }
            else
            {
                WindowDecorations = Avalonia.Controls.WindowDecorations.Full;
                AppBarVisible = true;
            }
        }
        finally
        {
            LogCommandState(nameof(ToggleWindowStyle), "after");
        }
    }

    [RelayCommand]
    private void ToggleWindowState()
    {
        LogCommandState(nameof(ToggleWindowState), "before");
        try
        {
            if (WindowState == WindowState.Maximized)
                WindowState = WindowState.Normal;
            else
                WindowState = WindowState.Maximized;
        }
        finally
        {
            LogCommandState(nameof(ToggleWindowState), "after");
        }
    }

    [RelayCommand]
    private void UpdateDisplayInfo()
    {
        LogCommandState(nameof(UpdateDisplayInfo), "before");
        try
        {
            WindowResolutionText = $"Current dimensions: {WindowWidth}x{WindowHeight}";
            DisplayResolutionText = $"Display dimensions: {DisplayWidth}x{DisplayHeight}";
        }
        finally
        {
            LogCommandState(nameof(UpdateDisplayInfo), "after");
        }
    }

    public void SetDisplayInfo(double width, double height)
    {
        Log.Information("Setting display info: width={DisplayWidth} height={DisplayHeight}", width, height);
        DisplayWidth = width;
        DisplayHeight = height;
        SetWindowDimensions();
        UpdateDisplayInfo();
    }

    [RelayCommand]
    private void SaveConfigSettings()
    {
        LogCommandState(nameof(SaveConfigSettings), "before");
        try
        {
            var result = _configSettingsProvider.SaveConfigSettings(_configSettingsFilepath, _windowConfigSettings);
            if (result.Success)
                Log.Information("SaveConfigSettings result: success={Success} message={Message}", result.Success,
                    result.Message);
            else
                Log.Warning("SaveConfigSettings result: success={Success} message={Message}", result.Success,
                    result.Message);
        }
        finally
        {
            LogCommandState(nameof(SaveConfigSettings), "after");
        }
    }

    [RelayCommand]
    private void LoadConfigSettings()
    {
        LogCommandState(nameof(LoadConfigSettings), "before");
        try
        {
            try
            {
                var result = _configSettingsProvider.LoadConfigSettings(_configSettingsFilepath);
                if (result.Success)
                    Log.Information("LoadConfigSettings result: success={Success} message={Message}", result.Success,
                        result.Message);
                else
                    Log.Warning("LoadConfigSettings result: success={Success} message={Message}", result.Success,
                        result.Message);

                _windowConfigSettings = _configSettingsProvider.GetWindowConfigSettings();
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "LoadConfigSettings failed for {ConfigPath}", _configSettingsFilepath);
            }
        }
        finally
        {
            LogCommandState(nameof(LoadConfigSettings), "after");
        }
    }

    private void LogCommandState(string command, string phase)
    {
        Log.Debug(
            "{Command} {Phase}: state={WindowState} decorations={WindowDecorations} blackout={Blackout} gui={DisplayGui} appBar={AppBarVisible} position={WindowLeft},{WindowTop} size={WindowWidth}x{WindowHeight} display={DisplayWidth}x{DisplayHeight}",
            command,
            phase,
            WindowState,
            WindowDecorations,
            BlackoutSwitch,
            DisplayGui,
            AppBarVisible,
            WindowLeft,
            WindowTop,
            WindowWidth,
            WindowHeight,
            DisplayWidth,
            DisplayHeight);
    }

    #endregion
}