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

namespace OLEDSaver.ViewModels;

public partial class MainViewModel : ViewModelBase
{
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

    private void RestoreWindowPositions()
    {
        var left = _displayPositions.TryGetValue("windowLeft", out var windowLeft)
            ? (double)windowLeft
            : WindowLeft;
        var top = _displayPositions.TryGetValue("windowTop", out var windowTop)
            ? (double)windowTop
            : WindowTop;
        var height = _displayPositions.TryGetValue("windowHeight", out var windowHeight)
            ? (double)windowHeight
            : WindowHeight;
        var width = _displayPositions.TryGetValue("windowWidth", out var windowWidth)
            ? (double)windowWidth
            : WindowWidth;

        WindowHeight = height;
        WindowWidth = width;
        WindowLeft = left;
        WindowTop = top;
        RestorePositionRequested?.Invoke(left, top);
    }

    private void SaveWindowPositions()
    {
        _displayPositions["windowLeft"] = WindowLeft;
        _displayPositions["windowTop"] = WindowTop;
        _displayPositions["windowHeight"] = WindowHeight;
        _displayPositions["windowWidth"] = WindowWidth;
    }

    [RelayCommand]
    private void ExitApplication()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.Shutdown();
    }

    [RelayCommand]
    private void ToggleGUI()
    {
        DisplayGui = !DisplayGui;
    }

    [RelayCommand]
    private void ToggleWindowStyle()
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

    [RelayCommand]
    private void ToggleWindowState()
    {
        if (WindowState == WindowState.Maximized)
            WindowState = WindowState.Normal;
        else
            WindowState = WindowState.Maximized;
    }

    [RelayCommand]
    private void UpdateDisplayInfo()
    {
        WindowResolutionText = $"Current dimensions: {WindowWidth}x{WindowHeight}";
        DisplayResolutionText = $"Display dimensions: {DisplayWidth}x{DisplayHeight}";
    }

    public void SetDisplayInfo(double width, double height)
    {
        DisplayWidth = width;
        DisplayHeight = height;
        SetWindowDimensions();
        UpdateDisplayInfo();
    }

    [RelayCommand]
    private void SaveConfigSettings()
    {
        _configSettingsProvider.SaveConfigSettings(_configSettingsFilepath, _windowConfigSettings);
    }

    [RelayCommand]
    private void LoadConfigSettings()
    {
        _configSettingsProvider.LoadConfigSettings(_configSettingsFilepath);
        _windowConfigSettings = _configSettingsProvider.GetWindowConfigSettings();
    }

    #endregion
}