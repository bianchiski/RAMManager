using CommunityToolkit.Mvvm.ComponentModel;

namespace RamManager.Models;

/// <summary>
/// Represents a running process with memory and CPU information.
/// </summary>
public partial class ProcessInfo : ObservableObject
{
    [ObservableProperty]
    private int _pid;

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private double _workingSetMB;

    [ObservableProperty]
    private double _privateBytesMB;

    [ObservableProperty]
    private double _virtualMemoryMB;

    [ObservableProperty]
    private double _cpuPercent;

    [ObservableProperty]
    private bool _hasMemoryLimit;

    [ObservableProperty]
    private long _memoryLimitMB;

    [ObservableProperty]
    private bool _isWhitelisted;

    [ObservableProperty]
    private bool _isBlacklisted;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _isAccessible = true;

    [ObservableProperty]
    private bool _isDotNet;

    [ObservableProperty]
    private bool _isSuspended;

    [ObservableProperty]
    private string _priority = "Normal";
}
