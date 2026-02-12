using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RamManager.Models;
using RamManager.Services;

namespace RamManager.ViewModels;

/// <summary>
/// ViewModel for settings management — whitelist, blacklist, clean rules, preferences.
/// </summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly IConfigService _configService;
    private readonly IAutoCleanService _autoCleanService;

    [ObservableProperty]
    private int _refreshIntervalSeconds = 3;

    [ObservableProperty]
    private bool _autoCleanEnabled;

    [ObservableProperty]
    private string _newWhitelistEntry = string.Empty;

    [ObservableProperty]
    private string _newBlacklistEntry = string.Empty;

    [ObservableProperty]
    private string? _selectedWhitelistItem;

    [ObservableProperty]
    private string? _selectedBlacklistItem;

    [ObservableProperty]
    private CleanRule? _selectedRule;

    [ObservableProperty]
    private string _newRuleName = string.Empty;

    [ObservableProperty]
    private double _newRuleThreshold = 20.0;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public ObservableCollection<string> Whitelist { get; } = new();
    public ObservableCollection<string> Blacklist { get; } = new();
    public ObservableCollection<CleanRule> CleanRules { get; } = new();
    public ObservableCollection<string> AutoCleanLog { get; } = new();

    public SettingsViewModel(IConfigService configService, IAutoCleanService autoCleanService)
    {
        _configService = configService;
        _autoCleanService = autoCleanService;
        LoadSettings();
    }

    private void LoadSettings()
    {
        var settings = _configService.Load();

        Whitelist.Clear();
        foreach (var item in settings.WhitelistedProcesses)
            Whitelist.Add(item);

        Blacklist.Clear();
        foreach (var item in settings.BlacklistedProcesses)
            Blacklist.Add(item);

        CleanRules.Clear();
        foreach (var rule in settings.CleanRules)
            CleanRules.Add(rule);

        RefreshIntervalSeconds = settings.RefreshIntervalSeconds;
        AutoCleanEnabled = settings.AutoCleanEnabled;
    }

    [RelayCommand]
    private void Save()
    {
        var settings = new AppSettings
        {
            WhitelistedProcesses = Whitelist.ToList(),
            BlacklistedProcesses = Blacklist.ToList(),
            CleanRules = CleanRules.ToList(),
            RefreshIntervalSeconds = RefreshIntervalSeconds,
            AutoCleanEnabled = AutoCleanEnabled
        };

        _configService.Save(settings);

        // Update auto-clean service
        if (AutoCleanEnabled && !_autoCleanService.IsRunning)
            _autoCleanService.Start();
        else if (!AutoCleanEnabled && _autoCleanService.IsRunning)
            _autoCleanService.Stop();

        StatusMessage = "Settings saved successfully";
    }

    [RelayCommand]
    private void AddWhitelistEntry()
    {
        if (string.IsNullOrWhiteSpace(NewWhitelistEntry)) return;
        if (!Whitelist.Contains(NewWhitelistEntry, StringComparer.OrdinalIgnoreCase))
        {
            Whitelist.Add(NewWhitelistEntry);
            Blacklist.Remove(NewWhitelistEntry);
            NewWhitelistEntry = string.Empty;
        }
    }

    [RelayCommand]
    private void RemoveWhitelistEntry()
    {
        if (SelectedWhitelistItem != null)
        {
            Whitelist.Remove(SelectedWhitelistItem);
        }
    }

    [RelayCommand]
    private void AddBlacklistEntry()
    {
        if (string.IsNullOrWhiteSpace(NewBlacklistEntry)) return;
        if (!Blacklist.Contains(NewBlacklistEntry, StringComparer.OrdinalIgnoreCase))
        {
            Blacklist.Add(NewBlacklistEntry);
            Whitelist.Remove(NewBlacklistEntry);
            NewBlacklistEntry = string.Empty;
        }
    }

    [RelayCommand]
    private void RemoveBlacklistEntry()
    {
        if (SelectedBlacklistItem != null)
        {
            Blacklist.Remove(SelectedBlacklistItem);
        }
    }

    [RelayCommand]
    private void AddRule()
    {
        if (string.IsNullOrWhiteSpace(NewRuleName)) return;

        CleanRules.Add(new CleanRule
        {
            RuleName = NewRuleName,
            ThresholdPercent = NewRuleThreshold,
            Enabled = true,
            ExcludeWhitelist = true
        });

        NewRuleName = string.Empty;
        NewRuleThreshold = 20.0;
    }

    [RelayCommand]
    private void RemoveRule()
    {
        if (SelectedRule != null)
        {
            CleanRules.Remove(SelectedRule);
        }
    }

    public void RefreshLog()
    {
        AutoCleanLog.Clear();
        foreach (var entry in _autoCleanService.ActionLog.TakeLast(100))
        {
            AutoCleanLog.Add(entry);
        }
    }
}
