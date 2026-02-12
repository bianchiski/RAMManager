using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RamManager.Models;
using RamManager.Services;

namespace RamManager.ViewModels;

/// <summary>
/// ViewModel for memory limit management via Job Objects.
/// </summary>
public partial class MemoryLimitViewModel : ObservableObject
{
    private readonly IMemoryLimitService _limitService;

    [ObservableProperty]
    private ProcessInfo? _selectedProcess;

    [ObservableProperty]
    private long _limitMB = 512;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public ObservableCollection<MemoryLimit> ActiveLimits { get; } = new();

    public MemoryLimitViewModel(IMemoryLimitService limitService)
    {
        _limitService = limitService;
    }

    [RelayCommand]
    private void SetLimit()
    {
        if (SelectedProcess == null)
        {
            StatusMessage = "Please select a process first";
            return;
        }

        if (LimitMB <= 0)
        {
            StatusMessage = "Memory limit must be greater than 0 MB";
            return;
        }

        bool success = _limitService.SetMemoryLimit(SelectedProcess.Pid, SelectedProcess.Name, LimitMB);

        if (success)
        {
            StatusMessage = $"Set {LimitMB} MB limit on {SelectedProcess.Name} (PID {SelectedProcess.Pid})";
            RefreshLimits();
        }
        else
        {
            StatusMessage = $"Failed to set limit on {SelectedProcess.Name} — process may be protected or already in a job";
        }
    }

    [RelayCommand]
    private void RemoveLimit(MemoryLimit? limit)
    {
        if (limit == null) return;

        bool success = _limitService.RemoveLimit(limit.Pid);

        if (success)
        {
            StatusMessage = $"Removed memory limit from {limit.ProcessName} (PID {limit.Pid})";
            RefreshLimits();
        }
        else
        {
            StatusMessage = $"Failed to remove limit from {limit.ProcessName}";
        }
    }

    public void RefreshLimits()
    {
        ActiveLimits.Clear();
        foreach (var limit in _limitService.GetActiveLimits())
        {
            ActiveLimits.Add(limit);
        }
    }
}
