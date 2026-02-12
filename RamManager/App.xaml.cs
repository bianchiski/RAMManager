using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using RamManager.Services;
using RamManager.ViewModels;

namespace RamManager;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Global exception handler
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

        // Configure DI
        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        // Start auto-clean if enabled
        var configService = _serviceProvider.GetRequiredService<IConfigService>();
        var settings = configService.Load();
        if (settings.AutoCleanEnabled)
        {
            var autoClean = _serviceProvider.GetRequiredService<IAutoCleanService>();
            autoClean.Start();
        }

        // Show main window
        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Services (singletons for shared state)
        services.AddSingleton<IProcessMonitorService, ProcessMonitorService>();
        services.AddSingleton<IRamCleanerService, RamCleanerService>();
        services.AddSingleton<IMemoryLimitService, MemoryLimitService>();
        services.AddSingleton<ISystemMemoryService, SystemMemoryService>();
        services.AddSingleton<IConfigService, ConfigService>();
        services.AddSingleton<IAutoCleanService, AutoCleanService>();
        services.AddSingleton<IProcessManagementService, ProcessManagementService>();
        services.AddSingleton<IGarbageCollectorService, GarbageCollectorService>();

        // ViewModels
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<ProcessListViewModel>();
        services.AddSingleton<SystemOverviewViewModel>();
        services.AddSingleton<MemoryLimitViewModel>();
        services.AddSingleton<SettingsViewModel>();

        // Views
        services.AddSingleton<MainWindow>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // Cleanup
        if (_serviceProvider != null)
        {
            var autoClean = _serviceProvider.GetService<IAutoCleanService>();
            autoClean?.Dispose();

            var limitService = _serviceProvider.GetService<IMemoryLimitService>();
            limitService?.Dispose();

            _serviceProvider.Dispose();
        }

        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            $"An unexpected error occurred:\n\n{e.Exception.Message}\n\nThe application will continue running.",
            "RAM Manager — Error",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        e.Handled = true;
    }

    private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            MessageBox.Show(
                $"A fatal error occurred:\n\n{ex.Message}",
                "RAM Manager — Fatal Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
