using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RamManager.Models;
using RamManager.Services;

namespace RamManager.ViewModels;

/// <summary>
/// ViewModel for the process list tab — displays processes, handles search/filter, trim operations.
/// </summary>
public partial class ProcessListViewModel : ObservableObject
{
    private readonly IProcessMonitorService _processMonitor;
    private readonly IRamCleanerService _ramCleaner;
    private readonly IConfigService _configService;
    private readonly IMemoryLimitService _memoryLimitService;

    [ObservableProperty]
    private string _searchFilter = string.Empty;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    [ObservableProperty]
    private ProcessInfo? _selectedProcess;

    public ObservableCollection<ProcessInfo> Processes { get; } = new();
    public ICollectionView ProcessesView { get; }

    public ProcessListViewModel(
        IProcessMonitorService processMonitor,
        IRamCleanerService ramCleaner,
        IConfigService configService,
        IMemoryLimitService memoryLimitService)
    {
        _processMonitor = processMonitor;
        _ramCleaner = ramCleaner;
        _configService = configService;
        _memoryLimitService = memoryLimitService;

        ProcessesView = CollectionViewSource.GetDefaultView(Processes);
        ProcessesView.Filter = FilterProcess;
        ProcessesView.SortDescriptions.Add(new SortDescription(nameof(ProcessInfo.WorkingSetMB), ListSortDirection.Descending));
    }

    partial void OnSearchFilterChanged(string value)
    {
        ProcessesView.Refresh();
    }

    private bool FilterProcess(object obj)
    {
        if (obj is ProcessInfo info && !string.IsNullOrWhiteSpace(SearchFilter))
        {
            return info.Name.Contains(SearchFilter, StringComparison.OrdinalIgnoreCase);
        }
        return true;
    }

    public void RefreshProcesses()
    {
        var settings = _configService.Load();
        var activeLimits = _memoryLimitService.GetActiveLimits();
        var limitLookup = activeLimits.ToDictionary(l => l.Pid);

        var freshList = _processMonitor.GetProcesses();

        // Build a lookup from fresh data by PID
        var freshLookup = new Dictionary<int, ProcessInfo>();
        foreach (var p in freshList)
        {
            freshLookup.TryAdd(p.Pid, p);
        }

        // Remove processes that no longer exist
        for (int i = Processes.Count - 1; i >= 0; i--)
        {
            if (!freshLookup.ContainsKey(Processes[i].Pid))
            {
                Processes.RemoveAt(i);
            }
        }

        // Update existing or add new
        var existingPids = Processes.ToDictionary(p => p.Pid);
        foreach (var fresh in freshList)
        {
            fresh.IsWhitelisted = settings.WhitelistedProcesses
                .Contains(fresh.Name, StringComparer.OrdinalIgnoreCase);
            fresh.IsBlacklisted = settings.BlacklistedProcesses
                .Contains(fresh.Name, StringComparer.OrdinalIgnoreCase);

            if (limitLookup.TryGetValue(fresh.Pid, out var limit))
            {
                fresh.HasMemoryLimit = true;
                fresh.MemoryLimitMB = limit.LimitMB;
            }

            if (existingPids.TryGetValue(fresh.Pid, out var existing))
            {
                // Update in-place to avoid flicker
                existing.Name = fresh.Name;
                existing.WorkingSetMB = fresh.WorkingSetMB;
                existing.PrivateBytesMB = fresh.PrivateBytesMB;
                existing.VirtualMemoryMB = fresh.VirtualMemoryMB;
                existing.CpuPercent = fresh.CpuPercent;
                existing.HasMemoryLimit = fresh.HasMemoryLimit;
                existing.MemoryLimitMB = fresh.MemoryLimitMB;
                existing.IsWhitelisted = fresh.IsWhitelisted;
                existing.IsBlacklisted = fresh.IsBlacklisted;
                existing.IsAccessible = fresh.IsAccessible;
            }
            else
            {
                Processes.Add(fresh);
            }
        }

        ProcessesView.Refresh();
    }

    [RelayCommand]
    private void TrimSelected()
    {
        var selected = Processes.Where(p => p.IsSelected && p.IsAccessible).ToList();
        if (selected.Count == 0)
        {
            if (SelectedProcess != null && SelectedProcess.IsAccessible)
                selected.Add(SelectedProcess);
        }

        if (selected.Count == 0)
        {
            StatusMessage = "No processes selected for trimming";
            return;
        }

        double totalSaved = 0;
        int successCount = 0;
        int failCount = 0;

        foreach (var proc in selected)
        {
            var result = _ramCleaner.TrimWorkingSet(proc.Pid);
            if (result.Success)
            {
                successCount++;
                totalSaved += result.SavedMB;
            }
            else
            {
                failCount++;
            }
        }

        StatusMessage = $"Trimmed {successCount} process(es), saved {totalSaved:F1} MB" +
                        (failCount > 0 ? $" ({failCount} failed)" : "");
        RefreshProcesses();
    }

    [RelayCommand]
    private void TrimAll()
    {
        var settings = _configService.Load();
        var pids = Processes
            .Where(p => p.IsAccessible)
            .Select(p => p.Pid)
            .ToList();

        var results = _ramCleaner.TrimAll(pids, settings.WhitelistedProcesses);
        var totalSaved = results.Where(r => r.Success).Sum(r => r.SavedMB);
        var successCount = results.Count(r => r.Success);
        var failCount = results.Count(r => !r.Success);

        StatusMessage = $"Cleaned {successCount} process(es), saved {totalSaved:F1} MB total" +
                        (failCount > 0 ? $" ({failCount} skipped/failed)" : "");
        RefreshProcesses();
    }

    [RelayCommand]
    private void AddToWhitelist()
    {
        if (SelectedProcess == null) return;

        var settings = _configService.Load();
        if (!settings.WhitelistedProcesses.Contains(SelectedProcess.Name, StringComparer.OrdinalIgnoreCase))
        {
            settings.WhitelistedProcesses.Add(SelectedProcess.Name);
            settings.BlacklistedProcesses.Remove(SelectedProcess.Name);
            _configService.Save(settings);
            SelectedProcess.IsWhitelisted = true;
            SelectedProcess.IsBlacklisted = false;
            StatusMessage = $"Added '{SelectedProcess.Name}' to whitelist";
        }
    }

    [RelayCommand]
    private void RemoveFromWhitelist()
    {
        if (SelectedProcess == null) return;

        var settings = _configService.Load();
        settings.WhitelistedProcesses.Remove(SelectedProcess.Name);
        _configService.Save(settings);
        SelectedProcess.IsWhitelisted = false;
        StatusMessage = $"Removed '{SelectedProcess.Name}' from whitelist";
    }

    [RelayCommand]
    private void AddToBlacklist()
    {
        if (SelectedProcess == null) return;

        var settings = _configService.Load();
        if (!settings.BlacklistedProcesses.Contains(SelectedProcess.Name, StringComparer.OrdinalIgnoreCase))
        {
            settings.BlacklistedProcesses.Add(SelectedProcess.Name);
            settings.WhitelistedProcesses.Remove(SelectedProcess.Name);
            _configService.Save(settings);
            SelectedProcess.IsBlacklisted = true;
            SelectedProcess.IsWhitelisted = false;
            StatusMessage = $"Added '{SelectedProcess.Name}' to blacklist";
        }
    }
}
