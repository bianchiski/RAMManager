namespace RamManager.Models;

/// <summary>
/// Application settings persisted to JSON.
/// </summary>
public class AppSettings
{
    public List<string> WhitelistedProcesses { get; set; } = new();
    public List<string> BlacklistedProcesses { get; set; } = new();
    public List<CleanRule> CleanRules { get; set; } = new();
    public int RefreshIntervalSeconds { get; set; } = 3;
    public bool AutoCleanEnabled { get; set; } = false;
}
