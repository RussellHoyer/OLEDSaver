using Avalonia;
using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Threading.Tasks;
using OLEDSaver.Logging;
using Serilog;
using Serilog.Events;

namespace OLEDSaver;

sealed class Program
{
    private static readonly ILogger Log = Serilog.Log.ForContext<Program>();

    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        ConfigureLogging();
        RegisterGlobalExceptionHandlers();

        try
        {
            Log.Information("Starting OLEDSaver");
            Log.Information(
                "Startup information: Version={Version}, OS={OSDescription}, Framework={Framework}, Architecture={Architecture}, BaseDirectory={BaseDirectory}",
                Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "unknown",
                RuntimeInformation.OSDescription,
                RuntimeInformation.FrameworkDescription,
                RuntimeInformation.ProcessArchitecture,
                AppContext.BaseDirectory);

            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception exception)
        {
            Log.Fatal(exception, "Application terminated unexpectedly");
            throw;
        }
        finally
        {
            Log.Information("Application shutdown complete");
            Serilog.Log.CloseAndFlush();
        }
    }

    private static void ConfigureLogging()
    {
        var logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OLEDSaver",
            "logs");
        Directory.CreateDirectory(logDirectory);
        var logPath = Path.Combine(logDirectory, "oledsaver-.log");
        var currentLogPath = Path.Combine(
            logDirectory,
            $"oledsaver-{DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}.log");

#if DEBUG
        const LogEventLevel minimumLevel = LogEventLevel.Debug;
#else
        const LogEventLevel minimumLevel = LogEventLevel.Information;
#endif

        Serilog.Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Is(minimumLevel)
            .Enrich.FromLogContext()
            .Enrich.With<ThreadIdEnricher>()
            .WriteTo.File(
                logPath,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7,
                outputTemplate:
                "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] ({ThreadId}) {SourceContext}: {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        Log.Information("Logging to {LogPath}; minimum level is {MinimumLevel}", currentLogPath, minimumLevel);
    }

    private static void RegisterGlobalExceptionHandlers()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
                Log.Fatal(exception, "Unhandled exception; terminating={IsTerminating}", args.IsTerminating);
            else
                Log.Fatal(
                    "Unhandled non-exception object; terminating={IsTerminating}, exceptionObject={@ExceptionObject}",
                    args.IsTerminating, args.ExceptionObject);
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
            Log.Error(args.Exception, "Unobserved task exception");
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
    {
        Avalonia.Logging.Logger.Sink = new SerilogAvaloniaSink();

        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont();
    }
}