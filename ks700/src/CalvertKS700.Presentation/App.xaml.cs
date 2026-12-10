using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Events;
using CalvertKS700.Application;
using CalvertKS700.Visualization3D;
using CalvertKS700.Presentation.ViewModels;
using CalvertKS700.Presentation.Views.Main;
using CalvertKS700.Presentation.Services;

namespace CalvertKS700.Presentation;

/// <summary>
/// Main application class
/// </summary>
public partial class App : System.Windows.Application
{
    private IHost? _host;
    private readonly Mutex _mutex;

    public App()
    {
        _mutex = new Mutex(true, "CalvertKS700_SingleInstance", out bool createdNew);

        if (!createdNew)
        {
            // Another instance is running, activate it and exit
            Current.Shutdown();
            return;
        }

        InitializeLogging();
        ConfigureHost();
    }

    private void InitializeLogging()
    {
        var logPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CalvertKS700", "Logs", "app-.log");

        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File(logPath, rollingInterval: RollingInterval.Day, retainedFileCountLimit: 30)
            .WriteTo.Debug()
            .CreateLogger();
    }

    private void ConfigureHost()
    {
        var builder = Host.CreateApplicationBuilder();

        // Configuration
        builder.Configuration
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
            .AddEnvironmentVariables();

        // Services
        var connectionString = builder.Configuration.GetConnectionString("Default")
            ?? $"Data Source={Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CalvertKS700", "Data", "calvertks700.db")}";

        builder.Services.AddApplication(connectionString);
        builder.Services.AddVisualization3D();

        // Presentation services
        builder.Services.AddSingleton<INavigationService, NavigationService>();
        builder.Services.AddSingleton<IThemeService, ThemeService>();
        builder.Services.AddSingleton<ILocalizationService, LocalizationService>();
        builder.Services.AddSingleton<IDialogService, DialogService>();
        builder.Services.AddSingleton<IFileService, FileService>();
        builder.Services.AddSingleton<IProjectService, ProjectService>();

        // ViewModels
        builder.Services.AddTransient<MainWindowViewModel>();
        builder.Services.AddTransient<ProjectListViewModel>();

        _host = builder.Build();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            await _host!.StartAsync();

            // Apply theme
            var themeService = _host.Services.GetRequiredService<IThemeService>();
            themeService.Initialize();

            // Apply localization
            var localizationService = _host.Services.GetRequiredService<ILocalizationService>();
            localizationService.Initialize();

            // Create and show main window
            var mainWindow = _host.Services.GetRequiredService<MainWindow>();
            mainWindow.DataContext = _host.Services.GetRequiredService<MainWindowViewModel>();
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application startup failed");
            MessageBox.Show($"Application startup failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);

        if (_host != null)
        {
            await _host.StopAsync(TimeSpan.FromSeconds(5));
            _host.Dispose();
        }

        Log.CloseAndFlush();
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}