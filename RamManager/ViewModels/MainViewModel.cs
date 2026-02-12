using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using RamManager.Models;
using RamManager.Services;

namespace RamManager.ViewModels;

/// <summary>
/// Main orchestrator ViewModel — owns child ViewModels, runs the refresh timer.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly IConfigService _configService;
    private DispatcherTimer? _refreshTimer;

    [ObservableProperty]
    private int _selectedTabIndex;

    [ObservableProperty]
    private string _statusBarText = "Ready — Running as Administrator";

    public ProcessListViewModel ProcessList { get; }
    public SystemOverviewViewModel SystemOverview { get; }
    public MemoryLimitViewModel MemoryLimit { get; }
    public SettingsViewModel Settings { get; }

    public MainViewModel(
        ProcessListViewModel processListVm,
        SystemOverviewViewModel systemOverviewVm,
        MemoryLimitViewModel memoryLimitVm,
        SettingsViewModel settingsVm,
        IConfigService configService)
    {
        ProcessList = processListVm;
        SystemOverview = systemOverviewVm;
        MemoryLimit = memoryLimitVm;
        Settings = settingsVm;
        _configService = configService;
    }

    public void StartRefreshTimer()
    {
        var settings = _configService.Load();
        var interval = Math.Clamp(settings.RefreshIntervalSeconds, 2, 10);

        _refreshTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(interval)
        };
        _refreshTimer.Tick += OnRefreshTick;
        _refreshTimer.Start();

        // Initial refresh
        OnRefreshTick(this, EventArgs.Empty);
    }

    public void StopRefreshTimer()
    {
        _refreshTimer?.Stop();
    }

    public void UpdateRefreshInterval(int seconds)
    {
        if (_refreshTimer != null)
        {
            _refreshTimer.Interval = TimeSpan.FromSeconds(Math.Clamp(seconds, 2, 10));
        }
    }

    private void OnRefreshTick(object? sender, EventArgs e)
    {
        try
        {
            ProcessList.RefreshProcesses();
            SystemOverview.Refresh(ProcessList.Processes.ToList());
            MemoryLimit.RefreshLimits();

            StatusBarText = $"Last refresh: {DateTime.Now:HH:mm:ss} | " +
                            $"RAM: {SystemOverview.UsedRamMB:F0}/{SystemOverview.TotalRamMB:F0} MB ({SystemOverview.UsedPercent:F1}%) | " +
                            $"Processes: {ProcessList.Processes.Count}";
        }
        catch (Exception ex)
        {
            StatusBarText = $"Refresh error: {ex.Message}";
        }
    }
}
