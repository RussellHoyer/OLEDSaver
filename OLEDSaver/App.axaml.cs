using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using OLEDSaver.ViewModels;
using OLEDSaver.Views;
using Serilog;

namespace OLEDSaver;

public partial class App : Application
{
    private static readonly ILogger Log = Serilog.Log.ForContext<App>();

    public override void Initialize()
    {
        Log.Debug("Initializing application resources");
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        Log.Information("Framework initialization completed; lifetime type is {LifetimeType}",
            ApplicationLifetime?.GetType().FullName ?? "none");

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownRequested += (_, _) => Log.Information("Desktop shutdown requested");
            desktop.Exit += (_, args) =>
                Log.Information("Desktop lifetime exited with code {ExitCode}", args.ApplicationExitCode);

            Log.Debug("Creating MainWindow and MainViewModel");
            var mainWindow = new MainWindow
            {
                DataContext = new MainViewModel(),
            };
            desktop.MainWindow = mainWindow;
            Log.Information("MainWindow created and assigned to desktop lifetime");
        }
        else
            Log.Warning("Unsupported application lifetime type {LifetimeType}",
                ApplicationLifetime?.GetType().FullName ?? "none");

        base.OnFrameworkInitializationCompleted();
    }
}